using Model.SocialModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Interface
{
    public interface IInstagramPostInterface
    {
        Task<string> CreateImageContainerAsync(
            string igUserId,
            string pageAccessToken,
            string imageUrl,
            string caption);
        //Task<string> CreateVideoContainerAsync(
        //    string igUserId,
        //    string accessToken,
        //    string videoUrl,
        //    string caption);
        Task<string> CreateCarouselContainerAsync(
            string igUserId,
            string pageAccessToken,
            List<string> imageUrls,
            string caption);
        Task<string> PublishMediaAsync(
            string igUserId,
            string pageAccessToken,
            string creationId);
        Task<string> CreatePostAsync(InstagramCreatePostRequest request, long PostPlatformId);
    }
}
