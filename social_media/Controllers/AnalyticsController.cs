using Microsoft.AspNetCore.Mvc;
using Model.Model;
using Services;
using Services.Social;
using Services.Social.Service;

namespace social_media.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AnalyticsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public AnalyticsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpPost, Route("~/api/facebook/analytics")]
        public async Task<IActionResult> GetFacebookPostInsightsAsync(long platformPostId)
        {
            var data = await _unitOfWork.analyticsService.GetFacebookPostInsightsAsync(platformPostId);
            return Ok(data);
        }

        [HttpPost, Route("~/api/instagram/analytics")]
        public async Task<IActionResult> GetInstagramPostInsightsAsync(long platformPostId)
        {
            var data = await _unitOfWork.analyticsService.GetInstagramPostInsightsAsync(platformPostId);
            return Ok(data);
        }

        [HttpPost, Route("~/api/linkedin/analytics")]
        public async Task<IActionResult> GetLinkedInPostInsightsAsync(long platformPostId)
        {
            var data = await _unitOfWork.analyticsService.GetLinkedInPostInsightsAsync(platformPostId);
            return Ok(data);
        }

        [HttpPost, Route("~/api/twitter/analytics")]
        public async Task<IActionResult> GetTweetInsightsAsync(long platformPostId)
        {
            var data = await _unitOfWork.analyticsService.GetTweetInsightsAsync(platformPostId);
            return Ok(data);
        }
    }
}
