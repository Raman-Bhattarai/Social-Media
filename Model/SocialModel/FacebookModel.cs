using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.SocialModel
{
    public class FacebookCreatePostRequest
    {
        public string PageId { get; set; }
        public string AccessToken { get; set; }
        public string PageAccessToken { get; set; }
        public string Message { get; set; }

        public List<string> ImagePaths { get; set; } = new();
        public string VideoPath { get; set; }
    }

    public class FacebookPostResponse
    {
        public string id { get; set; }
    }

    public class FacebookMediaResponse
    {
        public string id { get; set; }
    }

    public class FacebookPostInsights
    {
        public int Impressions { get; set; }
        public int EngagedUsers { get; set; }

        public int Like { get; set; }
        public int Love { get; set; }
        public int Haha { get; set; }
        public int Wow { get; set; }
        public int Angry { get; set; }

        public int Clicks { get; set; }
        public DateTime FetchedTime { get; set; }
    }
}
