using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterStudentAsync(RegisterStudentDto dto);
        Task<AuthResponseDto> LoginAsync(LoginDto dto);
    }
}