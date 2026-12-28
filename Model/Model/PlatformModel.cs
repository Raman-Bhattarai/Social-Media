using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.Model
{
    public class PlatformModel
    {
        public int UserID { get; set; }
        public string? AuthCode { get; set; }
        public string Flag { get; set; }
        public int? PlatformID { get; set; }
        public string? PlatformName { get; set; }
        public string? PlatformIcon { get; set; }
        public string? ClientID { get; set; }
        public string? ClientSecret { get; set; }
    }
    public class PlatformResponse : CommonResponse
    {
        public List<dynamic>? PlatformList { get; set; }
    }

    public class SocialAccountModel
    {
        public string Flag { get; set; }
        public int? SocialID { get; set; }
        public int? UserID { get; set; }
        public string? AuthCode { get; set; }
        public int? PlatformID { get; set; }
        public string? IgBusinessAccountId { get; set; }
        public string? IdOrUrn { get; set; }
        public string? PageAccessToken { get; set; }
        public string? AccountName { get; set; }
        public string? AccountType { get; set; }
        public string? AccessToken { get; set; }
        public string? RefreshToken { get; set; }
        public double? AccessTokenExpiry { get; set; }
        public double? RefreshTokenExpiry { get; set; }
    }
    public class SocialAccountResponse : CommonResponse
    {
        public List<dynamic>? SocialAccountList { get; set; }
    }
}
