using Dapper;
using Helper.DBHelper;
using Model;
using Model.Model;
using Services.Interface;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Services.Service
{
    public class MediaService : IMediaInterface
    {
        public async Task<MediaFilesResponse> MediaFiles(MediaFilesModel request)
        {
            var res = new MediaFilesResponse();
            try
            {
                var sql = "sp_media_files";
                var parameters = new DynamicParameters();

                parameters.Add("@flag", request.Flag);
                parameters.Add("@media_id", request.MediaID);
                parameters.Add("@user_id", request.UserID);
                parameters.Add("@auth_code", request.AuthCode);
                parameters.Add("@file_type",
                    string.IsNullOrWhiteSpace(request.FileType)
                        ? null
                        : request.FileType.ToUpper());

                if (request.Images != null && request.Images.Any())
                {
                    var tempName = new List<string>();
                    var tempStorage = new List<string>();

                    foreach (var imgItem in request.Images)
                    {
                        if (string.IsNullOrEmpty(imgItem.Image))
                            continue;

                        var img = Convert.FromBase64String(imgItem.Image);
                        var imagename = DateTime.Now.Ticks + ".jpg";

                        var imagePath = PathConstant.media_loc(request.UserID, "image");
                        if (!Directory.Exists(imagePath))
                        {
                            Directory.CreateDirectory(imagePath);
                        }

                        using var ms = new MemoryStream(img);
                        using (var image = System.Drawing.Image.FromStream(ms))
                        {
                            image.Save(Path.Combine(imagePath, imagename), ImageFormat.Jpeg);
                        }

                        tempName.Add(imagename);
                        tempStorage.Add(PathConstant.media_url(request.UserID, "image", imagename));
                    }

                    var fileNames = string.Join(",", tempName);
                    var filePaths = string.Join(",", tempStorage);
                    parameters.Add("@file_name", fileNames);
                    parameters.Add("@storage_path", filePaths);
                }
                else
                {
                    parameters.Add("@file_name", null);
                    parameters.Add("@storage_path", null);
                }

                // Images can be saved after success from this
                var data = await DBHelper.RunProc<dynamic>(sql, parameters);

                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.MediaFilesList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    var firstRecord = data.First();
                    res.StatusCode = firstRecord.StatusCode;
                    res.Message = firstRecord.Message;
                    res.MediaFilesList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.MediaFilesList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }

            return res;
        }

        // This method is not Needed but still kept if needed in future.
        //public async Task<PostMediaResponse> PostMedia(PostMediaModel request)
        //{
        //    var res = new PostMediaResponse();
        //    try
        //    {
        //        var sql = "sp_post_media";
        //        var parameters = new DynamicParameters();

        //        parameters.Add("@flag", request.Flag);
        //        parameters.Add("@post_media_id", request.PostMediaID);
        //        parameters.Add("@post_id", request.PostID);
        //        parameters.Add("@media_id", request.MediaID);

        //        var data = await DBHelper.RunProc<dynamic>(sql, parameters);

        //        if (data.Any() && data.First().Message == null)
        //        {
        //            res.StatusCode = 200;
        //            res.Message = "Success";
        //            res.PostMediaList = data.ToList();
        //        }
        //        else if (data.Any() && data.First().Message != null)
        //        {
        //            var firstRecord = data.First();
        //            res.StatusCode = firstRecord.StatusCode;
        //            res.Message = firstRecord.Message;
        //            res.PostMediaList = null;
        //        }
        //        else
        //        {
        //            res.StatusCode = 400;
        //            res.Message = "No Data";
        //            res.PostMediaList = null;
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        res.StatusCode = 500;
        //        res.Message = $"Internal server error: {ex.Message}";
        //    }

        //    return res;
        //}
    }
}
