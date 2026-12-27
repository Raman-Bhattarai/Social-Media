using Microsoft.Extensions.DependencyInjection;
using Model.PostCredentials;
using Services.Token.Interface;
using Services.Token.TokenServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Token.Service
{
    public class TokenRefresherResolver : ITokenRefresherResolver
    {
        private readonly IServiceProvider _provider;

        public TokenRefresherResolver(IServiceProvider provider)
        {
            _provider = provider;
        }

        // This is used to determine which platform's Access Token (Page Access Token for Meta) is to be refreshed if near expiry.
        public ITokenRefresher Resolve(SocialPlatform platform)
        {
            return platform switch
            {
                SocialPlatform.Facebook or SocialPlatform.Instagram =>
                    _provider.GetRequiredService<MetaTokenRefresher>(),

                SocialPlatform.LinkedIn =>
                    _provider.GetRequiredService<LinkedInTokenRefresher>(),

                SocialPlatform.Twitter =>
                    _provider.GetRequiredService<TwitterTokenRefresher>(),

                _ => throw new NotSupportedException(
                    $"Token refresh not supported for platform {platform}")
            };
        }
    }
}
