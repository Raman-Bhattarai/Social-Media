using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.Model
{
    public class AnalyticsRequest
    {
        public int UserID { get; set; }
        public string? AuthCode { get; set; }
        public long PostPlatformID { get; set; }
    }

    public class AnalyticsDataModel
    {
        public long PostPlatformID { get; set; }
        public long Impressions { get; set; }
        public long Reach { get; set; }
        public long Likes { get; set; }
        public long Comments { get; set; }
        public long Shares { get; set; }
        public long Clicks { get; set; }
        public DateTime FetchedTime { get; set; }
    }

    public class AnalyticsCredentials
    {
        public string? PlatformPostId { get; set; }
        public string? OrganizationUrn { get; set; }
        public string? AccessToken { get; set; }
        public string? PageAccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public DateTime? AccessTokenExpiresAt { get; set; }
        public DateTime? RefreshTokenExpiresAt { get; set; }
    }
}
