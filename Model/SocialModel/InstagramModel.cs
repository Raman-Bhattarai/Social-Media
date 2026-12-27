using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.SocialModel
{
    public class InstagramCreatePostRequest
    {
        public long InternalPostID { get; set; }
        public string PageId { get; set; }
        public string AccessToken { get; set; }
        public string PageAccessToken { get; set; }
        public string IgBusinessAccountId { get; set; } 
        public string Caption { get; set; }

        public List<string> ImageUrls { get; set; } = new();
        public string VideoUrl { get; set; }
    }

    public class InstagramPostInsights
    {
        public int Impressions { get; set; }
        public int Reach { get; set; }
        public int Engagement { get; set; }

        public int Likes { get; set; }
        public int Comments { get; set; }
        public int Saved { get; set; }
        public int Shares { get; set; }
        public DateTime FetchedTime { get; set; }
    }

    public class InstagramErrorWrapper
    {
        public InstagramError? Error { get; set; }
    }

    public class InstagramError
    {
        public string? Message { get; set; }
        public string? Type { get; set; }
        public int? Code { get; set; }
        public string? FbtraceId { get; set; }
    }
}
