using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Model.SocialModel
{
    public class InstagramMediaResponse
    {
        public string id { get; set; }
    }

    public class LinkedInRegisterUploadResponse
    {
        [JsonPropertyName("value")]
        public RegisterUploadValue Value { get; set; }

        public class RegisterUploadValue
        {
            [JsonPropertyName("asset")]
            public string Asset { get; set; }

            [JsonPropertyName("uploadMechanism")]
            public UploadMechanism UploadMechanism { get; set; }
        }

        public class UploadMechanism
        {
            [JsonPropertyName(
                "com.linkedin.digitalmedia.uploading.MediaUploadHttpRequest")]
            public HttpRequest UploadRequest { get; set; }
        }

        public class HttpRequest
        {
            [JsonPropertyName("uploadUrl")]
            public string UploadUrl { get; set; }

            [JsonPropertyName("headers")]
            public Dictionary<string, string> Headers { get; set; }
        }
    }

    public class TwitterMediaUploadResponse
    {
        [JsonPropertyName("data")]
        public MediaData Data { get; set; }

        public class MediaData
        {
            [JsonPropertyName("id")]
            public string Id { get; set; }

            [JsonPropertyName("media_key")]
            public string MediaKey { get; set; }
        }
    }

    public class TwitterMediaProcessingInfo
    {
        public string state { get; set; } // pending, in_progress, succeeded, failed
        public int check_after_secs { get; set; }
        public TwitterMediaError? error { get; set; }
    }

    public class TwitterMediaError
    {
        public string message { get; set; }
    }
}
