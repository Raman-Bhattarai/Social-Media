using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Model.Model;

namespace Services.Interface
{
    public interface IAuthInterface
    {
        Task<RegisterResponse> UserRegister(UserRegisterModel request);
        Task<LoginResponse> UserLogin(UserLoginModel request);
        Task<LogoutResponse> UserLogout(UserLogoutModel request);
        Task<ProfileUpdateResponse> UserProfileUpdate(UserProfileUpdateModel request);
        Task<PasswordUpdateResponse> UserPasswordUpdate(UserPasswordUpdateModel request);
        
        //Task<AdminLoginResponse> AdminLogin(AdminLoginModel request);
        //Task<AdminProfileUpdateResponse> AdminProfileUpdate(AdminProfileUpdateModel request);
        //Task<AdminPasswordUpdateResponse> AdminPasswordUpdate(AdminPasswordUpdateModel request);
    }
}
