using Model.SocialModel;
using Services.Social.Interface;
using Services.Token.Interface;
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Services.Social.Service
{
    public class InstagramPostService : IInstagramPostInterface
    {
        private readonly HttpClient _httpClient;
        private readonly IPostRepo _postRepo;
        private readonly ITokenInterface _tokenService;

        public InstagramPostService(HttpClient httpClient, IPostRepo postRepo, ITokenInterface tokenService)
        {
            _httpClient = httpClient;
            _postRepo = postRepo;
            _tokenService = tokenService;
        }

        /* =====================================================
         * STEP 1: IMAGE CONTAINER
         * =====================================================*/
        public async Task<string> CreateImageContainerAsync(
            string igUserId,
            string pageAccessToken,
            string imageUrl,
            string caption)
        {
            var url = $"https://graph.facebook.com/v18.0/{igUserId}/media";

            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["image_url"] = imageUrl,
                ["caption"] = caption,
                ["access_token"] = pageAccessToken
            });

            return await PostForIdAsync(url, content);
        }

        /* =====================================================
         * STEP 1: VIDEO CONTAINER
         * =====================================================*/
        //public async Task<string> CreateVideoContainerAsync(
        //    string igUserId,
        //    string accessToken,
        //    string videoUrl,
        //    string caption)
        //{
        //    var url = $"https://graph.facebook.com/v18.0/{igUserId}/media";

        //    var content = new FormUrlEncodedContent(new Dictionary<string, string>
        //    {
        //        ["media_type"] = "VIDEO",
        //        ["video_url"] = videoUrl,
        //        ["caption"] = caption,
        //        ["access_token"] = accessToken
        //    });

        //    var containerId = await PostForIdAsync(url, content);

        //    // IMPORTANT: wait until video is processed
        //    await WaitForContainerReady(containerId, accessToken);

        //    return containerId;
        //}

        /* =====================================================
         * STEP 2: CAROUSEL
         * =====================================================*/
        public async Task<string> CreateCarouselContainerAsync(
            string igUserId,
            string pageAccessToken,
            List<string> imageUrls,
            string caption)
        {
            var children = new List<string>();

            foreach (var imageUrl in imageUrls)
            {
                var childId = await CreateCarouselChildAsync(
                    igUserId,
                    pageAccessToken,
                    imageUrl);

                children.Add(childId);
            }

            var url = $"https://graph.facebook.com/v18.0/{igUserId}/media";

            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["media_type"] = "CAROUSEL",
                ["children"] = string.Join(",", children),
                ["caption"] = caption,
                ["access_token"] = pageAccessToken
            });

            return await PostForIdAsync(url, content);
        }

        private async Task<string> CreateCarouselChildAsync(
            string igUserId,
            string pageAccessToken,
            string imageUrl)
        {
            var url = $"https://graph.facebook.com/v18.0/{igUserId}/media";

            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["image_url"] = imageUrl,
                ["is_carousel_item"] = "true",
                ["access_token"] = pageAccessToken
            });

            return await PostForIdAsync(url, content);
        }

        /* =====================================================
         * STEP 3: PUBLISH
         * =====================================================*/
        public async Task<string> PublishMediaAsync(
            string igUserId,
            string pageAccessToken,
            string creationId)
        {
            var url = $"https://graph.facebook.com/v18.0/{igUserId}/media_publish";

            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["creation_id"] = creationId,
                ["access_token"] = pageAccessToken
            });

            return await PostForIdAsync(url, content);
        }

        /* =====================================================
         * UNIFIED POST
         * =====================================================*/
        public async Task<string> CreatePostAsync(InstagramCreatePostRequest request, long PostPlatformId)
        {
            if (string.IsNullOrEmpty(request.PageAccessToken))
            {
                var token = await _tokenService.RefreshPageIdAsync(request.AccessToken, "instagram", PostPlatformId);

                request.PageAccessToken = token.PageAccessToken;
                request.PageId = token.PageId;
                request.IgBusinessAccountId = token.InstagramBusinessAccountId;
            }

            // Step 2: Define a local function to attempt posting
            async Task<string> AttemptPostAsync()
            {
                //if (!string.IsNullOrEmpty(request.VideoUrl))
                //{
                //    var containerId = await CreateVideoContainerAsync(
                //        request.PageId,
                //        request.AccessToken,
                //        request.PageAccessToken,
                //        request.VideoUrl,
                //        request.Caption);

                //    return await PublishMediaAsync(request.IgBusinessAccountId, request.PageAccessToken, containerId);
                //}

                if (request.ImageUrls == null)
                    throw new InvalidOperationException("Instagram post requires image.");

                if (request.ImageUrls.Count > 1)
                {
                    var containerId = await CreateCarouselContainerAsync(
                        request.IgBusinessAccountId,
                        request.PageAccessToken,
                        request.ImageUrls,
                        request.Caption);

                    return await PublishMediaAsync(request.IgBusinessAccountId, request.PageAccessToken, containerId);
                }

                if (request.ImageUrls.Count == 1)
                {
                    var containerId = await CreateImageContainerAsync(
                        request.IgBusinessAccountId,
                        request.PageAccessToken,
                        request.ImageUrls[0],
                        request.Caption);

                    return await PublishMediaAsync(request.IgBusinessAccountId, request.PageAccessToken, containerId);
                }

                throw new InvalidOperationException("Instagram post requires image.");
            }

            try
            {
                // Step 3: Try posting with current page token
                var platformPostId = await AttemptPostAsync();
                await _postRepo.SavePostIdAsync(request.InternalPostID, platformPostId, PostPlatformId);
                return platformPostId;
            }
            catch (UnauthorizedException)
            {
                // Step 4: Page token expired → refresh using user token
                var token = await _tokenService.RefreshPageIdAsync(request.AccessToken, "instagram", PostPlatformId);

                request.PageAccessToken = token.PageAccessToken;
                request.PageId = token.PageId;
                request.IgBusinessAccountId = token.InstagramBusinessAccountId;

                // Retry posting with refreshed page token
                var platformPostId = await AttemptPostAsync();
                await _postRepo.SavePostIdAsync(request.InternalPostID, platformPostId, 0);
                return platformPostId;
            }
        }

        /* =====================================================
         * HELPERS
         * =====================================================*/
        private async Task<string> PostForIdAsync(string url, HttpContent content)
        {
            var response = await _httpClient.PostAsync(url, content);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                var errorObj = JsonSerializer.Deserialize<InstagramErrorWrapper>(
                    json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (errorObj?.Error?.Type == "OAuthException" ||
                    errorObj?.Error?.Code == 190)
                {
                    throw new UnauthorizedException(json);
                }

                throw new Exception(json);
            }

            var result = JsonSerializer.Deserialize<InstagramMediaResponse>(
                json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (string.IsNullOrEmpty(result?.id))
                throw new InvalidOperationException($"Instagram API error: {json}");

            return result.id;
        }

        //private async Task WaitForContainerReady(string containerId, string accessToken)
        //{
        //    var url = $"https://graph.facebook.com/v18.0/{containerId}?fields=status_code&access_token={accessToken}";

        //    for (int i = 0; i < 10; i++)
        //    {
        //        await Task.Delay(3000);

        //        var response = await _httpClient.GetAsync(url);
        //        response.EnsureSuccessStatusCode();

        //        var json = await response.Content.ReadAsStringAsync();
        //        var status = JsonSerializer.Deserialize<InstagramContainerStatusResponse>(json);

        //        if (status?.status_code == "FINISHED")
        //            return;

        //        if (status?.status_code == "ERROR")
        //            throw new InvalidOperationException("Instagram video processing failed.");
        //    }

        //    throw new TimeoutException("Instagram video processing timeout.");
        //}
    }
}
