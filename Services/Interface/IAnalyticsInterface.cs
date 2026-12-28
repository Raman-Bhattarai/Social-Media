using Model.Model;
using Model.SocialModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Interface
{
    public interface IAnalyticsInterface
    {
        Task<FacebookPostInsights> GetFacebookPostInsightsAsync(AnalyticsRequest request);
        Task<InstagramPostInsights> GetInstagramPostInsightsAsync(AnalyticsRequest request);
        Task<LinkedInPostInsights> GetLinkedInPostInsightsAsync(AnalyticsRequest request);
        Task<TwitterPostInsights> GetTweetInsightsAsync(AnalyticsRequest request);

        //Task<AnalyticsResponse> Analytics(AnalyticsModel request);
        //Task<JobLogsResponse> Jobs(JobLogsModel request);
    }
}
