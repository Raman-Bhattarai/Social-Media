using Model.SocialModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Interface
{
    public interface ITwitterPostInterface
    {
        Task<string> PostTextAsync(string accessToken, string text, long internalPostId);
        Task<string> PostImagesAsync(string accessToken, string text, List<string> mediaIds, long internalPostId);
        // Task<string> PostVideoAsync(string accessToken, string text, string mediaId, long internalPostId);
        Task<string> CreatePostAsync(TwitterCreatePostRequest request, long PostPlatformId);
    }
}
