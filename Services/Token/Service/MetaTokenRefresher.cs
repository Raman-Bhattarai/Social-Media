using Model.PostCredentials;
using Services.Token.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;

namespace Services.Token.TokenServices
{
    public class MetaTokenRefresher : ITokenRefresher
    {
        private readonly HttpClient _http;

        public MetaTokenRefresher(HttpClient http)
        {
            _http = http;
        }

        // This is used to refresh User Access Token used by Facebook and Instagram
        public async Task<TokenRefreshResponse> RefreshAsync(TokenRefreshModel credentials)
        {
            var url =
                $"https://graph.facebook.com/v18.0/oauth/access_token" +
                $"?grant_type=fb_exchange_token" +
                $"&client_id={credentials.ClientID}" +
                $"&client_secret={credentials.ClientSecret}" +
                $"&fb_exchange_token={credentials.AccessToken}";

            var response = await _http.GetFromJsonAsync<MetaRefreshResponse>(url);

            return new TokenRefreshResponse
            {
                AccessToken = response.access_token,
                ExpiresIn = response.expires_in
            };
        }
    }
}
