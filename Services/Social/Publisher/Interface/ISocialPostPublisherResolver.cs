using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Publisher.Interface
{
    public interface ISocialPostPublisherResolver
    {
        ISocialPostPublisher Resolve(SocialPlatform platform);
    }
}
