using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social.Media
{
    public interface ITwitterMediaUploadInterface
    {
        Task UploadImageAsync(string accessToken, string filePath, long internalMediaId);
        //Task UploadVideoAsync(string accessToken, string filePath, long internalMediaId);
    }
}
