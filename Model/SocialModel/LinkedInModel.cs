using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.SocialModel
{
    public class LinkedInCreatePostRequest
    {
        public string AccessToken { get; set; }
        public string AuthorUrn { get; set; }   // urn:li:person:{id} OR urn:li:organization:{id}

        public string Text { get; set; }

        public List<string> ImageAssetUrns { get; set; } = new();
        public string VideoAssetUrn { get; set; }
    }

    public class LinkedInPostResponse
    {
        public string id { get; set; } // ugcPost URN
    }

    public class LinkedInPostInsights
    {
        public int Impressions { get; set; }
        public int Clicks { get; set; }
        public int Likes { get; set; }
        public int Comments { get; set; }
        public int Shares { get; set; }
        public DateTime FetchedTime { get; set; }
    }
}
