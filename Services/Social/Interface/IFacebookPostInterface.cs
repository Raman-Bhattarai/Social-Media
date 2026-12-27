using Model.SocialModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Interface
{
    public interface IFacebookPostInterface
    {
        Task<string> PostTextAsync(string pageId, string pageAccessToken, string message, long internalPostID);
        Task<string> UploadPhotoUnpublishedAsync(string pageId, string pageAccessToken, string imageUrl, long internalPostID);
        Task<string> CreateMultiPhotoPostAsync(string pageId, string pageAccessToken, string message, List<string> mediaFbIds, long internalPostID);
        //Task<string> PostVideoAsync(string pageId, string accessToken, string videoUrl, string description, long internalPostID);
        Task<string> CreatePostAsync(FacebookCreatePostRequest request, long PostPlatformId);
    }
}
