using Microsoft.AspNetCore.Mvc;
using Model.Model;
using Services;

namespace social_media.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public AuthController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpPost, Route("~/api/user/register")]
        public async Task<IActionResult> UserRegister(UserRegisterModel req)
        {
            var data = await _unitOfWork.authService.UserRegister(req);
            return Ok(data);
        }

        [HttpPost, Route("~/api/user/login")]
        public async Task<IActionResult> UserLogin(UserLoginModel req)
        {
            var data = await _unitOfWork.authService.UserLogin(req);
            return Ok(data);
        }

        [HttpPost, Route("~/api/user/logout")]
        public async Task<IActionResult> UserLogout(UserLogoutModel req)
        {
            var data = await _unitOfWork.authService.UserLogout(req);
            return Ok(data);
        }

        [HttpPost, Route("~/api/user/update/profile")]
        public async Task<IActionResult> UserProfileUpdate(UserProfileUpdateModel req)
        {
            var data = await _unitOfWork.authService.UserProfileUpdate(req);
            return Ok(data);
        }

        [HttpPost, Route("~/api/user/update/password")]
        public async Task<IActionResult> UserPasswordUpdate(UserPasswordUpdateModel req)
        {
            var data = await _unitOfWork.authService.UserPasswordUpdate(req);
            return Ok(data);
        }
    }
}
