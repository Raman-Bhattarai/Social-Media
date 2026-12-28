using Dapper;
using Helper.DBHelper;
using Model;
using Model.Model;
using Newtonsoft.Json;
using Services.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Service
{
    public class PostsService : IPostsInterface
    {
        public async Task<PostResponse> Post(PostsModel request)
        {
            var res = new PostResponse();
            try
            {
                var sql = "sp_posts";
                var parameters = new DynamicParameters();

                parameters.Add("@id", request.PostID);
                parameters.Add("@flag", request.Flag);
                parameters.Add("@user_id", request.UserID);
                parameters.Add("@auth_code", request.AuthCode);
                parameters.Add("@post_content", request.PostContent);
                parameters.Add("@media_type", request.MediaType);
                parameters.Add("@schedule_type", request.ScheduleType);
                parameters.Add("@scheduled_at", request.ScheduledAt);
                parameters.Add("@imgurl", PathConstant.file_url_logo());
                parameters.Add("@media_id",
                    request.MediaID != null
                    ? JsonConvert.SerializeObject(request.MediaID)
                    : null);

                parameters.Add("@platform_id",
                    request.PlatformID != null
                    ? JsonConvert.SerializeObject(request.PlatformID)
                    : null);

                var data = await DBHelper.RunProc<dynamic>(sql, parameters);

                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.PostList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    var firstRecord = data.First();
                    res.StatusCode = firstRecord.StatusCode;
                    res.Message = firstRecord.Message;
                    res.PostList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.PostList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }

            return res;
        }

        public async Task<PostPlatformResponse> PostPlatform(PostPlatformModel request)
        {
            var res = new PostPlatformResponse();
            try
            {
                var sql = "sp_post_platform";
                var parameters = new DynamicParameters();

                parameters.Add("@userid", request.UserID);
                parameters.Add("@authcode", request.AuthCode);
                parameters.Add("@flag", request.Flag);
                parameters.Add("@post_platform_id", request.PostPlatformID);
                parameters.Add("@post_id", request.PostID);
                parameters.Add("@platform_post_id", request.PlatformPostID);
                parameters.Add("@platform_content", request.PlatformContent);

                var data = await DBHelper.RunProc<dynamic>(sql, parameters);

                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.PostPlatformList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    var firstRecord = data.First();
                    res.StatusCode = firstRecord.StatusCode;
                    res.Message = firstRecord.Message;
                    res.PostPlatformList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.PostPlatformList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }

            return res;
        }

        public async Task<SchedulesResponse> Schedules(SchedulesModel request)
        {
            var res = new SchedulesResponse();
            try
            {
                var sql = "sp_schedules";
                var parameters = new DynamicParameters();

                parameters.Add("@flag", request.Flag);
                parameters.Add("@user_id", request.UserID);
                parameters.Add("@auth_code", request.AuthCode);
                parameters.Add("@schedule_id", request.ScheduleID);
                parameters.Add("@post_platform_id", request.PostPlatformID);
                parameters.Add("@schedule_type", request.ScheduleType);
                parameters.Add("@scheduled_at", request.ScheduledAt);
                parameters.Add("@status", request.Status);

                var data = await DBHelper.RunProc<dynamic>(sql, parameters);

                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.SchedulesList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    var firstRecord = data.First();
                    res.StatusCode = firstRecord.StatusCode;
                    res.Message = firstRecord.Message;
                    res.SchedulesList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.SchedulesList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }

            return res;
        }
    }
}
