using Model.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Interface
{
    public interface IPlatformInterface
    {
        Task<PlatformResponse> Platform(PlatformModel request);
        Task<SocialAccountResponse> SocialAccounnt(SocialAccountModel request);
    }
}
