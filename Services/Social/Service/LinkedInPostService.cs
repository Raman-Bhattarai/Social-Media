using Model.SocialModel;
using Services.Social.Interface;
using Services.Social.Media;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Services.Social
{
    public class LinkedInPostService : ILinkedInPostInterface
    {
        private readonly HttpClient _httpClient;
        private readonly IPostRepo _postRepo;
        private readonly ILinkedInMediaUploadInterface _linkedMediaUploadService;

        public LinkedInPostService(HttpClient httpClient, IPostRepo postRepo, ILinkedInMediaUploadInterface linkedMediaUploadService)
        {
            _httpClient = httpClient;
            _postRepo = postRepo;
            _linkedMediaUploadService = linkedMediaUploadService;
        }

        /* =====================================================
         * TEXT POST
         * =====================================================*/
        public async Task<string> PostTextAsync(
            string accessToken,
            string authorUrn,
            string text,
            long postPlatformId)
        {
            var body = BuildBasePost(authorUrn, text, "NONE", null);

            return await SendUgcPostAsync(accessToken, body, postPlatformId);
        }

        /* =====================================================
         * IMAGE POST (MULTIPLE IMAGES)
         * =====================================================*/
        public async Task<string> PostImagesAsync(
            string accessToken,
            string ownerUrn,
            string text,
            List<string> storagePaths,
            long postPlatformId)
        {
            if (storagePaths == null || storagePaths.Count == 0)
                throw new ArgumentException("No media files provided");

            foreach (var path in storagePaths)
            {
                await _linkedMediaUploadService.UploadImageAsync(
                    accessToken,
                    ownerUrn,
                    path,
                    postPlatformId);
            }
            var imageAssetUrns =
                await _postRepo.GetMediaListAsync(postPlatformId);

            if (imageAssetUrns == null || !imageAssetUrns.Any())
                throw new InvalidOperationException("No LinkedIn image assets found");

            var media = imageAssetUrns.Select(urn => new
            {
                status = "READY",
                media = urn
            }).ToList();

            var body = BuildBasePost(ownerUrn, text, "IMAGE", media);

            return await SendUgcPostAsync(accessToken, body, postPlatformId);
        }

        /* =====================================================
         * VIDEO POST (SINGLE VIDEO)
         * =====================================================*/
        // public async Task<string> PostVideoAsync(
        //     string accessToken,
        //     string ownerUrn,
        //     string text,
        //     string storagePath,
        //     long postPlatformId)
        // {
        //     if (string.IsNullOrWhiteSpace(storagePath))
        //         throw new ArgumentException("No video file provided");

        //     // 1️ Upload video to Twitter
        //     await _linkedMediaUploadService.UploadVideoAsync(
        //         accessToken,
        //         ownerUrn,
        //         storagePath,
        //         postPlatformId);

        //     // 2️ Fetch uploaded video media ID
        //     var mediaIds =
        //         await _postRepo.GetMediaIdAsync(postPlatformId, storagePath);

        //     if (string.IsNullOrEmpty(mediaIds))
        //         throw new InvalidOperationException("LinkedIn video asset not found");

        //     var media = new[]
        //     {
        //         new
        //         {
        //             status = "READY",
        //             media = mediaIds
        //         }
        //     };

        //     var body = BuildBasePost(ownerUrn, text, "VIDEO", media);

        //     return await SendUgcPostAsync(accessToken, body, postPlatformId);
        // }

        /* =====================================================
         * REAL-WORLD UNIFIED METHOD
         * =====================================================*/
        public async Task<string> CreatePostAsync(LinkedInCreatePostRequest request, long PostPlatformId)
        {
            // if (!string.IsNullOrEmpty(request.VideoAssetUrn))
            // {
            //     return await PostVideoAsync(
            //         request.AccessToken,
            //         request.AuthorUrn,
            //         request.Text,
            //         request.VideoAssetUrn,
            //         PostPlatformId);
            // }

            if (request.ImageAssetUrns != null && request.ImageAssetUrns.Any())
            {
                return await PostImagesAsync(
                    request.AccessToken,
                    request.AuthorUrn,
                    request.Text,
                    request.ImageAssetUrns,
                    PostPlatformId);
            }

            return await PostTextAsync(
                request.AccessToken,
                request.AuthorUrn,
                request.Text,
                PostPlatformId);
        }

        /* =====================================================
         * INTERNAL HELPERS
         * =====================================================*/
        private async Task<string> SendUgcPostAsync(string accessToken, object body, long postPlatformId)
        {
            var existingLinkedInId =
                await _postRepo.GetPostIdAsync(postPlatformId);

            if (!string.IsNullOrEmpty(existingLinkedInId))
                return existingLinkedInId;

            var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.linkedin.com/v2/ugcPosts");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            // Required LinkedIn Rest.li protocol version
            request.Headers.TryAddWithoutValidation(
                "X-Restli-Protocol-Version",
                "2.0.0");

            var jsonBody = JsonSerializer.Serialize(body);

            request.Content = new StringContent(
                jsonBody,
                Encoding.UTF8,
                "application/json");

            using var response = await _httpClient.SendAsync(request);

            var responseBody =
                await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"LinkedIn post creation failed. " +
                    $"StatusCode: {(int)response.StatusCode}, " +
                    $"Response: {responseBody}");
            }

            // LinkedIn returns the post URN in X-RestLi-Id
            if (!response.Headers.TryGetValues(
                    "X-RestLi-Id", out var headerValues))
            {
                throw new InvalidOperationException(
                    "LinkedIn did not return X-RestLi-Id header.");
            }

            var linkedInPostId = headerValues.FirstOrDefault();

            if (string.IsNullOrWhiteSpace(linkedInPostId))
            {
                throw new InvalidOperationException(
                    "LinkedIn returned an empty post ID.");
            }

            await _postRepo.SavePostIdAsync(
                postPlatformId,
                linkedInPostId, 0);

            return linkedInPostId;
        }

        private object BuildBasePost(
            string authorUrn,
            string text,
            string mediaCategory,
            object? media)
        {
            var shareContent = new Dictionary<string, object>
            {
                ["shareCommentary"] = new { text },
                ["shareMediaCategory"] = mediaCategory
            };

            if (media != null)
            {
                shareContent["media"] = media;
            }

            return new Dictionary<string, object>
            {
                ["author"] = authorUrn,
                ["lifecycleState"] = "PUBLISHED",

                ["specificContent"] = new Dictionary<string, object>
                {
                    ["com.linkedin.ugc.ShareContent"] = shareContent
                },

                ["visibility"] = new Dictionary<string, object>
                {
                    ["com.linkedin.ugc.MemberNetworkVisibility"] = "PUBLIC"
                }
            };
        }
    }
}
