﻿using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IAuthService
    {
        Task<AuthMessageResponseDto> ApplyInstructorAsync(RegisterInstructorDto dto);
        Task<string> VerifyRecoveryAsync(RecoveryCodeDto dto, int? userId);
        Task RequestChangeAsync(int userId);
        Task SetEmployeeAsync(int userId, EmployeeNumberDto dto);
        Task LinkAcademicAsync(int userId, LinkAcademicDto dto);
        Task<AuthMessageResponseDto> RegisterAdminAsync(RegisterAdminDto dto);
        Task<AuthMessageResponseDto> RegisterInstructorAsync(RegisterInstructorDto dto);
        Task<AuthMessageResponseDto> RegisterStudentAsync(RegisterStudentDto dto);
        Task<AuthMessageResponseDto> CreateStudentByAdminAsync(RegisterStudentDto dto);
        Task<AuthMessageResponseDto> CreateInstructorByAdminAsync(RegisterInstructorDto dto);
        Task<AuthMessageResponseDto> SetStudentNumberAsync(int userId, SetStudentNumberDto dto);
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