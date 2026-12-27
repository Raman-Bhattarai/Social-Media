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
    public class LinkedInSchedulerPublisher : ISocialPostPublisher
    {
        private readonly ILinkedInPostInterface _linkedIn;
        private readonly IPostRepo _postRepo;
        private readonly ICryptoInterface _cryptoService;

        public LinkedInSchedulerPublisher(ILinkedInPostInterface linkedIn, IPostRepo postRepo, ICryptoInterface cryptoService)
        {
            _linkedIn = linkedIn;
            _postRepo = postRepo;
            _cryptoService = cryptoService;
        }

        public SocialPlatform Platform => SocialPlatform.LinkedIn;

        public async Task<string> PublishAsync(ScheduledPostPayload request)
        {
            var credential = await _postRepo.GetAllDataForPosting(request.ScheduleId);

            if (credential == null)
                throw new InvalidOperationException("No credential found for scheduled post.");

            if (string.IsNullOrWhiteSpace(credential.AccessToken))
                throw new InvalidOperationException("Access token is missing.");

            credential.AccessToken = _cryptoService.Decrypt(credential.AccessToken);

            var linkedInRequest = new LinkedInCreatePostRequest
            {
                AccessToken = credential.AccessToken,
                AuthorUrn = credential.IdOrUrn,
                Text = credential.Text,
                ImageAssetUrns = credential.ImagePaths ?? new(),
                //VideoAssetUrn = credential.VideoPath
            };

            return await _linkedIn.CreatePostAsync(linkedInRequest, credential.PostPlatformID);
        }
    }
}
