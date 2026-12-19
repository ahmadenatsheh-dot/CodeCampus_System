using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IAuthService
    {
        Task<AuthMessageResponseDto> SetupFirstAdminAsync(SetupFirstAdminDto dto);
        Task<AuthMessageResponseDto> RegisterAdminAsync(RegisterAdminDto dto);
        Task<AuthMessageResponseDto> RegisterInstructorAsync(RegisterInstructorDto dto);
        Task<AuthMessageResponseDto> RegisterStudentAsync(RegisterStudentDto dto);
        Task<AuthMessageResponseDto> ConfirmEmailAsync(ConfirmEmailDto dto);
        Task<AuthMessageResponseDto> ResendVerificationCodeAsync(ResendVerificationDto dto);
        Task<AuthMessageResponseDto> LoginAsync(LoginDto dto);
        Task<AuthResponseDto> VerifyTwoFactorAsync(VerifyTwoFactorDto dto);
        Task<AuthMessageResponseDto> ForgotPasswordAsync(ForgotPasswordDto dto);
        Task<AuthMessageResponseDto> ResetPasswordAsync(ResetPasswordDto dto);
        Task<AuthMessageResponseDto> ChangePasswordAsync(int userId, ChangePasswordDto dto);
        Task<CurrentUserDto> GetCurrentUserAsync(int userId);
    }
}