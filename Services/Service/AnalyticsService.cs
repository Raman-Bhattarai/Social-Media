using Model.Model;
using Model.PostCredentials;
using Model.SocialModel;
using Services.BackgroundWorkers.Repo;
using Services.Interface;
using Services.Social;
using Services.Token.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Services.Service
{
    // This class is used to get the latest analytics data for a post.
    // If data cannot be obtained from the social media then the last saved data in DB is fetched and returned.
    public class AnalyticsService : IAnalyticsInterface
    {
        private readonly HttpClient _httpClient;
        private readonly IJobLogRepository _jobLogRepo;
        private readonly IPostRepo _postRepo;
        private readonly ICryptoInterface _cryptoService;
        private readonly ITokenInterface _tokenService;

        public AnalyticsService(HttpClient httpClient, IJobLogRepository jobLogRepo, IPostRepo postRepo, ICryptoInterface cryptoService, ITokenInterface tokenService)
        {
            _httpClient = httpClient;
            _jobLogRepo = jobLogRepo;
            _postRepo = postRepo;
            _cryptoService = cryptoService;
            _tokenService = tokenService;
        }

        // Fetch Facebook analytics data for a specific post
        public async Task<FacebookPostInsights> GetFacebookPostInsightsAsync(long PostPlatformID)
        {
            // Flag to ensure we only retry once after refreshing token
            var retryAfterRefresh = false;

            // Start job logging (tracks analytics fetch process)
            var jobLogId = await _jobLogRepo.StartJobAsync(new JobLogModel
            {
                JobType = "ANALYTICS_FETCH",
                ReferenceType = "POST",
                ReferenceId = PostPlatformID
            });

            try
            {
                // Loop allows retry after token refresh
                while (true)
                {
                    // Fetch stored credentials for the post
                    var credentials = await _postRepo.GetAnalyticsCredentials(PostPlatformID);

                    // If credentials are missing, fail early
                    if (credentials == null)
                        throw new InvalidOperationException("Analytics credentials not found");

                    // Decrypt stored access token before use
                    var accessToken = _cryptoService.Decrypt(credentials.AccessToken);

                    // Check if access token is expired
                    if (IsAccessTokenExpired(credentials.AccessTokenExpiresAt))
                    {
                        // Prevent infinite retry loop
                        if (retryAfterRefresh)
                            throw new InvalidOperationException("Token refresh already attempted");

                        // Get refresh token model and refresh token
                        retryAfterRefresh = true;

                        var refreshModel =
                            await _postRepo.GetTokenRefreshModel(PostPlatformID);

                        await _tokenService.RefreshAndPersistTokenAsync(refreshModel, SocialPlatform.Facebook);

                        continue; // Retry API call with new token
                    }

                    // Define required Facebook metrics
                    var metrics = string.Join(",",
                        "post_impressions",
                        "post_engaged_users",
                        "post_reactions_by_type_total",
                        "post_clicks"
                    );

                    // Construct Facebook Graph API request URL
                    var url =
                        $"https://graph.facebook.com/v18.0/{credentials.PlatformPostId}/insights" +
                        $"?metric={metrics}&access_token={accessToken}";

                    // Make API request
                    var response = await _httpClient.GetAsync(url);

                    // Handle unauthorized response (token may be invalid/expired)
                    if (response.StatusCode == HttpStatusCode.Unauthorized && !retryAfterRefresh)
                    {
                        retryAfterRefresh = true;

                        var refreshModel =
                            await _postRepo.GetTokenRefreshModel(PostPlatformID);

                        await _tokenService.RefreshAndPersistTokenAsync(
                            refreshModel,
                            SocialPlatform.Facebook
                        );

                        continue; // Retry API call
                    }

                    // Throw exception if response is not successful
                    response.EnsureSuccessStatusCode();

                    // Read and parse API response JSON
                    var json = await response.Content.ReadAsStringAsync();
                    var result = FacebookInsightsParser.Parse(json);

                    // Save fetched analytics data to database
                    await _postRepo.SaveAnalytics(new AnalyticsDataModel
                    {
                        PostPlatformID = PostPlatformID, 
                        Impressions = result.Impressions,
                        Reach = result.EngagedUsers,
                        Likes = result.Like,
                        Comments = 0,                   // Not provided by API
                        Shares = 0,                     // Not provided by API
                        Clicks = result.Clicks,
                        FetchedTime = result.FetchedTime
                    });

                    // Mark job as successfully completed
                    await _jobLogRepo.CompleteJobAsync(
                        jobLogId,
                        "SUCCESS",
                        "Analytics fetched successfully");

                    // Return fresh analytics result
                    return result;
                }
            }
            catch (Exception ex)
            {
                // Fallback: try to return last saved analytics data
                var res = await _postRepo.GetAnalyticsData(PostPlatformID);

                // If no previous data exists, return empty result
                if (res == null)
                    return new FacebookPostInsights();

                // Map stored data to response model
                var result = new FacebookPostInsights
                {
                    Impressions = (int)(res?.Impressions ?? 0),
                    EngagedUsers = (int)(res?.Reach ?? 0),
                    Like = (int)(res?.Likes ?? 0),
                    Love = 0,                           // not tracked for Facebook
                    Haha = 0,                           // not tracked for Facebook
                    Wow = 0,                            // not tracked for Facebook
                    Angry = 0,                          // not tracked for Facebook
                    Clicks = (int)(res?.Clicks ?? 0),
                    FetchedTime = res?.FetchedTime ?? DateTime.UtcNow
                };

                // Mark job as failed with error message
                await _jobLogRepo.CompleteJobAsync(
                    jobLogId,
                    "FAILED",
                    ex.Message);

                // Return fallback data instead of failing completely
                return result;
            }
        }

        // Fetch Instagram analytics data for a specific post
        public async Task<InstagramPostInsights> GetInstagramPostInsightsAsync(long PostPlatformID)
        {
            // Flag to prevent multiple token refresh attempts (avoids infinite loop)
            var retryAfterRefresh = false;

            // Start job log to track analytics fetching process
            var jobLogId = await _jobLogRepo.StartJobAsync(new JobLogModel
            {
                JobType = "ANALYTICS_FETCH",
                ReferenceType = "POST",
                ReferenceId = PostPlatformID
            });

            try
            {
                // Loop allows retry after refreshing token
                while (true)
                {
                    // Retrieve stored credentials for this post
                    var credentials = await _postRepo.GetAnalyticsCredentials(PostPlatformID);

                    // Validate credentials existence
                    if (credentials == null)
                        throw new InvalidOperationException("Analytics credentials not found");

                    // Decrypt the stored access token before use
                    var accessToken =
                        _cryptoService.Decrypt(credentials.AccessToken);

                    // Check if the access token has expired
                    if (IsAccessTokenExpired(credentials.AccessTokenExpiresAt))
                    {
                        // Prevent retry loop if refresh already attempted
                        if (retryAfterRefresh)
                            throw new InvalidOperationException("Token refresh already attempted");

                        retryAfterRefresh = true;

                        // Fetch refresh token model and refresh token
                        var refreshModel = await _postRepo.GetTokenRefreshModel(PostPlatformID);

                        await _tokenService.RefreshAndPersistTokenAsync(
                            refreshModel,
                            SocialPlatform.Instagram
                        );

                        continue; // Retry API call with new token
                    }

                    // Define Instagram insights metrics to fetch
                    var metrics =
                        "impressions,reach,engagement,likes,comments,saved,shares";

                    // Construct Instagram Graph API request URL
                    var url =
                        $"https://graph.facebook.com/v18.0/{credentials.PlatformPostId}/insights" +
                        $"?metric={metrics}&access_token={accessToken}";

                    // Send HTTP GET request to Instagram API
                    var response = await _httpClient.GetAsync(url);

                    // Handle unauthorized response (possibly expired/invalid token)
                    if (response.StatusCode == HttpStatusCode.Unauthorized
                        && !retryAfterRefresh)
                    {
                        retryAfterRefresh = true;

                        // Refresh token and retry request
                        var refreshModel =
                            await _postRepo.GetTokenRefreshModel(PostPlatformID);

                        await _tokenService.RefreshAndPersistTokenAsync(
                            refreshModel,
                            SocialPlatform.Instagram
                        );

                        continue; // Retry API call
                    }
                    // Ensure API response is successful, otherwise throw exception
                    response.EnsureSuccessStatusCode();

                    // Read API response content
                    var json = await response.Content.ReadAsStringAsync();

                    // Parse JSON response into structured model
                    var result = InstagramInsightsParser.Parse(json);

                    // Persist analytics data into database
                    await _postRepo.SaveAnalytics(new AnalyticsDataModel
                    {
                        PostPlatformID = PostPlatformID,
                        Impressions = result.Impressions,
                        Reach = result.Reach,
                        Likes = result.Likes,
                        Comments = result.Comments,
                        Shares = result.Shares,
                        Clicks = 0,                   // Instagram does not provide clicks in this context
                        FetchedTime = result.FetchedTime
                    });

                    // Mark job as successfully completed
                    await _jobLogRepo.CompleteJobAsync(
                        jobLogId,
                        "SUCCESS",
                        "Instagram analytics fetched successfully");

                    // Return freshly fetched analytics data
                    return result;
                }
            }
            catch (Exception ex)
            {
                // Fallback: attempt to retrieve last saved analytics data
                var res = await _postRepo.GetAnalyticsData(PostPlatformID);

                // If no previous data exists, return empty result
                if (res == null)
                    return new InstagramPostInsights();

                // Map stored analytics data to response model
                var result = new InstagramPostInsights
                {
                    Impressions = (int)(res?.Impressions ?? 0),
                    Reach = (int)(res?.Reach ?? 0),
                    Engagement = 0,
                    Likes = (int)(res?.Likes ?? 0),
                    Comments = (int)(res?.Comments ?? 0),
                    Saved = 0,
                    Shares = (int)(res?.Shares ?? 0),
                    FetchedTime = res?.FetchedTime ?? DateTime.UtcNow
                };

                // Mark job as failed with error message
                await _jobLogRepo.CompleteJobAsync(
                    jobLogId,
                    "FAILED",
                    ex.Message);

                // Return fallback data instead of throwing exception
                return result;
            }
        }

        // Fetch Linkedin analytics data for a specific post   
        public async Task<LinkedInPostInsights> GetLinkedInPostInsightsAsync(long PostPlatformID)
        {
            // Flag to prevent multiple token refresh attempts (avoids infinite loop)
            var retryAfterRefresh = false;

            // Start job log to track analytics fetching process
            var jobLogId = await _jobLogRepo.StartJobAsync(new JobLogModel
            {
                JobType = "ANALYTICS_FETCH",
                ReferenceType = "POST",
                ReferenceId = PostPlatformID
            });

            try
            {
                // Loop allows retry after refreshing token
                while (true)
                {
                    // Retrieve stored credentials for this post
                    var credentials = await _postRepo.GetAnalyticsCredentials(PostPlatformID);

                    // Validate credentials existence
                    if (credentials == null)
                        throw new InvalidOperationException("Analytics credentials not found");

                    // Decrypt the stored access token before use
                    var accessToken =
                        _cryptoService.Decrypt(credentials.AccessToken);

                    // Check if the access token has expired
                    if (IsAccessTokenExpired(credentials.AccessTokenExpiresAt))
                    {
                        // Prevent retry loop if refresh already attempted  
                        if (retryAfterRefresh)
                            throw new InvalidOperationException("Token refresh already attempted");

                        retryAfterRefresh = true;

                        // Fetch refresh token model and refresh token    
                        var refreshModel = await _postRepo.GetTokenRefreshModel(PostPlatformID);

                        await _tokenService.RefreshAndPersistTokenAsync(
                            refreshModel,
                            SocialPlatform.LinkedIn
                        );

                        continue; // Retry API call with new token
                    }

                    // Construct LinkedIn API endpoint for post analytics
                    var url =
                        $"https://api.linkedin.com/v2/organizationalEntityShareStatistics" +
                        $"?q=organizationalEntity" +
                        $"&organizationalEntity={credentials.OrganizationUrn}" +
                        $"&shares[0]={credentials.PlatformPostId}";

                    // Prepare HTTP request with Bearer token authorization
                    var request = new HttpRequestMessage(HttpMethod.Get, url);
                    request.Headers.Authorization =
                        new AuthenticationHeaderValue("Bearer", accessToken);

                    // Send API request
                    var response = await _httpClient.SendAsync(request);

                    // Handle unauthorized response (token may be expired/invalid)
                    if (response.StatusCode == HttpStatusCode.Unauthorized
                        && !retryAfterRefresh)
                    {
                        retryAfterRefresh = true;

                        // Refresh token and retry request
                        var refreshModel =
                            await _postRepo.GetTokenRefreshModel(PostPlatformID);

                        await _tokenService.RefreshAndPersistTokenAsync(
                            refreshModel,
                            SocialPlatform.LinkedIn
                        );

                        continue; // Retry API call
                    }

                    // Ensure successful response, otherwise throw exception
                    response.EnsureSuccessStatusCode();

                    // Read API response content
                    var json = await response.Content.ReadAsStringAsync();

                    // Parse JSON into structured insights model
                    var result = LinkedInInsightsParser.Parse(json);

                    // Save analytics data into database
                    await _postRepo.SaveAnalytics(new AnalyticsDataModel
                    {
                        PostPlatformID = PostPlatformID,
                        Impressions = result.Impressions,
                        Reach = 0,                      // LinkedIn API does not provide reach in this endpoint
                        Likes = result.Likes,
                        Comments = result.Comments,
                        Shares = result.Shares,
                        Clicks = result.Clicks,
                        FetchedTime = result.FetchedTime
                    });

                    // Mark job as successfully completed
                    await _jobLogRepo.CompleteJobAsync(
                        jobLogId,
                        "SUCCESS",
                        "LinkedIn analytics fetched successfully");

                    // Return fresh analytics result
                    return result;
                }
            }
            catch (Exception ex)
            {
                // Fallback: retrieve last saved analytics data
                var res = await _postRepo.GetAnalyticsData(PostPlatformID);

                // If no stored data exists, return empty result
                if (res == null)
                    return new LinkedInPostInsights();

                // Map stored data to response model
                var result = new LinkedInPostInsights
                {
                    Impressions = (int)(res?.Impressions ?? 0),
                    Clicks = 0,                         // Not stored previously or unavailable
                    Likes = (int)(res?.Likes ?? 0),
                    Comments = (int)(res?.Comments ?? 0),
                    Shares = (int)(res?.Shares ?? 0),
                    FetchedTime = res?.FetchedTime ?? DateTime.UtcNow
                };

                // Mark job as failed with error details
                await _jobLogRepo.CompleteJobAsync(
                    jobLogId,
                    "FAILED",
                    ex.Message);

                // Return fallback data instead of failing completely
                return result;
            }
        }

        // Fetch Twitter (X) analytics data for a specific tweet
        public async Task<TwitterPostInsights> GetTweetInsightsAsync(long PostPlatformID)
        {
            // Flag to prevent multiple token refresh attempts (avoids infinite retry loop)
            var retryAfterRefresh = false;

            // Start job log to track analytics fetching process
            var jobLogId = await _jobLogRepo.StartJobAsync(new JobLogModel
            {
                JobType = "ANALYTICS_FETCH",
                ReferenceType = "POST",
                ReferenceId = PostPlatformID
            });

            try
            {
                // Loop allows retry after token refresh
                while (true)
                {
                    // Retrieve stored credentials for the tweet
                    var credentials = await _postRepo.GetAnalyticsCredentials(PostPlatformID);

                    // Validate credentials existence
                    if (credentials == null)
                        throw new InvalidOperationException("Analytics credentials not found");

                    // Decrypt stored access token before API call
                    var accessToken =
                        _cryptoService.Decrypt(credentials.AccessToken);

                    // Check if access token has expired
                    if (IsAccessTokenExpired(credentials.AccessTokenExpiresAt))
                    {
                        // Prevent infinite retry loop
                        if (retryAfterRefresh)
                            throw new InvalidOperationException("Token refresh already attempted");

                        retryAfterRefresh = true;

                        // Refresh access token using stored refresh model
                        var refreshModel =
                            await _postRepo.GetTokenRefreshModel(PostPlatformID);

                        await _tokenService.RefreshAndPersistTokenAsync(
                            refreshModel,
                            SocialPlatform.Twitter
                        );

                        continue; // Retry API call with refreshed token
                    }

                    // Extract Tweet ID from credentials
                    var tweetId = credentials.PlatformPostId;

                    // Construct Twitter API endpoint for tweet public metrics
                    var url =
                        $"https://api.twitter.com/2/tweets/{tweetId}" +
                        $"?tweet.fields=public_metrics";

                    // Prepare HTTP request with Bearer token authorization
                    var request = new HttpRequestMessage(HttpMethod.Get, url);
                    request.Headers.Authorization =
                        new AuthenticationHeaderValue("Bearer", accessToken);

                    // Send API request
                    var response = await _httpClient.SendAsync(request);

                    // Handle unauthorized response (token may be expired/invalid)
                    if (response.StatusCode == HttpStatusCode.Unauthorized && !retryAfterRefresh)
                    {
                        retryAfterRefresh = true;

                        // Refresh token and retry request
                        var refreshModel =
                            await _postRepo.GetTokenRefreshModel(PostPlatformID);

                        await _tokenService.RefreshAndPersistTokenAsync(
                            refreshModel,
                            SocialPlatform.Twitter
                        );

                        continue; // Retry API call
                    }

                    // Ensure response is successful
                    response.EnsureSuccessStatusCode();

                    // Read API response JSON
                    var json = await response.Content.ReadAsStringAsync();

                    // Parse JSON into structured insights model
                    var result = TwitterInsightsParser.Parse(json);

                    // Save analytics data to database
                    await _postRepo.SaveAnalytics(new AnalyticsDataModel
                    {
                        PostPlatformID = PostPlatformID,
                        Impressions = 0,                    // Not provided in this endpoint
                        Reach = 0,                          // Not provided in this endpoint
                        Likes = result.Likes,
                        Comments = result.Replies,
                        Shares = result.Retweets,
                        Clicks = 0,                         // Not provided in this endpoint
                        FetchedTime = result.FetchedTime
                    });

                    // Mark job as successfully completed
                    await _jobLogRepo.CompleteJobAsync(
                        jobLogId,
                        "SUCCESS",
                        "Twitter analytics fetched successfully");

                    // Return fresh analytics result
                    return result;
                }
            }
            catch (Exception ex)
            {
                // Fallback: retrieve last saved analytics data
                var res = await _postRepo.GetAnalyticsData(PostPlatformID);

                // If no stored data exists, return empty result
                if (res == null)
                    return new TwitterPostInsights();

                // Map stored analytics data to response model
                var result = new TwitterPostInsights
                {
                    Likes = (int)(res?.Likes ?? 0),
                    Replies = (int)(res?.Comments ?? 0),
                    Quotes = 0,                             // Not tracked/stored
                    Retweets = (int)(res?.Shares ?? 0),
                    FetchedTime = res?.FetchedTime ?? DateTime.UtcNow
                };

                // Mark job as failed with error details
                await _jobLogRepo.CompleteJobAsync(
                    jobLogId,
                    "FAILED",
                    ex.Message);

                // Return fallback data instead of throwing exception
                return result;
            }
        }

        // Checks if the access token is about to be expired.
        private bool IsAccessTokenExpired(DateTime? expiresAt)
        {
            if (!expiresAt.HasValue)
                return true;

            // Safety buffer of 7-days is kept for now.
            // This can be changed as required.
            return DateTime.UtcNow >= expiresAt.Value.AddDays(-7);
        }
    }

    // Parses Facebook Insights API response JSON into a strongly typed model.
    // Handles potential numeric overflow issues by safely converting large values (e.g., long/double from API) into int using helper methods.
    public static class FacebookInsightsParser
    {
        public static FacebookPostInsights Parse(string json)
        {
            // Parse raw JSON response into a document object
            using var doc = JsonDocument.Parse(json);

            // Extract "data" array which contains all insight metrics
            var data = doc.RootElement.GetProperty("data");

            // Initialize result object
            var insights = new FacebookPostInsights();

            // Iterate through each metric item in the response
            foreach (var item in data.EnumerateArray())
            {
                // Get metric name (e.g., post_impressions, post_engaged_users)
                var name = item.GetProperty("name").GetString();

                // Extract the metric value (first entry in "values" array)
                var value = item.GetProperty("values")[0].GetProperty("value");

                // Map API metrics to model properties
                switch (name)
                {
                    case "post_impressions":
                        // Total number of times the post was displayed
                        insights.Impressions = JsonHelper.GetSafeInt(value);
                        break;

                    case "post_engaged_users":
                        // Number of unique users who engaged with the post
                        insights.EngagedUsers = JsonHelper.GetSafeInt(value);
                        break;

                    case "post_reactions_by_type_total":
                        // Reaction breakdown (object containing multiple reaction types)

                        // Each property may or may not exist → use TryGetProperty
                        // Use GetSafeInt to prevent overflow from large numeric values

                        insights.Like = value.TryGetProperty("like", out var like)
                            ? JsonHelper.GetSafeInt(like)
                            : 0;

                        insights.Love = value.TryGetProperty("love", out var love)
                            ? JsonHelper.GetSafeInt(love)
                            : 0;

                        insights.Haha = value.TryGetProperty("haha", out var haha)
                            ? JsonHelper.GetSafeInt(haha)
                            : 0;

                        insights.Wow = value.TryGetProperty("wow", out var wow)
                            ? JsonHelper.GetSafeInt(wow)
                            : 0;

                        insights.Angry = value.TryGetProperty("angry", out var angry)
                            ? JsonHelper.GetSafeInt(angry)
                            : 0;

                        break;
                }
            }

            // Set timestamp for when analytics were fetched/parsed
            insights.FetchedTime = DateTime.Now;

            // Return populated insights model
            return insights;
        }
    }

    // Parses Instagram Insights API response JSON into a strongly typed model.
    // Safely converts numeric values (int/double) using helper to prevent overflow.
    // Handles missing or empty metric values gracefully.
    public static class InstagramInsightsParser
    {
        public static InstagramPostInsights Parse(string json)
        {
            // Parse raw JSON response into a document object
            using var doc = JsonDocument.Parse(json);

            // Extract "data" array containing all metric items
            var data = doc.RootElement.GetProperty("data");

            // Initialize the result model
            var insights = new InstagramPostInsights();

            // Iterate through each metric in the response
            foreach (var item in data.EnumerateArray())
            {
                // Get metric name (e.g., impressions, reach, likes)
                var name = item.GetProperty("name").GetString();

                // Skip metric if "values" array is missing, empty, or doesn't contain "value"
                if (!item.TryGetProperty("values", out var values) ||
                    values.GetArrayLength() == 0 ||
                    !values[0].TryGetProperty("value", out var value))
                {
                    continue;
                }

                // Map API metrics to the InstagramPostInsights model
                switch (name)
                {
                    case "impressions":
                        insights.Impressions = JsonHelper.GetSafeInt(value); // Total post views
                        break;

                    case "reach":
                        insights.Reach = JsonHelper.GetSafeInt(value); // Unique accounts reached
                        break;

                    case "engagement":
                        insights.Engagement = JsonHelper.GetSafeInt(value); // Total interactions
                        break;

                    case "likes":
                        insights.Likes = JsonHelper.GetSafeInt(value); // Total likes
                        break;

                    case "comments":
                        insights.Comments = JsonHelper.GetSafeInt(value); // Total comments
                        break;

                    case "saved":
                        insights.Saved = JsonHelper.GetSafeInt(value); // Total saves/bookmarks
                        break;

                    case "shares":
                        insights.Shares = JsonHelper.GetSafeInt(value); // Total shares
                        break;
                }
            }

            // Record timestamp for when insights were fetched
            insights.FetchedTime = DateTime.Now;

            // Return fully populated insights model
            return insights;
        }
    }

    // Parses LinkedIn Insights API response JSON into a strongly typed model.
    // Safely converts numeric values (int/double) using helper to prevent overflow.
    // Handles missing or empty metrics gracefully.
    public static class LinkedInInsightsParser
    {
        public static LinkedInPostInsights Parse(string json)
        {
            // Parse raw JSON response into a document object
            using var doc = JsonDocument.Parse(json);

            // Check if "elements" array exists and contains data
            // If missing or empty, return an empty insights object
            if (!doc.RootElement.TryGetProperty("elements", out var elements) ||
                elements.GetArrayLength() == 0)
            {
                return new LinkedInPostInsights();
            }

            // Extract the "totalShareStatistics" object from the first element
            // This contains all relevant engagement metrics for the post
            var stats = elements[0].GetProperty("totalShareStatistics");

            // Map each metric safely to the LinkedInPostInsights model
            // Use JsonHelper.GetSafeInt to handle potential overflow
            return new LinkedInPostInsights
            {
                Impressions = stats.TryGetProperty("impressionCount", out var i)
                    ? JsonHelper.GetSafeInt(i)
                    : 0, // Total number of times post was viewed

                Clicks = stats.TryGetProperty("clickCount", out var c)
                    ? JsonHelper.GetSafeInt(c)
                    : 0, // Total clicks on post content or link

                Likes = stats.TryGetProperty("likeCount", out var l)
                    ? JsonHelper.GetSafeInt(l)
                    : 0, // Total likes

                Comments = stats.TryGetProperty("commentCount", out var cm)
                    ? JsonHelper.GetSafeInt(cm)
                    : 0, // Total comments

                Shares = stats.TryGetProperty("shareCount", out var s)
                    ? JsonHelper.GetSafeInt(s)
                    : 0, // Total shares

                // Timestamp when insights were fetched
                FetchedTime = DateTime.Now
            };
        }
    }

    // Parses Twitter (X) API response JSON into a strongly typed model.
    // Safely converts numeric values using JsonHelper to prevent overflow.
    // Handles missing or empty metrics gracefully.
    public static class TwitterInsightsParser
    {
        public static TwitterPostInsights Parse(string json)
        {
            // Parse raw JSON response into a document object
            using var doc = JsonDocument.Parse(json);

            // Check if "data" exists and contains "public_metrics"
            // If missing, return an empty insights object
            if (!doc.RootElement.TryGetProperty("data", out var data) ||
                !data.TryGetProperty("public_metrics", out var metrics))
            {
                return new TwitterPostInsights();
            }

            // Map each metric safely to the TwitterPostInsights model
            // Use JsonHelper.GetSafeInt to handle potential integer overflow
            return new TwitterPostInsights
            {
                Likes = metrics.TryGetProperty("like_count", out var l)
                    ? JsonHelper.GetSafeInt(l)
                    : 0, // Total likes on the tweet

                Retweets = metrics.TryGetProperty("retweet_count", out var r)
                    ? JsonHelper.GetSafeInt(r)
                    : 0, // Total retweets

                Replies = metrics.TryGetProperty("reply_count", out var rp)
                    ? JsonHelper.GetSafeInt(rp)
                    : 0, // Total replies

                Quotes = metrics.TryGetProperty("quote_count", out var q)
                    ? JsonHelper.GetSafeInt(q)
                    : 0, // Total quote tweets

                // Record the timestamp when insights were fetched
                FetchedTime = DateTime.Now
            };
        }
    }

    // Helper class to safely convert JsonElement values to integers.
    // Prevents numeric overflow issues when dealing with large counts from analytics APIs.
    internal static class JsonHelper
    {
        public static int GetSafeInt(JsonElement element)
        {
            // Use switch expression to handle different JsonValueKind types
            return element.ValueKind switch
            {
                // If the element is a number and fits in Int32, return directly
                JsonValueKind.Number when element.TryGetInt32(out var i) => i,

                // If the number fits in Int64 but not Int32, cast to int (may truncate if too large)
                JsonValueKind.Number when element.TryGetInt64(out var l) => (int)l,

                // For numbers not fitting Int64 (rare), get as double and cast to int
                JsonValueKind.Number => (int)element.GetDouble(),

                // If the JSON element is null, treat it as 0
                JsonValueKind.Null => 0,

                // For any other value kind (string, boolean, object, array, etc.), treat as 0
                _ => 0
            };
        }
    }

    //public async Task<AnalyticsResponse> Analytics(AnalyticsModel request)
    //{
    //    var res = new AnalyticsResponse();
    //    try
    //    {
    //        var sql = "sp_analytics";
    //        var parameters = new DynamicParameters();

    //        parameters.Add("@flag", request.Flag);
    //        parameters.Add("@analytics_id", request.AnalyticsID);
    //        parameters.Add("@post_platform_id", request.PostPlatformID);

    //        var data = await DBHelper.RunProc<dynamic>(sql, parameters);

    //        if (data.Any() && data.First().Message == null)
    //        {
    //            res.StatusCode = 200;
    //            res.Message = "Success";
    //            res.AnalyticsList = data.ToList();
    //        }
    //        else if (data.Any() && data.First().Message != null)
    //        {
    //            var firstRecord = data.First();
    //            res.StatusCode = firstRecord.StatusCode;
    //            res.Message = firstRecord.Message;
    //            res.AnalyticsList = null;
    //        }
    //        else
    //        {
    //            res.StatusCode = 400;
    //            res.Message = "No Data";
    //            res.AnalyticsList = null;
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        res.StatusCode = 500;
    //        res.Message = $"Internal server error: {ex.Message}";
    //    }

    //    return res;
    //}

    //public async Task<JobLogsResponse> Jobs(JobLogsModel request)
    //{
    //    var res = new JobLogsResponse();
    //    try
    //    {
    //        var sql = "sp_job_logs";
    //        var parameters = new DynamicParameters();

    //        parameters.Add("@flag", request.Flag);
    //        parameters.Add("@job_id", request.JobID);
    //        parameters.Add("@job_type", request.JobType);
    //        parameters.Add("@reference_type", request.ReferenceType);
    //        parameters.Add("@reference_id", request.ReferenceID);
    //        parameters.Add("@job_status", request.JobStatus);
    //        parameters.Add("@request_payload", request.RequestPayload);
    //        parameters.Add("@response_payload", request.ResponsePayload);

    //        var data = await DBHelper.RunProc<dynamic>(sql, parameters);

    //        if (data.Any() && data.First().Message == null)
    //        {
    //            res.StatusCode = 200;
    //            res.Message = "Success";
    //            res.JobList = data.ToList();
    //        }
    //        else if (data.Any() && data.First().Message != null)
    //        {
    //            var firstRecord = data.First();
    //            res.StatusCode = firstRecord.StatusCode;
    //            res.Message = firstRecord.Message;
    //            res.JobList = null;
    //        }
    //        else
    //        {
    //            res.StatusCode = 400;
    //            res.Message = "No Data";
    //            res.JobList = null;
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        res.StatusCode = 500;
    //        res.Message = $"Internal server error: {ex.Message}";
    //    }

    //    return res;
    //}
}
