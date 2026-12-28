using Model;
using Model.SocialModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Services.Social.Media
{
    public class LinkedInMediaUploadService : ILinkedInMediaUploadInterface
    {
        private readonly HttpClient _httpClient;
        private readonly IPostRepo _postRepo;

        public LinkedInMediaUploadService(HttpClient httpClient, IPostRepo postRepo)
        {
            _httpClient = httpClient;
            _postRepo = postRepo;
        }

        /* =====================================================
         * IMAGE UPLOAD
         * =====================================================*/
        public async Task UploadImageAsync(
            string accessToken,
            string ownerUrn,
            string storagePath,
            long postPlatformID)
        {
            storagePath = PathConstant.media_path_from_url(storagePath);
            var bytes = await File.ReadAllBytesAsync(storagePath);
            var contentType = GetContentType(storagePath);

            var assetUrn =
                await UploadAsync(
                    accessToken,
                    ownerUrn,
                    bytes,
                    contentType,
                    isVideo: false);

            // Persist LinkedIn asset URN (Twitter-equivalent)
            await _postRepo.SaveMediaIdAsync(
                postPlatformID,
                storagePath,
                assetUrn);
        }

        /* =====================================================
         * VIDEO UPLOAD
         * =====================================================*/
        //public async Task UploadVideoAsync(
        //    string accessToken,
        //    string ownerUrn,
        //    string storagePath,
        //    long postPlatformID)
        //{
        //    var bytes = await File.ReadAllBytesAsync(storagePath);
        //    var contentType = GetContentType(storagePath);

        //    var assetUrn =
        //        await UploadAsync(
        //            accessToken,
        //            ownerUrn,
        //            bytes,
        //            contentType,
        //            isVideo: true);

        //    await _postRepo.SaveMediaIdAsync(
        //        postPlatformID,
        //        storagePath,
        //        assetUrn);
        //}

        /* =====================================================
         * CORE UPLOAD
         * =====================================================*/
        private async Task<string> UploadAsync(
            string accessToken,
            string ownerUrn,
            byte[] data,
            string contentType,
            bool isVideo)
        {
            var registerBody = new
            {
                registerUploadRequest = new
                {
                    owner = ownerUrn,
                    recipes = new[]
                    {
                isVideo
                    ? "urn:li:digitalmediaRecipe:feedshare-video"
                    : "urn:li:digitalmediaRecipe:feedshare-image"
            },
                    serviceRelationships = new[]
                    {
                new
                {
                    relationshipType = "OWNER",
                    identifier = "urn:li:userGeneratedContent"
                }
            }
                }
            };

            var registerResponse = await RegisterUploadAsync(
                accessToken,
                registerBody);

            await UploadBinaryAsync(
                registerResponse.Value.UploadMechanism.UploadRequest,
                data,
                contentType);

            return registerResponse.Value.Asset;
        }

        /* =====================================================
         * REGISTER UPLOAD
         * =====================================================*/
        private async Task<LinkedInRegisterUploadResponse> RegisterUploadAsync(
            string accessToken,
            object body)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.linkedin.com/v2/assets?action=registerUpload");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            request.Content = new StringContent(
                JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json");

            using var response = await _httpClient.SendAsync(request);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"LinkedIn upload registration failed. " +
                    $"StatusCode: {(int)response.StatusCode}, Response: {json}");
            }

            var result =
                JsonSerializer.Deserialize<LinkedInRegisterUploadResponse>(json);

            if (string.IsNullOrWhiteSpace(result?.Value?.Asset) ||
                string.IsNullOrWhiteSpace(
                    result.Value.UploadMechanism?.UploadRequest?.UploadUrl))
            {
                throw new InvalidOperationException(
                    "Invalid LinkedIn upload registration response.");
            }

            return result;
        }

        /* =====================================================
         * BINARY UPLOAD
         * =====================================================*/
        private async Task UploadBinaryAsync(
            LinkedInRegisterUploadResponse.HttpRequest uploadRequest,
            byte[] data,
            string contentType)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Put,
                uploadRequest.UploadUrl);

            foreach (var header in uploadRequest.Headers ?? new())
            {
                request.Headers.TryAddWithoutValidation(
                    header.Key,
                    header.Value);
            }

            request.Content = new ByteArrayContent(data);

            request.Content.Headers.ContentType =
                new MediaTypeHeaderValue(contentType);

            using var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();

                throw new HttpRequestException(
                    $"LinkedIn binary upload failed. " +
                    $"StatusCode: {(int)response.StatusCode}, Response: {error}");
            }
        }

        /* =====================================================
         * CONTENT TYPE RESOLVER
         * =====================================================*/
        private static string GetContentType(string path)
        {
            return Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                _ => "application/octet-stream"
            };
        }
    }
}