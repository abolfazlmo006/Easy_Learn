namespace Easy_Learn.Application.Contracts.Services
{
    public interface IUserService
    {
        Task<Response> Register(RegisterDto dto, CancellationToken cancellationToken = default);
        Task<LoginResponse> Login(LoginDto dto, CancellationToken cancellationToken = default);
        Task<LoginResponse> Refresh(string refreshToken, CancellationToken cancellationToken = default);
        Task<Response> Revoke(string refreshToken, CancellationToken cancellationToken = default);
        Task<Response> ConfirmEmail(string userName, string token, CancellationToken cancellationToken = default);
        Task<Response> ForgotPassword(string Email, CancellationToken cancellationToken = default);
        Task<Response> ResetPassword(ResetPasswordDto dto, CancellationToken cancellationToken = default);
        Task<Response> ChangePassword(ChangePasswordDto dto, string userName, CancellationToken cancellationToken = default);
        Task<ProfileUserDto> GetProfile(string userName, CancellationToken cancellationToken = default);
        Task<Response> UpdateProfile(UpdateProfileDto dto, string userName, CancellationToken cancellationToken = default);
    }
}
