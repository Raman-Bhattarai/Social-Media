using Model;
using Model.SocialModel;
using Services.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Services.Social.Media
{
    public class TwitterMediaUploadService : ITwitterMediaUploadInterface
    {
        private readonly HttpClient _httpClient;
        private readonly IPostRepo _postRepo;

        public TwitterMediaUploadService(HttpClient httpClient, IPostRepo postRepo)
        {
            _httpClient = httpClient;
            _postRepo = postRepo;   
        }

        /* =====================================================
         * IMAGE UPLOAD (SIMPLE)
         * =====================================================*/
        public async Task UploadImageAsync(
            string accessToken,
            string filePath,
            long internalMediaId)
        {
            filePath = PathConstant.media_path_from_url(filePath);
            if (!File.Exists(filePath))
                throw new FileNotFoundException(
                    "Image file not found.", filePath);

            var bytes = await File.ReadAllBytesAsync(filePath);

            if (bytes.Length > 5 * 1024 * 1024)
                throw new InvalidOperationException(
                    "Image exceeds the 5 MB simple upload limit.");

            var contentType = GetContentType(filePath);

            if (contentType == "application/octet-stream")
                throw new NotSupportedException(
                    "Unsupported image format.");

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                "https://api.x.com/2/media/upload");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            var content = new MultipartFormDataContent();

            var imageContent = new ByteArrayContent(bytes);

            imageContent.Headers.ContentType =
                new MediaTypeHeaderValue(contentType);

            content.Add(
                imageContent,
                "media",
                Path.GetFileName(filePath));

            content.Add(
                new StringContent("tweet_image"),
                "media_category");

            request.Content = content;

            using var response = await _httpClient.SendAsync(request);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"X image upload failed. " +
                    $"StatusCode: {(int)response.StatusCode}, Response: {json}");
            }

            var result =
                JsonSerializer.Deserialize<TwitterMediaUploadResponse>(json);

            if (string.IsNullOrWhiteSpace(result?.Data?.Id))
            {
                throw new InvalidOperationException(
                    "X did not return a valid media ID.");
            }

            await _postRepo.SaveMediaIdAsync(
                internalMediaId,
                filePath,
                result.Data.Id);
        }

        private static string GetContentType(string path)
        {
            return Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };
        }

        /* =====================================================
         * VIDEO UPLOAD (CHUNKED – REQUIRED)
         * =====================================================*/
        //public async Task UploadVideoAsync(
        //    string accessToken,
        //    string filePath,
        //    long internalMediaId)
        //{
        //    var fileBytes = await File.ReadAllBytesAsync(filePath);
        //    var totalBytes = fileBytes.Length;

        //    // STEP 1: INIT
        //    var initResponse = await InitVideoUpload(accessToken, totalBytes);
        //    var mediaId = initResponse.media_id_string;

        //    // STEP 2: APPEND (chunked)
        //    const int chunkSize = 5 * 1024 * 1024; // 5MB
        //    int segmentIndex = 0;

        //    for (int i = 0; i < fileBytes.Length; i += chunkSize)
        //    {
        //        var chunk = fileBytes.Skip(i).Take(chunkSize).ToArray();
        //        await AppendVideoChunk(accessToken, mediaId, chunk, segmentIndex++);
        //    }

        //    // STEP 3: FINALIZE
        //    var finalizeResponse =
        //        await FinalizeVideoUpload(accessToken, mediaId);

        //    // STEP 4: WAIT FOR PROCESSING
        //    if (finalizeResponse.processing_info != null)
        //    {
        //        await WaitForVideoProcessing(
        //            accessToken,
        //            mediaId,
        //            finalizeResponse.processing_info);
        //    }

        //    await _postRepo.SaveMediaIdAsync(
        //        internalMediaId,
        //        filePath,
        //        mediaId);
        //}

        /* =====================================================
         * INTERNAL STEPS
         * =====================================================*/
        //private async Task<TwitterMediaUploadResponse> InitVideoUpload(
        //    string accessToken,
        //    int totalBytes)
        //{
        //    var content = new FormUrlEncodedContent(new Dictionary<string, string>
        //{
        //    { "command", "INIT" },
        //    { "media_type", "video/mp4" },
        //    { "total_bytes", totalBytes.ToString() }
        //});

        //    return await SendMediaCommand(accessToken, content);
        //}

        //private async Task AppendVideoChunk(
        //    string accessToken,
        //    string mediaId,
        //    byte[] chunk,
        //    int segmentIndex)
        //{
        //    var content = new MultipartFormDataContent
        //{
        //    { new StringContent("APPEND"), "command" },
        //    { new StringContent(mediaId), "media_id" },
        //    { new StringContent(segmentIndex.ToString()), "segment_index" },
        //    { new ByteArrayContent(chunk), "media" }
        //};

        //    await SendMediaCommand(accessToken, content);
        //}

        //private async Task<TwitterMediaUploadResponse> FinalizeVideoUpload(
        //    string accessToken,
        //    string mediaId)
        //{
        //    var content = new FormUrlEncodedContent(new Dictionary<string, string>
        //{
        //    { "command", "FINALIZE" },
        //    { "media_id", mediaId }
        //});

        //    return await SendMediaCommand(accessToken, content);
        //}

        //private async Task WaitForVideoProcessing(
        //    string accessToken,
        //    string mediaId,
        //    TwitterMediaProcessingInfo info)
        //{
        //    while (info.state == "pending" || info.state == "in_progress")
        //    {
        //        await Task.Delay(info.check_after_secs * 1000);

        //        var statusContent = new FormUrlEncodedContent(
        //            new Dictionary<string, string>
        //            {
        //            { "command", "STATUS" },
        //            { "media_id", mediaId }
        //            });

        //        var statusResponse =
        //            await SendMediaCommand(accessToken, statusContent);

        //        info = statusResponse.processing_info;

        //        if (info?.state == "failed")
        //            throw new Exception($"Twitter video processing failed: {info.error?.message}");
        //    }
        //}

        //private async Task<TwitterMediaUploadResponse> SendMediaCommand(
        //    string accessToken,
        //    HttpContent content)
        //{
        //    var request = new HttpRequestMessage(
        //        HttpMethod.Post,
        //        "https://upload.twitter.com/1.1/media/upload.json");

        //    request.Headers.Authorization =
        //        new AuthenticationHeaderValue("Bearer", accessToken);

        //    request.Content = content;

        //    var response = await _httpClient.SendAsync(request);
        //    response.EnsureSuccessStatusCode();

        //    var json = await response.Content.ReadAsStringAsync();
        //    return JsonSerializer.Deserialize<TwitterMediaUploadResponse>(json);
        //}
    }
}
