using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model.Model
{
    public class UserRegisterModel
    {
        public string ComID { get; set; }
        public string FullName { get; set; }
        public string UserImage { get; set; }
        public string Address { get; set; }
        public string Contact { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
        public string Status { get; set; }
        public string Password { get; set; }
        public string NotificationToken { get; set; }
        public string LoginSource { get; set; }
    }

    public class RegisterResponse : CommonResponse
    {
        public List<dynamic>? RegisterList { get; set; }
    }

    public class UserLoginModel
    {
        public string Email { get; set; }
        public string ComID { get; set; }
        public string DeviceName { get; set; }
        public string Password { get; set; }
        public string NotificationToken { get; set; }
        public string Source { get; set; }
        public string LoginSource { get; set; }
        public string DeviceID { get; set; }
    }
    public class LoginResponse : CommonResponse
    {
        public List<dynamic>? LoginList { get; set; }
    }

    public class UserLogoutModel
    {
        public int UserID { get; set; }
        public string AuthCode { get; set; }
        public string ComID { get; set; }
    }
    public class LogoutResponse : CommonResponse
    {
        public List<dynamic>? LogoutList { get; set; }
    }

    public class UserProfileUpdateModel
    {
        public string ComID { get; set; }
        public int UserID { get; set; }
        public string Flag { get; set; }
        public string AuthCode { get; set; }
        public string? FullName { get; set; }
        public string? UserImage { get; set; }
        public string? Address { get; set; }
        public string? Contact { get; set; }
        public string? Email { get; set; }
    }
    public class ProfileUpdateResponse : CommonResponse
    {
        public List<dynamic>? ProfileUpdateList { get; set; }
    }

    public class UserPasswordUpdateModel
    {
        public int UserID { get; set; }
        public string Flag { get; set; }
        public string AuthCode { get; set; }
        public string OldPassword { get; set; }
        public string NewPassword { get; set; }
    }
    public class PasswordUpdateResponse : CommonResponse
    {
        public List<dynamic>? PasswordUpdateList { get; set; }
    }
}
