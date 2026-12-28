using Model.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Interface
{
    public interface IMediaInterface
    {
        Task<MediaFilesResponse> MediaFiles(MediaFilesModel request);
        //Task<PostMediaResponse> PostMedia(PostMediaModel request);
    }
}
