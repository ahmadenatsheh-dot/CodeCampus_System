﻿using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface IEnrollmentService
    {
        Task<DisplayEnrollmentDto> CreateEnrollmentAsync(CreateEnrollmentDto createEnrollmentDto, int actorUserId, bool isAdmin);
        Task<IReadOnlyList<DisplayEnrollmentDto>> AddStudentsByEmailAsync(AddStudentsByEmailDto dto, int actorUserId, bool isAdmin);
        Task<DisplayEnrollmentDto?> UpdateEnrollmentAsync(int enrollmentId, UpdateEnrollmentDto updateEnrollmentDto, int actorUserId, bool isAdmin);
        Task<bool> DeleteEnrollmentAsync(int enrollmentId, int actorUserId, bool isAdmin);
        Task<DisplayEnrollmentDto> EnrollByJoinCodeAsync(int studentId, EnrollByJoinCodeDto enrollDto);
        Task<DisplayEnrollmentDto?> GetEnrollmentByIdAsync(int enrollmentId, int actorUserId, string actorRole);
        Task<IEnumerable<DisplayEnrollmentDto>> GetEnrollmentsByStudentIdAsync(int studentId);
        Task<IEnumerable<DisplayEnrollmentDto>> GetEnrollmentsBySectionIdAsync(int sectionId, int actorUserId, bool isAdmin);
    }
}