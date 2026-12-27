using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Token.Interface
{
    public interface ITokenRefresherResolver
    {
        ITokenRefresher Resolve(SocialPlatform platform);
    }
}
