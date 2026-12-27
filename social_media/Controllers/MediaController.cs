using Microsoft.AspNetCore.Mvc;
using Model.Model;
using Services;

namespace social_media.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MediaController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public MediaController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpPost, Route("~/api/media-files")]
        public async Task<IActionResult> MediaFiles(MediaFilesModel req)
        {
            var data = await _unitOfWork.mediaService.MediaFiles(req);
            return Ok(data);
        }

        [HttpPost, Route("~/api/post-media")]
        public async Task<IActionResult> PostMedia(PostMediaModel req)
        {
            var data = await _unitOfWork.mediaService.PostMedia(req);
            return Ok(data);
        }
    }
}
