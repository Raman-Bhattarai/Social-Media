using Microsoft.AspNetCore.Mvc;
using Model.Model;
using Services;

namespace social_media.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PostsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public PostsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpPost, Route("~/api/post")]
        public async Task<IActionResult> Post(PostsModel req)
        {
            var data = await _unitOfWork.postsService.Post(req);
            return Ok(data);
        }

        [HttpPost, Route("~/api/post-platform")]
        public async Task<IActionResult> PostPlatform(PostPlatformModel req)
        {
            var data = await _unitOfWork.postsService.PostPlatform(req);
            return Ok(data);
        }

        [HttpPost, Route("~/api/schedules")]
        public async Task<IActionResult> Schedules(SchedulesModel req)
        {
            var data = await _unitOfWork.postsService.Schedules(req);
            return Ok(data);
        }
    }
}
