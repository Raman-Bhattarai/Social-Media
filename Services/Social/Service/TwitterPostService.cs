using Model.SocialModel;
using Services.Social.Interface;
using Services.Social.Media;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Services.Social.Service
{
    public class TwitterPostService : ITwitterPostInterface
    {
        private readonly HttpClient _httpClient;
        private readonly IPostRepo _postRepo;
        private readonly ITwitterMediaUploadInterface _twitterMediaUploadService;

        public TwitterPostService(HttpClient httpClient, IPostRepo postRepo, ITwitterMediaUploadInterface twitterMediaUploadService)
        {
            _httpClient = httpClient;
            _postRepo = postRepo;
            _twitterMediaUploadService = twitterMediaUploadService;
        }

        /* =====================================================
         * TEXT TWEET
         * =====================================================*/
        public async Task<string> PostTextAsync(
            string accessToken,
            string text,
            long postPlatformId)
        {
            var body = new
            {
                text = text
            };

            return await SendTweetAsync(accessToken, body, postPlatformId);
        }

        /* =====================================================
         * IMAGE TWEET (MULTIPLE IMAGES)
         * =====================================================*/
        public async Task<string> PostImagesAsync(
            string accessToken,
            string text,
            List<string> storagePaths,
            long postPlatformId)
        {
            if (storagePaths == null || storagePaths.Count == 0)
                throw new ArgumentException("No media files provided");

            // 1️⃣ Upload each image
            foreach (var path in storagePaths)
            {
                await _twitterMediaUploadService.UploadImageAsync(
                    accessToken,
                    path,
                    postPlatformId);
            }

            var mediaIds = await _postRepo.GetMediaListAsync(postPlatformId);

            if (mediaIds == null || mediaIds.Count == 0)
                throw new InvalidOperationException("No media IDs found after upload");

            var body = new
            {
                text = text,
                media = new
                {
                    media_ids = mediaIds
                }
            };

            return await SendTweetAsync(accessToken, body, postPlatformId);
        }

        /* =====================================================
         * VIDEO TWEET (SINGLE VIDEO)
         * =====================================================*/
        // public async Task<string> PostVideoAsync(
        //     string accessToken,
        //     string text,
        //     string storagePath,
        //     long postPlatformId)
        // {
        //     if (string.IsNullOrWhiteSpace(storagePath))
        //         throw new ArgumentException("No video file provided");

        //     // 1️⃣ Upload video to Twitter
        //     await _twitterMediaUploadService.UploadVideoAsync(
        //         accessToken,
        //         storagePath,
        //         postPlatformId);

        //     // 2️⃣ Fetch uploaded video media ID
        //     var mediaIds =
        //         await _postRepo.GetMediaIdAsync(postPlatformId, storagePath);

        //     if (string.IsNullOrEmpty(mediaIds))
        //         throw new InvalidOperationException("LinkedIn video asset not found");

        //     // 3️⃣ Create tweet body
        //     var body = new
        //     {
        //         text = text,
        //         media = new
        //         {
        //             media_ids = new[] { mediaIds }
        //         }
        //     };

        //     // 4️⃣ Post tweet
        //     return await SendTweetAsync(accessToken, body, postPlatformId);
        // }

        /* =====================================================
         * REAL-WORLD UNIFIED METHOD
         * =====================================================*/
        public async Task<string> CreatePostAsync(TwitterCreatePostRequest request, long PostPlatformId)
        {
            // if (!string.IsNullOrEmpty(request.VideoMediaId))
            // {
            //     return await PostVideoAsync(
            //         request.AccessToken,
            //         request.Text,
            //         request.VideoMediaId,
            //         PostPlatformId);
            // }

            if (request.ImageMediaIds != null && request.ImageMediaIds.Any())
            {
                return await PostImagesAsync(
                    request.AccessToken,
                    request.Text,
                    request.ImageMediaIds,
                    PostPlatformId);
            }

            return await PostTextAsync(
                request.AccessToken,
                request.Text,
                PostPlatformId);
        }

        /* =====================================================
         * INTERNAL HELPER
         * =====================================================*/
        private async Task<string> SendTweetAsync(
            string accessToken,
            object body,
            long postPlatformId)
        {
            var existingTwitterId =
                await _postRepo.GetPostIdAsync(postPlatformId);

            if (!string.IsNullOrEmpty(existingTwitterId))
                return existingTwitterId;

            var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.twitter.com/2/tweets");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            request.Content = new StringContent(
                JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.SendAsync(request);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Twitter post failed: {json}");
            }

            var result = JsonSerializer.Deserialize<TwitterPostResponse>(json);

            if (result?.data?.id == null)
            {
                throw new Exception("Twitter did not return tweet ID");
            }

            await _postRepo.SavePostIdAsync(postPlatformId, result.data.id, 0);

            return result.data.id;
        }
    }
}
