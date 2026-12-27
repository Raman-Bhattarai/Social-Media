using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Token.Interface
{
    public interface ITokenInterface
    {
        Task<TokenRefreshModel> GetDecryptedCredentialAsync(long scheduleId);
        Task<TokenRefreshModel> GetEncryptedCredentialAsync(TokenRefreshModel credential);
        Task RefreshAndPersistTokenAsync(TokenRefreshModel credential, SocialPlatform Platform);
        Task<PageModel> RefreshPageIdAsync(string accessToken, string platform, long PostPlatformId);
    }
}
