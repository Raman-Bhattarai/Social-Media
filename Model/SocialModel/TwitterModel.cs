using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.SocialModel
{
    public class TwitterCreatePostRequest
    {
        public string AccessToken { get; set; }

        // Optional: only needed if you explicitly support multi-user posting
        public string? UserId { get; set; }

        public string Text { get; set; }

        // Twitter uses media IDs returned from upload endpoints
        public List<string> ImageMediaIds { get; set; } = new();

        // Twitter allows only ONE video per tweet
        public string? VideoMediaId { get; set; }
    }

    public class TwitterPostResponse
    {
        public TwitterPostData data { get; set; }
    }

    public class TwitterPostData
    {
        public string id { get; set; }
    }

    public class TwitterPostInsights
    {
        public int Likes { get; set; }
        public int Retweets { get; set; }
        public int Replies { get; set; }
        public int Quotes { get; set; }
        public DateTime FetchedTime { get; set; }
    }
}
