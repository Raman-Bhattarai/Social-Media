using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.PostCredentials
{
    public class TokenRefreshResponse
    {
        public string AccessToken { get; set; } = null!;
        public int ExpiresIn { get; set; }               // seconds
        public string? RefreshToken { get; set; }
        public int? RefreshTokenExpiresIn { get; set; }  // seconds
    }

    public class TokenRefreshModel
    {
        public long? SocialAccountID { get; set; }
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public string? ClientID { get; set; }
        public string? ClientSecret { get; set; }
        public DateTime? AccessTokenExpiresAt { get; set; }
        public DateTime? RefreshTokenExpiresAt { get; set; }
        public DateTime? LastTokenRefreshAt { get; set; }
    }

    public class PageModel
    {
        public string Platform { get; set; } 
        public string PageId { get; set; }
        public string PageAccessToken { get; set; }
        public string? InstagramBusinessAccountId { get; set; }
    }

    public class MetaRefreshResponse
    {
        public string access_token { get; set; }
        public int expires_in { get; set; }
    }

    public class LinkedInRefreshResponse
    {
        public string access_token { get; set; } = null!;
        public int expires_in { get; set; }
        public string? refresh_token { get; set; }
        public int? refresh_token_expires_in { get; set; }
    }

    public class TwitterRefreshResponse
    {
        public string token_type { get; set; } = null!;
        public int expires_in { get; set; }
        public string access_token { get; set; } = null!;
        public string? refresh_token { get; set; }
    }

    public class MetaPagesResponse
    {
        public List<MetaPage> data { get; set; }
    }

    public class MetaPage
    {
        public string id { get; set; }
        public string name { get; set; }
        public string access_token { get; set; }
        public InstagramBusinessAccount instagram_business_account { get; set; }
    }

    public class InstagramBusinessAccount
    {
        public string id { get; set; }
    }
}
