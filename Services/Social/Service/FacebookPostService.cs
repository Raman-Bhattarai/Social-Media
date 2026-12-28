using Microsoft.Extensions.Logging;
using Model;
using Model.SocialModel;
using Services.Social.Interface;
using Services.Token.Interface;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Services.Social.Service
{
    public class FacebookPostService : IFacebookPostInterface
    {
        private readonly HttpClient _httpClient;
        private readonly IPostRepo _postRepo;
        private readonly ITokenInterface _tokenService;
        private readonly ILogger<FacebookPostService> _logger;

        public FacebookPostService(HttpClient httpClient, IPostRepo postRepo, ITokenInterface tokenService, ILogger<FacebookPostService> logger)
        {
            _httpClient = httpClient;
            _postRepo = postRepo;
            _tokenService = tokenService;
            _logger = logger;
        }

        /* =====================================================
         * TEXT POST
         * =====================================================*/
        public async Task<string> PostTextAsync(
            string pageId,
            string pageAccessToken,
            string message,
            long postPlatformId)
        {
            var existingPostId = await _postRepo.GetPostIdAsync(postPlatformId);
            if (!string.IsNullOrEmpty(existingPostId))
                return existingPostId;

            var url = $"https://graph.facebook.com/v18.0/{pageId}/feed";

            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                { "message", message },
                { "access_token", pageAccessToken }
            });

            var response = await _httpClient.PostAsync(url, content);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Facebook API Error: {Error}", json);

                if (json.Contains("OAuthException"))
                {
                    throw new UnauthorizedException(json);
                }

                throw new Exception($"Facebook error: {json}");
            }

            var result = JsonSerializer.Deserialize<FacebookPostResponse>(json);

            if (result?.id == null)
                throw new InvalidOperationException($"Facebook text post failed: {json}");

            return NormalizePostId(result.id);
        }

        /* =====================================================
         * UPLOAD PHOTO (LOCAL FILE → UNPUBLISHED)
         * =====================================================*/
        public async Task<string> UploadPhotoUnpublishedAsync(
            string pageId,
            string pageAccessToken,
            string imagePath,
            long postPlatformId)
        {
            var existingMediaIds = await _postRepo.GetMediaIdAsync(postPlatformId, imagePath);

            if (!string.IsNullOrEmpty(existingMediaIds))
                return existingMediaIds;

            imagePath = PathConstant.media_path_from_url(imagePath);
            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Image file not found", imagePath);

            var url = $"https://graph.facebook.com/v18.0/{pageId}/photos";

            using var form = new MultipartFormDataContent();
            using var fileStream = File.OpenRead(imagePath);

            var fileContent = new StreamContent(fileStream);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");

            form.Add(fileContent, "source", Path.GetFileName(imagePath));
            form.Add(new StringContent("false"), "published");
            form.Add(new StringContent(pageAccessToken), "access_token");

            var response = await _httpClient.PostAsync(url, form);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Facebook API Error: {Error}", json);

                if (json.Contains("OAuthException"))
                {
                    throw new UnauthorizedException(json);
                }

                throw new Exception($"Facebook error: {json}");
            }

            var result = JsonSerializer.Deserialize<FacebookMediaResponse>(json);

            if (result?.id == null)
                throw new InvalidOperationException($"Facebook photo upload failed: {json}");

            return result.id;
        }

        /* =====================================================
         * MULTI PHOTO POST
         * =====================================================*/
        public async Task<string> CreateMultiPhotoPostAsync(
            string pageId,
            string pageAccessToken,
            string message,
            List<string> mediaFbIds,
            long postPlatformId)
        {
            var existingPostId = await _postRepo.GetPostIdAsync(postPlatformId);
            if (!string.IsNullOrEmpty(existingPostId))
                return existingPostId;

            var url = $"https://graph.facebook.com/v18.0/{pageId}/feed";

            var payload = new Dictionary<string, string>
            {
                { "message", message },
                { "access_token", pageAccessToken }
            };

            for (int i = 0; i < mediaFbIds.Count; i++)
            {
                payload.Add(
                    $"attached_media[{i}]",
                    JsonSerializer.Serialize(new { media_fbid = mediaFbIds[i] })
                );
            }

            var content = new FormUrlEncodedContent(payload);
            var response = await _httpClient.PostAsync(url, content);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Facebook API Error: {Error}", json);

                if (json.Contains("OAuthException"))
                {
                    throw new UnauthorizedException(json);
                }

                throw new Exception($"Facebook error: {json}");
            }

            var result = JsonSerializer.Deserialize<FacebookPostResponse>(json);

            if (result?.id == null)
                throw new InvalidOperationException($"Facebook multi-photo post failed: {json}");

            return NormalizePostId(result.id);
        }

        /* =====================================================
         * VIDEO POST (LOCAL FILE + ASYNC PROCESSING)
         * =====================================================*/
        //public async Task<string> PostVideoAsync(
        //    string pageId,
        //    string accessToken,
        //    string videoPath,
        //    string description,
        //    long postPlatformId)
        //{
        //    var existingPostId = await _postRepo.GetPostIdAsync(postPlatformId);
        //    if (!string.IsNullOrEmpty(existingPostId))
        //        return existingPostId;

        //    if (!File.Exists(videoPath))
        //        throw new FileNotFoundException("Video file not found", videoPath);

        //    var url = $"https://graph.facebook.com/v18.0/{pageId}/videos";

        //    using var form = new MultipartFormDataContent();
        //    using var fileStream = File.OpenRead(videoPath);

        //    var videoContent = new StreamContent(fileStream);
        //    videoContent.Headers.ContentType = new MediaTypeHeaderValue("video/mp4");

        //    form.Add(videoContent, "source", Path.GetFileName(videoPath));
        //    form.Add(new StringContent(description ?? string.Empty), "description");
        //    form.Add(new StringContent(accessToken), "access_token");

        //    var response = await _httpClient.PostAsync(url, form);
        //    response.EnsureSuccessStatusCode();

        //    var json = await response.Content.ReadAsStringAsync();
        //    var result = JsonSerializer.Deserialize<FacebookPostResponse>(json);

        //    if (result?.id == null)
        //        throw new InvalidOperationException($"Facebook video upload failed: {json}");

        //    await WaitForVideoProcessingAsync(result.id, accessToken);
        //    await _postRepo.SavePostIdAsync(postPlatformId, result.id);

        //    return result.id;
        //}

        //private async Task WaitForVideoProcessingAsync(string videoId, string accessToken)
        //{
        //    for (int i = 0; i < 10; i++)
        //    {
        //        var url =
        //            $"https://graph.facebook.com/v18.0/{videoId}" +
        //            $"?fields=status&access_token={accessToken}";

        //        var response = await _httpClient.GetAsync(url);
        //        response.EnsureSuccessStatusCode();

        //        var json = await response.Content.ReadAsStringAsync();
        //        using var doc = JsonDocument.Parse(json);

        //        var status =
        //            doc.RootElement
        //               .GetProperty("status")
        //               .GetProperty("video_status")
        //               .GetString();

        //        if (status == "ready")
        //            return;

        //        if (status == "error")
        //            throw new InvalidOperationException($"Facebook video processing failed: {json}");

        //        await Task.Delay(3000);
        //    }

        //    throw new TimeoutException("Facebook video processing timeout");
        //}

        /* =====================================================
         * UNIFIED ENTRY POINT
         * =====================================================*/
        public async Task<string> CreatePostAsync(FacebookCreatePostRequest request, long PostPlatformId)
        {
            // if no page access token then get it using access token
            if (string.IsNullOrEmpty(request.PageAccessToken))
            {
                var token = await _tokenService.RefreshPageIdAsync(request.AccessToken, "facebook", PostPlatformId);

                request.PageAccessToken = token.PageAccessToken;
                request.PageId = token.PageId;
            }

            async Task<string> AttemptPostAsync()
            {
                _logger.LogInformation("Posting to Facebook Page {PageId}", request.PageId);

                //if (!string.IsNullOrEmpty(request.VideoPath))
                //{
                //    return await PostVideoAsync(
                //        request.PageId,
                //        request.AccessToken,
                //        request.VideoPath,
                //        request.Message,
                //        PostPlatformId);
                //}

                if (request.ImagePaths != null && request.ImagePaths.Any())
                {
                    var mediaIds = new List<string>();

                    foreach (var imagePath in request.ImagePaths)
                    {
                        var mediaId = await UploadPhotoUnpublishedAsync(
                            request.PageId,
                            request.PageAccessToken,
                            imagePath,
                            PostPlatformId);

                        mediaIds.Add(mediaId);
                    }

                    return await CreateMultiPhotoPostAsync(
                        request.PageId,
                        request.PageAccessToken,
                        request.Message,
                        mediaIds,
                        PostPlatformId);
                }

                return await PostTextAsync(
                    request.PageId,
                    request.PageAccessToken,
                    request.Message,
                    PostPlatformId);
            }

            try
            {
                var platformPostId = await AttemptPostAsync();
                await _postRepo.SavePostIdAsync(PostPlatformId, platformPostId, 0);
                return platformPostId;
            }
            catch (UnauthorizedException)
            {
                var token = await _tokenService.RefreshPageIdAsync(request.AccessToken, "facebook", PostPlatformId);

                request.PageAccessToken = token.PageAccessToken;
                request.PageId = token.PageId;

                _logger.LogInformation("Retrying posting to Facebook Page {PageId}", request.PageId);

                // Retry posting
                var platformPostId = await AttemptPostAsync();
                await _postRepo.SavePostIdAsync(PostPlatformId, platformPostId, 0);
                return platformPostId;
            }
        }

        private static string NormalizePostId(string id)
        {
            return id.Contains("_") ? id.Split('_').Last() : id;
        }
    }
}
