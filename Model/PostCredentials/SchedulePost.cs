using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.PostCredentials
{
    public class ScheduledPostPayload
    {
        public long ScheduleId { get; set; }
        public SocialPlatform Platform { get; set; }
    }

    public enum SocialPlatform
    {
        Facebook,
        Instagram,
        LinkedIn,
        Twitter
    }

    public class PostData
    {
        public string AccessToken { get; set; }
        public string? PageAccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public long PostPlatformID { get; set; }
        public string? IdOrUrn { get; set; }
        public string? IgBusinessId { get; set; }
        public string? Text { get; set; }
        public List<string>? ImagePaths { get; set; }
        public string? VideoPath { get; set; }
    }

    public sealed class PostDataDb
    {
        public string AccessToken { get; set; }
        public string? PageAccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public long PostPlatformID { get; set; }
        public string? IdOrUrn { get; set; }
        public string? IgBusinessId { get; set; }
        public string? Text { get; set; }

        // JSON string from SQL
        public string? ImagePaths { get; set; }

        public string? VideoPath { get; set; }
    }
}
