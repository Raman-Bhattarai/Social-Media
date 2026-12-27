using Model.PostCredentials;
using Services.BackgroundWorkers.Repo;
using Services.Social;
using Services.Token.Interface;
using Services.Token.TokenServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading.Tasks;

namespace Services.Token.Service
{
    public class TokenService : ITokenInterface
    {
        private readonly IPostRepo _postRepo;
        private readonly ICryptoInterface _cryptoService;
        private readonly ITokenRefresherResolver _tokenRefresherResolver;
        private readonly HttpClient _http;

        public TokenService(IPostRepo postRepo, ICryptoInterface cryptoService, ITokenRefresherResolver tokenRefresherResolver, HttpClient http)
        {
            _postRepo = postRepo;
            _cryptoService = cryptoService;
            _tokenRefresherResolver = tokenRefresherResolver;
            _http = http;
        }

        public async Task<TokenRefreshModel> GetDecryptedCredentialAsync(
            long scheduleId)
        {
            var credential = await _postRepo.GetRefreshCredentials(scheduleId);

            if (credential == null)
                throw new Exception("Social account not connected");

            try
            {
                credential.AccessToken = _cryptoService.Decrypt(credential.AccessToken);

                if (!string.IsNullOrWhiteSpace(credential.RefreshToken))
                {
                    credential.RefreshToken = _cryptoService.Decrypt(credential.RefreshToken);
                }
            }
            catch (Exception)
            {
                throw new SecurityException("Failed to decrypt social credentials");
            }

            return credential;
        }

        public async Task<TokenRefreshModel> GetEncryptedCredentialAsync(TokenRefreshModel credential)
        {
            if (!string.IsNullOrWhiteSpace(credential.AccessToken))
            {
                credential.AccessToken =
                    _cryptoService.Encrypt(credential.AccessToken);
            }

            if (!string.IsNullOrWhiteSpace(credential.RefreshToken))
            {
                credential.RefreshToken =
                    _cryptoService.Encrypt(credential.RefreshToken);
            }

            return credential;
        }

        public async Task RefreshAndPersistTokenAsync(
            TokenRefreshModel credential, SocialPlatform Platform)
        {
            var refresher = _tokenRefresherResolver.Resolve(Platform);

            var refreshResponse = await refresher.RefreshAsync(credential);

            credential.AccessToken = refreshResponse.AccessToken;

            credential.AccessTokenExpiresAt =
                DateTime.UtcNow.AddSeconds(refreshResponse.ExpiresIn);

            if (!string.IsNullOrEmpty(refreshResponse.RefreshToken))
            {
                credential.RefreshToken = refreshResponse.RefreshToken;

                if (refreshResponse.RefreshTokenExpiresIn.HasValue)
                {
                    credential.RefreshTokenExpiresAt =
                        DateTime.UtcNow.AddSeconds(
                            refreshResponse.RefreshTokenExpiresIn.Value);
                }
            }

            credential.LastTokenRefreshAt = DateTime.UtcNow;

            // 🔐 Encrypt before saving
            credential = await GetEncryptedCredentialAsync(credential);

            await _postRepo.UpdateCredentialAsync(credential);
        }

        public async Task<PageModel> RefreshPageIdAsync(string accessToken, string platform, long postPlatformId)
        {
            var url =
                $"https://graph.facebook.com/v18.0/me/accounts" +
                $"?fields=id,name,access_token,instagram_business_account" +
                $"&access_token={accessToken}";

            var response = await _http.GetFromJsonAsync<MetaPagesResponse>(url);

            if (response?.data == null || response.data.Count == 0)
                throw new Exception("No Facebook pages found for this user.");

            // You can choose logic here:
            // first page, matching page name, stored page, etc.
            var page = response.data.First();

            if (platform.Equals("facebook", StringComparison.OrdinalIgnoreCase))
            {
                var page_access_token = _cryptoService.Encrypt(page.access_token);

                await _postRepo.UpdatePageCredentials(page.id, page_access_token, null, postPlatformId);

                return new PageModel
                {
                    Platform = "facebook",
                    PageId = page.id,
                    PageAccessToken = page.access_token
                };
            }

            if (platform.Equals("instagram", StringComparison.OrdinalIgnoreCase))
            {
                if (page.instagram_business_account == null)
                    throw new Exception(
                        "Instagram Business Account not connected to this Facebook Page.");

                var page_access_token = _cryptoService.Encrypt(page.access_token);

                await _postRepo.UpdatePageCredentials(page.id, page_access_token, page.instagram_business_account.id, postPlatformId);

                return new PageModel
                {
                    Platform = "instagram",
                    PageId = page.id,
                    PageAccessToken = page.access_token,
                    InstagramBusinessAccountId =
                        page.instagram_business_account.id
                };
            }

            throw new Exception("Unsupported platform");
        }
    }
}
