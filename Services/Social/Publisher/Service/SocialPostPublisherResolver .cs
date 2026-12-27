using Model.PostCredentials;
using Services.Social.Publisher.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Publisher.Service
{
    public class SocialPostPublisherResolver : ISocialPostPublisherResolver
    {
        private readonly IEnumerable<ISocialPostPublisher> _publishers;

        public SocialPostPublisherResolver(IEnumerable<ISocialPostPublisher> publishers)
        {
            _publishers = publishers;
        }

        public ISocialPostPublisher Resolve(SocialPlatform platform)
        {
            var publisher = _publishers.FirstOrDefault(p => p.Platform == platform);

            if (publisher == null)
                throw new NotSupportedException($"Platform {platform} is not supported.");

            return publisher;
        }
    }
}
