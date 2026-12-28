using Model.Model;
using Model.PostCredentials;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Social
{
    public interface IPostRepo
    {
        Task SavePostIdAsync(long postId, string platformPostId, long? PostPlatformId);
        Task<string?> GetPostIdAsync(long postPlatformId);
        Task<PostData?> GetAllDataForPosting(long scheduleId);
        Task UpdateCredentialAsync(TokenRefreshModel credential);
        Task UpdatePageCredentials(string pageId, string accessToken, string? instagramBusinessAccountID, long postPlatformId);
        Task<TokenRefreshModel?> GetRefreshCredentials(long scheduleId);
        Task<TokenRefreshModel?> GetTokenRefreshModel(long platformPostId);
        Task<AnalyticsCredentials?> GetAnalyticsCredentials(AnalyticsRequest request);
        Task SaveMediaIdAsync(long internalPostId, string storagePath, string media_id_string);
        Task<List<string>> GetMediaListAsync(long postPlatformId);
        Task<string?> GetMediaIdAsync(long postPlatformId, string storagePath);
        Task SaveAnalytics(AnalyticsDataModel request);
        Task<AnalyticsDataModel?> GetAnalyticsData(AnalyticsRequest request);
    }
}
