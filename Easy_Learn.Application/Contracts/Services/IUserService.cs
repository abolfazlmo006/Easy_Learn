global using Easy_Learn.Application.Common;
global using Easy_Learn.Application.DTOs.UserDto;

namespace Easy_Learn.Application.Contracts.Services
{
    public interface IUserService
    {
        Task<Response> Register(RegisterDto dto);
        Task<LoginResponse> Login(LoginDto dto);
        Task<Response> ConfirmEmail(string userName ,string token );
        Task<Response> ForgotPassword(string Email);
        Task<Response> ResetPassword(ResetPasswordDto dto);
        Task<Response> ChangePassword(ChangePasswordDto dto , string userName);
        Task<ProfileUserDto> GetProfile(string userName);
    }
}
