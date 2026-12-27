using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Token.Interface
{
    public interface ITokenRefresher
    {
        Task<TokenRefreshResponse> RefreshAsync(TokenRefreshModel credentials);
    }
}
