using Dapper;
using Helper.DBHelper;
using Model;
using Model.Model;
using Services.Interface;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Services.Service
{
    public class AuthService : IAuthInterface
    {
        public async Task<RegisterResponse> UserRegister(UserRegisterModel request)
        {
            var res = new RegisterResponse();
            try
            {
                var sql = "sp_user_register"; // Keep your stored procedure name
                var parameters = new DynamicParameters();

                // Map UserRegister properties to stored procedure parameters
                parameters.Add("@com_id", request.ComID);
                parameters.Add("@full_name", request.FullName);
                parameters.Add("@address", request.Address);
                parameters.Add("@contact", request.Contact);
                parameters.Add("@email", request.Email);
                parameters.Add("@password", request.Password);
                parameters.Add("@role", request.Role);
                parameters.Add("@status", request.Status);
                parameters.Add("@notification_token", request.NotificationToken);
                parameters.Add("@login_source", request.LoginSource);

                // Handle logo upload if provided
                if (!string.IsNullOrEmpty(request.UserImage))
                {
                    var img = Convert.FromBase64String(request.UserImage);
                    var imagename = DateTime.Now.Ticks + ".jpg";
                    var image = System.Drawing.Image.FromStream(new MemoryStream(img));

                    // Create directory if it doesn't exist
                    var futsalLogoPath = PathConstant.file_loc(request.ComID) + "photo\\user\\";
                    if (!Directory.Exists(futsalLogoPath))
                    {
                        Directory.CreateDirectory(futsalLogoPath);
                    }

                    image.Save(futsalLogoPath + imagename, ImageFormat.Jpeg);
                    parameters.Add("@user_image", imagename);
                }
                else
                {
                    parameters.Add("@user_image", null);
                }

                // Call the stored procedure
                var data = await DBHelper.RunProc<dynamic>(sql, parameters);


                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.RegisterList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    var firstRecord = data.First();
                    res.StatusCode = firstRecord.StatusCode;
                    res.Message = firstRecord.Message;
                    res.RegisterList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.RegisterList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }
            return res;
        }

        public async Task<LoginResponse> UserLogin(UserLoginModel request)
        {
            var res = new LoginResponse();
            try
            {
                var sql = "sp_user_login";
                var parameters = new DynamicParameters();

                parameters.Add("@email", request.Email);
                parameters.Add("@devicename", request.DeviceName);
                parameters.Add("@password", request.Password);
                parameters.Add("@notification_token", request.NotificationToken);
                parameters.Add("@login_source", request.LoginSource);
                parameters.Add("@source", request.Source);
                parameters.Add("@device_id", request.DeviceID);
                parameters.Add("@comid", request.ComID);
                parameters.Add("@imgurl", PathConstant.file_url(request.ComID));

                var data = await DBHelper.RunProc<dynamic>(sql, parameters);


                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.LoginList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    res.StatusCode = data.First().StatusCode;
                    res.Message = data.First().Message;
                    res.LoginList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.LoginList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }
            return res;
        }

        public async Task<LogoutResponse> UserLogout(UserLogoutModel request)
        {
            var res = new LogoutResponse();
            try
            {
                var sql = "sp_user_logout";
                var parameters = new DynamicParameters();

                parameters.Add("@user_id", request.UserID);
                parameters.Add("@auth_code", request.AuthCode);
                parameters.Add("@com_id", request.ComID);

                var data = await DBHelper.RunProc<dynamic>(sql, parameters);


                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.LogoutList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    res.StatusCode = data.First().StatusCode;
                    res.Message = data.First().Message;
                    res.LogoutList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.LogoutList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }
            return res;
        }

        public async Task<ProfileUpdateResponse> UserProfileUpdate(UserProfileUpdateModel request)
        {
            var res = new ProfileUpdateResponse();
            try
            {
                var sql = "sp_user_profile_update";
                var parameters = new DynamicParameters();

                parameters.Add("@comid", request.ComID);
                parameters.Add("@userid", request.UserID);
                parameters.Add("@flag", request.Flag);
                parameters.Add("@auth_code", request.AuthCode);
                parameters.Add("@full_name", request.FullName);
                parameters.Add("@address", request.Address);
                parameters.Add("@contact", request.Contact);
                parameters.Add("@email", request.Email);

                if (!string.IsNullOrEmpty(request.UserImage))
                {
                    var img = Convert.FromBase64String(request.UserImage);
                    var imagename = DateTime.Now.Ticks + ".jpg";
                    var image = System.Drawing.Image.FromStream(new MemoryStream(img));

                    // Create directory if it doesn't exist
                    var futsalLogoPath = PathConstant.file_loc(request.ComID) + "photo\\user\\";
                    if (!Directory.Exists(futsalLogoPath))
                    {
                        Directory.CreateDirectory(futsalLogoPath);
                    }

                    image.Save(futsalLogoPath + imagename, ImageFormat.Jpeg);
                    parameters.Add("@user_image", imagename);
                }
                else
                {
                    parameters.Add("@user_image", null);
                }

                var data = await DBHelper.RunProc<dynamic>(sql, parameters);

                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.ProfileUpdateList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    res.StatusCode = data.First().StatusCode;
                    res.Message = data.First().Message;
                    res.ProfileUpdateList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.ProfileUpdateList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }
            return res;
        }

        public async Task<PasswordUpdateResponse> UserPasswordUpdate(UserPasswordUpdateModel request)
        {
            var res = new PasswordUpdateResponse();
            try
            {
                var sql = "sp_user_password_update";
                var parameters = new DynamicParameters();

                parameters.Add("@userid", request.UserID);
                parameters.Add("@flag", request.Flag);
                parameters.Add("@auth_code", request.AuthCode);
                parameters.Add("@old_password", request.OldPassword);
                parameters.Add("@new_password", request.NewPassword);

                var data = await DBHelper.RunProc<dynamic>(sql, parameters);

                if (data.Any() && data.First().Message == null)
                {
                    res.StatusCode = 200;
                    res.Message = "Success";
                    res.PasswordUpdateList = data.ToList();
                }
                else if (data.Any() && data.First().Message != null)
                {
                    res.StatusCode = data.First().StatusCode;
                    res.Message = data.First().Message;
                    res.PasswordUpdateList = null;
                }
                else
                {
                    res.StatusCode = 400;
                    res.Message = "No Data";
                    res.PasswordUpdateList = null;
                }
            }
            catch (Exception ex)
            {
                res.StatusCode = 500;
                res.Message = $"Internal server error: {ex.Message}";
            }
            return res;
        }
    }
}
