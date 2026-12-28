using Dapper;
using Helper.DBHelper;
using Model;
using Model.Model;
using Services.BackgroundWorkers.Repo;
using Services.Interface;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Service
{
    public class PlatformService : IPlatformInterface
    {
        private readonly ICryptoInterface _cryptoService;
        public PlatformService(ICryptoInterface cryptoService)
        {
            _cryptoService = cryptoService;
        }

        public async Task<PlatformResponse> Platform(PlatformModel request)
        {
            var res = new PlatformResponse();
            try
            {
                var sql = "sp_platform";
                var parameters = new DynamicParameters();

                parameters.Add("@userid", request.UserID);
                parameters.Add("@authcode", request.AuthCode);
                parameters.Add("@flag", request.Flag);
                parameters.Add("@platform_id", request.PlatformID);
                parameters.Add("@platform_name", request.PlatformName);
                parameters.Add("@client_secret", request.ClientSecret);
                parameters.Add("@client_id", request.ClientID);
                parameters.Add("@imgurl", PathConstant.file_url_logo());

                if (!string.IsNullOrEmpty(request.PlatformIcon))
                {
                    var img = Convert.FromBase64String(request.PlatformIcon);
                    var imagename = DateTime.Now.Ticks + ".jpg";
                    var image = System.Drawing.Image.FromStream(new MemoryStream(img));

                    var mediaLogoPath = PathConstant.file_loc_logo();
                    if (!Directory.Exists(mediaLogoPath))
                    {
                        Directory.CreateDirectory(mediaLogoPath);
                    }

                    image.Save(mediaLogoPath + imagename, ImageFormat.Jpeg);
                    parameters.Add("@icon", imagename);
                }
                else
                {
                    parameters.Add("@icon", null);
                }

                var data = await DBHelper.RunProc<dynamic>(sql, parameters);

                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.PlatformList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    var firstRecord = data.First();
                    res.StatusCode = firstRecord.StatusCode;
                    res.Message = firstRecord.Message;
                    res.PlatformList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.PlatformList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }

            return res;
        }

        public async Task<SocialAccountResponse> SocialAccounnt(SocialAccountModel request)
        {
            var res = new SocialAccountResponse();
            string[] allowed = { "I", "U", "S", "SI", "SPI", "DE", "RE", "R" };
            if (!allowed.Contains(request.Flag))
                return new SocialAccountResponse { StatusCode = 400, Message = "Invalid Flag" };
            try
            {
                var sql = "sp_social_account";
                var parameters = new DynamicParameters();

                // Convert TokenExpiry seconds → DateTime
                DateTime? accessTokenExpiry = request.AccessTokenExpiry.HasValue
                    ? DateTime.UtcNow.AddSeconds(request.AccessTokenExpiry.Value)
                    : (DateTime?)null;
                DateTime? refreshTokenExpiry = request.RefreshTokenExpiry.HasValue
                    ? DateTime.UtcNow.AddSeconds(request.RefreshTokenExpiry.Value)
                    : (DateTime?)null;

                parameters.Add("@flag", request.Flag);
                parameters.Add("@id", request.SocialID);
                parameters.Add("@user_id", request.UserID);
                parameters.Add("@auth_code", request.AuthCode);
                parameters.Add("@platform_id", request.PlatformID);
                parameters.Add("@ig_business_account_id", request.IgBusinessAccountId);
                parameters.Add("@id_or_urn", request.IdOrUrn);
                parameters.Add("@account_name", request.AccountName);
                parameters.Add("@account_type", request.AccountType);
                parameters.Add("@access_token_expiry", request.AccessTokenExpiry);
                parameters.Add("@refresh_token_expiry", request.RefreshTokenExpiry);
                parameters.Add("@access_token_expiry", accessTokenExpiry);
                parameters.Add("@refresh_token_expiry", refreshTokenExpiry);
                parameters.Add("@access_token_enc",
                    string.IsNullOrEmpty(request.AccessToken)
                        ? null
                        : _cryptoService.Encrypt(request.AccessToken));
                parameters.Add("@refresh_token_enc",
                    string.IsNullOrEmpty(request.RefreshToken)
                        ? null
                        : _cryptoService.Encrypt(request.RefreshToken));
                parameters.Add("@page_access_token",
                    string.IsNullOrEmpty(request.PageAccessToken)
                        ? null
                        : _cryptoService.Encrypt(request.PageAccessToken));

                var data = await DBHelper.RunProc<dynamic>(sql, parameters);

                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.SocialAccountList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    var firstRecord = data.First();
                    res.StatusCode = firstRecord.StatusCode;
                    res.Message = firstRecord.Message;
                    res.SocialAccountList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.SocialAccountList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }

            return res;
        }
    }
}
