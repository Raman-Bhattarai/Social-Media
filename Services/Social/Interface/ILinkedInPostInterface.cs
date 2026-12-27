using Model.SocialModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Interface
{
    public interface ILinkedInPostInterface
    {
        Task<string> PostTextAsync(string accessToken, string authorUrn, string text, long internalPostID);
        Task<string> PostImagesAsync(string accessToken, string authorUrn, string text, List<string> imageAssetUrns, long internalPostID);
        // Task<string> PostVideoAsync(string accessToken, string authorUrn, string text, string videoAssetUrn, long internalPostID);
        Task<string> CreatePostAsync(LinkedInCreatePostRequest request, long PostPlatformId);
    }
}
