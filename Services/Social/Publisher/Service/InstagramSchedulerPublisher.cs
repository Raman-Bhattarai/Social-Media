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
    public class InstagramSchedulerPublisher : ISocialPostPublisher
    {
        private readonly IInstagramPostInterface _instagram;
        private readonly IPostRepo _postRepo;
        private readonly ICryptoInterface _cryptoService;

        public InstagramSchedulerPublisher(IInstagramPostInterface instagram, IPostRepo postRepo, ICryptoInterface cryptoService)
        {
            _instagram = instagram;
            _postRepo = postRepo;
            _cryptoService = cryptoService;
        }

        public SocialPlatform Platform => SocialPlatform.Instagram;

        public async Task<string> PublishAsync(ScheduledPostPayload request)
        {
            var credential = await _postRepo.GetAllDataForPosting(request.ScheduleId);

            if (credential == null)
                throw new InvalidOperationException("No credential found for scheduled post.");

            if (string.IsNullOrWhiteSpace(credential.AccessToken))
                throw new InvalidOperationException("Access token is missing.");

            credential.AccessToken = _cryptoService.Decrypt(credential.AccessToken);
            if (!string.IsNullOrEmpty(credential.PageAccessToken))
                credential.PageAccessToken = _cryptoService.Decrypt(credential.PageAccessToken);

            var InstagramRequest = new InstagramCreatePostRequest
            {
                AccessToken = credential.AccessToken,
                PageAccessToken = credential.PageAccessToken,
                PageId = credential.IdOrUrn,
                IgBusinessAccountId = credential.IgBusinessId,
                Caption = credential.Text,
                ImageUrls = credential.ImagePaths ?? new(),
                //VideoUrl = credential.VideoPath
            };

            return await _instagram.CreatePostAsync(InstagramRequest, credential.PostPlatformID);
        }
    }
}
