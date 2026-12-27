using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Publisher.Interface
{
    public interface ISocialPostPublisher
    {
        SocialPlatform Platform { get; }
        Task<string> PublishAsync(ScheduledPostPayload request);
    }
}
