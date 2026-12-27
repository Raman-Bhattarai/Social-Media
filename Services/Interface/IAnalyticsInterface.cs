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
        Task<FacebookPostInsights> GetFacebookPostInsightsAsync(long platformPostId);
        Task<InstagramPostInsights> GetInstagramPostInsightsAsync(long platformPostId);
        Task<LinkedInPostInsights> GetLinkedInPostInsightsAsync(long platformPostId);
        Task<TwitterPostInsights> GetTweetInsightsAsync(long platformPostId);

        //Task<AnalyticsResponse> Analytics(AnalyticsModel request);
        //Task<JobLogsResponse> Jobs(JobLogsModel request);
    }
}
