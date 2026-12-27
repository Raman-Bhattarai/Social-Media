using Model.PostCredentials;
using Services.Token.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace Services.Token.TokenServices
{
    public class LinkedInTokenRefresher : ITokenRefresher
    {
        private readonly HttpClient _http;

        public LinkedInTokenRefresher(HttpClient http)
        {
            _http = http;
        }

        // This is used to refresh Access Token used by LinkedIn API
        public async Task<TokenRefreshResponse> RefreshAsync(TokenRefreshModel credentials)
        {
            var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = credentials.RefreshToken,
                ["client_id"] = credentials.ClientID,
                ["client_secret"] = credentials.ClientSecret
            });

            using var response = await _http.PostAsync("https://www.linkedin.com/oauth/v2/accessToken", content);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"LinkedIn token refresh failed. " +
                    $"StatusCode: {(int)response.StatusCode}, " +
                    $"Response: {responseBody}");
            }

            var body = System.Text.Json.JsonSerializer.Deserialize<LinkedInRefreshResponse>(responseBody);

            return new TokenRefreshResponse
            {
                AccessToken = body.access_token,
                ExpiresIn = body.expires_in,
                RefreshToken = string.IsNullOrWhiteSpace(body.refresh_token) ? credentials.RefreshToken : body.refresh_token,
                RefreshTokenExpiresIn = body.refresh_token_expires_in
            };
        }
    }
}
