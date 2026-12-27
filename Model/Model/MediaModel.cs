using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace Model.Model
{
    public class MediaFilesModel
    {
        public string Flag { get; set; }
        public int? MediaID { get; set; }
        public int UserID { get; set; }
        public string AuthCode { get; set; }
        public string? FileType { get; set; }

        // Change from single string to a list of image objects
        public List<ImageItem>? Images { get; set; }
    }
    public class ImageItem
    {
        public string Image { get; set; }  // base64 string
    }
    public class MediaFilesResponse : CommonResponse
    {
        public List<dynamic>? MediaFilesList { get; set; }
    }

    public class PostMediaModel
    {
        public string Flag { get; set; }
        public int? PostMediaID { get; set; }
        public int? PostID { get; set; }
        public int? MediaID { get; set; }
    }
    public class PostMediaResponse : CommonResponse
    {
        public List<dynamic>? PostMediaList { get; set; }
    }
}
