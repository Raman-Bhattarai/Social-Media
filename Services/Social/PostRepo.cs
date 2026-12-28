using Helper.DBHelper;
using Model.Model;
using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Services.Social
{
    public class PostRepo : IPostRepo
    {
        public Task SavePostIdAsync(long postPlatformId, string platformPostId, long? PostPlatformIdd) =>
            DBHelper.RunProcWithoutReturn(
                "sp_worker_post_platform",
                new
                {
                    flag = "U",
                    post_platform_id = postPlatformId > 0 ? postPlatformId : PostPlatformIdd,
                    platform_post_id = platformPostId
                }
            );

        public Task<string?> GetPostIdAsync(long postPlatformId) =>
            DBHelper.RunProcFirstOrDefault<string>(
                "sp_worker_post_platform",
                new
                {
                    flag = "G",
                    post_platform_id = postPlatformId
                }
            );

        public Task<AnalyticsCredentials?> GetAnalyticsCredentials(AnalyticsRequest request) =>
            DBHelper.RunProcFirstOrDefault<AnalyticsCredentials>(
                "sp_worker_post_platform",
                new
                {
                    flag = "AC",
                    userid = request.UserID,
                    authcode = request.AuthCode,
                    post_platform_id = request.PostPlatformID
                }
            );

        public async Task<PostData?> GetAllDataForPosting(long scheduleId)
        {
            var dbData = await DBHelper.RunProcFirstOrDefault<PostDataDb>(
                "sp_worker_post_platform",
                new
                {
                    flag = "GAC",
                    schedule_id = scheduleId
                });

            if (dbData == null)
                return null;

            return new PostData
            {
                AccessToken = dbData.AccessToken,
                RefreshToken = dbData.RefreshToken,
                PageAccessToken = dbData.PageAccessToken,
                IgBusinessId = dbData.IgBusinessId,
                PostPlatformID = dbData.PostPlatformID,
                IdOrUrn = dbData.IdOrUrn,
                Text = dbData.Text,
                ImagePaths = string.IsNullOrWhiteSpace(dbData.ImagePaths)
                            ? new List<string>()
                            : dbData.ImagePaths.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToList(),
                VideoPath = dbData.VideoPath
            };
        }

        public Task UpdateCredentialAsync(TokenRefreshModel credential) =>
            DBHelper.RunProcWithoutReturn(
                "sp_worker_social_account",
                new
                {
                    flag = "UC",
                    id = credential.SocialAccountID,
                    access_token_enc = credential.AccessToken,
                    refresh_token_enc = credential.RefreshToken,
                    access_token_expiry = credential.AccessTokenExpiresAt,
                    refresh_token_expiry = credential.RefreshTokenExpiresAt
                }
            );

        public Task<TokenRefreshModel?> GetRefreshCredentials(long scheduleId) =>
            DBHelper.RunProcFirstOrDefault<TokenRefreshModel>(
                "sp_worker_social_account",
                new
                {
                    flag = "GC",
                    schedule_id = scheduleId
                }
            );

        public Task<TokenRefreshModel?> GetTokenRefreshModel(long postPlatformID) =>
            DBHelper.RunProcFirstOrDefault<TokenRefreshModel>(
                "sp_worker_social_account",
                new
                {
                    flag = "GCC",
                    post_platform_id = postPlatformID
                }
            );

        public Task UpdatePageCredentials(string pageId, string accessToken, string? instagramBusinessAccountID, long postPlatformId) =>
            DBHelper.RunProcWithoutReturn(
                "sp_worker_social_account",
                new
                {
                    flag = "UPC",
                    id_or_urn = pageId,
                    page_access_token = accessToken,
                    ig_business_account_id = instagramBusinessAccountID,
                    post_platform_id = postPlatformId
                });

        public Task SaveMediaIdAsync(long postPlatformId, string storagePath, string media_id_string) =>
            DBHelper.RunProcWithoutReturn(
                "sp_post_media",
                new
                {
                    flag = "U",
                    post_platform_id = postPlatformId,
                    storage_path = storagePath,
                    status = "UPLOADED",
                    platform_media_id = media_id_string
                }
            );

        public async Task<List<string>> GetMediaListAsync(long postPlatformId)
        {
            var result = await DBHelper.RunProc<string>(
                "sp_post_media",
                new
                {
                    flag = "SML",
                    post_platform_id = postPlatformId
                }
            );

            return result.ToList();
        }

        public Task<string?> GetMediaIdAsync(long postPlatformId, string storagePath) =>
            DBHelper.RunProcFirstOrDefault<string>(
                "sp_post_media",
                new
                {
                    flag = "SMI",
                    storage_path = storagePath,
                    post_platform_id = postPlatformId
                }
            );

        public Task SaveAnalytics(AnalyticsDataModel request) =>
            DBHelper.RunProcWithoutReturn(
                "sp_analytics",
                new
                {
                    flag = "I",
                    post_platform_id = request.PostPlatformID,
                    impressions = request.Impressions,
                    reach = request.Reach,
                    likes = request.Likes,
                    comments = request.Comments,
                    shares = request.Shares,
                    clicks = request.Clicks,
                    fetched_at = request.FetchedTime
                });

        public Task<AnalyticsDataModel?> GetAnalyticsData(AnalyticsRequest request) =>
            DBHelper.RunProcFirstOrDefault<AnalyticsDataModel>(
                "sp_analytics",
                new
                {
                    flag = "SI",
                    userid = request.UserID,
                    authcode = request.AuthCode,
                    post_platform_id = request.PostPlatformID
                });
    }
}
