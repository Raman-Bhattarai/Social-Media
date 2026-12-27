using Microsoft.AspNetCore.Mvc;
using Model.Model;
using Services;

namespace social_media.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PlatformController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public PlatformController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpPost, Route("~/api/platform")]
        public async Task<IActionResult> Platform(PlatformModel req)
        {
            var data = await _unitOfWork.platformService.Platform(req);
            return Ok(data);
        }

        [HttpPost, Route("~/api/social-account")]
        public async Task<IActionResult> SocialAccounnt(SocialAccountModel req)
        {
            var data = await _unitOfWork.platformService.SocialAccounnt(req);
            return Ok(data);
        }
    }
}
