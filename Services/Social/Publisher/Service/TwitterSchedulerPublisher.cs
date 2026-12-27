using Model.PostCredentials;
using Model.SocialModel;
using Services.BackgroundWorkers.Repo;
using Services.Social.Interface;
using Services.Social.Publisher.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Publisher.Service
{
    public class TwitterSchedulerPublisher : ISocialPostPublisher
    {
        private readonly ITwitterPostInterface _twitter;
        private readonly IPostRepo _postRepo;
        private readonly ICryptoInterface _cryptoService;

        public TwitterSchedulerPublisher(ITwitterPostInterface twitter, IPostRepo postRepo, ICryptoInterface cryptoService)
        {
            _twitter = twitter;
            _postRepo = postRepo;
            _cryptoService = cryptoService;
        }

        public SocialPlatform Platform => SocialPlatform.Twitter;

        public async Task<string> PublishAsync(ScheduledPostPayload request)
        {
            var credential = await _postRepo.GetAllDataForPosting(request.ScheduleId);

            if (credential == null)
                throw new InvalidOperationException("No credential found for scheduled post.");

            if (string.IsNullOrWhiteSpace(credential.AccessToken))
                throw new InvalidOperationException("Access token is missing.");

            credential.AccessToken = _cryptoService.Decrypt(credential.AccessToken);

            var TwitterRequest = new TwitterCreatePostRequest
            {
                AccessToken = credential.AccessToken,
                UserId = credential.IdOrUrn,
                Text = credential.Text,
                ImageMediaIds = credential.ImagePaths ?? new(),
                //VideoMediaId = credential.VideoPath
            };

            return await _twitter.CreatePostAsync(TwitterRequest, credential.PostPlatformID);
        }
    }
}
