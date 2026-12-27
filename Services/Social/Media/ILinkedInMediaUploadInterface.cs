using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Media
{
    public interface ILinkedInMediaUploadInterface
    {
        Task UploadImageAsync(string accessToken, string ownerUrn, string storagePath, long internalPostID);
        //Task UploadVideoAsync(string accessToken, string ownerUrn, string storagePath, long internalPostID);
    }
}
