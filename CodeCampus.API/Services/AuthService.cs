using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext db;
        private readonly IConfiguration config;

        public AuthService(AppDbContext db, IConfiguration config)
        {
            this.db = db;
            this.config = config;
        }

        public async Task<AuthResponseDto> RegisterStudentAsync(RegisterStudentDto dto)
        {
            bool emailExists = await db.Users.AnyAsync(u => u.Email == dto.Email.Trim().ToLower());
            if (emailExists)
                throw new InvalidOperationException("Email is already registered.");

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);

            var student = new Student(
                dto.FullName.Trim(),
                dto.Email.Trim().ToLower(),
                passwordHash,
                dto.StudentNumber.Trim()
            );

            db.Students.Add(student);
            await db.SaveChangesAsync();

            return GenerateAuthResponse(student, "Student");
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == dto.Email.Trim().ToLower());
            if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                throw new UnauthorizedAccessException("Invalid email or password.");

            string role = user.GetType().Name; // Student, Instructor, Admin
            return GenerateAuthResponse(user, role);
        }

        private AuthResponseDto GenerateAuthResponse(User user, string role)
        {
            var jwtKey = config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key is not configured.");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, role)
            };

            var token = new JwtSecurityToken(
                issuer: config["Jwt:Issuer"],
                audience: config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(6),
                signingCredentials: creds
            );

            return new AuthResponseDto
            {
                Token = new JwtSecurityTokenHandler().WriteToken(token),
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = role
            };
        }
    }
}