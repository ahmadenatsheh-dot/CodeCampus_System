﻿﻿﻿﻿﻿﻿using System.Data;
using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class EnrollmentService : IEnrollmentService
    {
        private readonly AppDbContext db;

        public EnrollmentService(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<DisplayEnrollmentDto> CreateEnrollmentAsync(CreateEnrollmentDto createEnrollmentDto, int actorUserId, bool isAdmin)
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            bool studentExists = await db.Students.AnyAsync(s => s.Id == createEnrollmentDto.StudentId && s.IsActive && s.IsEmailConfirmed);
            if (!studentExists)
                throw new KeyNotFoundException($"Student with ID '{createEnrollmentDto.StudentId}' was not found.");

            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == createEnrollmentDto.SectionId);
            if (section == null)
                throw new KeyNotFoundException($"Section with ID '{createEnrollmentDto.SectionId}' was not found.");

            if (!isAdmin && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only enroll students in your own sections.");

            if (!section.IsActive || !await db.Semesters.AnyAsync(s => s.Id == section.SemesterId && s.IsActive))
                throw new InvalidOperationException("The section is not available for enrollment because its semester is inactive.");

            bool alreadyEnrolled = await db.Enrollments.AnyAsync(e =>
                e.StudentId == createEnrollmentDto.StudentId &&
                e.SectionId == createEnrollmentDto.SectionId);

            if (alreadyEnrolled)
                throw new InvalidOperationException("The student is already enrolled in this section.");

            if (section.MaxCapacity.HasValue)
            {
                int currentCount = await db.Enrollments.CountAsync(e => e.SectionId == section.Id && e.IsActive);
                if (currentCount >= section.MaxCapacity.Value)
                    throw new InvalidOperationException("The section has reached its maximum capacity.");
            }

            var enrollment = new Enrollment(createEnrollmentDto.StudentId, createEnrollmentDto.SectionId);
            db.Enrollments.Add(enrollment);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var savedEnrollment = await db.Enrollments.AsNoTracking()
                .Include(e => e.Student)
                .FirstAsync(e => e.Id == enrollment.Id);
            return MapToDisplayDto(savedEnrollment);
        }

        public async Task<IReadOnlyList<DisplayEnrollmentDto>> AddStudentsByEmailAsync(
            AddStudentsByEmailDto dto, int actorUserId, bool isAdmin)
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var section = await db.Sections.FirstOrDefaultAsync(s => s.Id == dto.SectionId);
            if (section == null)
                throw new KeyNotFoundException("Section was not found.");

            if (!isAdmin && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only add students to your own sections.");

            if (!section.IsActive || !await db.Semesters.AnyAsync(s => s.Id == section.SemesterId && s.IsActive))
                throw new InvalidOperationException("The section is not available for enrollment because its semester is inactive.");

            var emails = dto.Emails
                .Where(email => !string.IsNullOrWhiteSpace(email))
                .Select(email => email.Trim().ToLowerInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (emails.Count == 0 || emails.Any(email =>
                !System.Net.Mail.MailAddress.TryCreate(email, out _) || !email.Contains('.')))
                throw new ArgumentException("Provide one or more valid student email addresses.");

            var students = await db.Students
                .Where(s => emails.Contains(s.Email) && s.IsActive && s.IsEmailConfirmed)
                .ToListAsync();

            var foundEmails = students.Select(s => s.Email).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missingEmails = emails.Where(email => !foundEmails.Contains(email)).ToList();
            if (missingEmails.Count > 0)
                throw new KeyNotFoundException(
                    "No registered student account was found for: " + string.Join(", ", missingEmails));

            var studentIds = students.Select(s => s.Id).ToList();
            var existingIds = await db.Enrollments
                .Where(e => e.SectionId == section.Id && studentIds.Contains(e.StudentId))
                .Select(e => e.StudentId)
                .ToListAsync();

            if (existingIds.Count > 0)
                throw new InvalidOperationException("One or more students are already enrolled in this section.");

            if (section.MaxCapacity.HasValue)
            {
                int currentCount = await db.Enrollments.CountAsync(e => e.SectionId == section.Id && e.IsActive);
                if (currentCount + students.Count > section.MaxCapacity.Value)
                    throw new InvalidOperationException("The section does not have enough remaining capacity.");
            }

            var enrollments = students
                .Select(student => new Enrollment(student.Id, section.Id))
                .ToList();

            db.Enrollments.AddRange(enrollments);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var savedEnrollments = await db.Enrollments.AsNoTracking()
                .Include(e => e.Student)
                .Where(e => enrollments.Select(x => x.Id).Contains(e.Id))
                .ToListAsync();
            return savedEnrollments.Select(MapToDisplayDto).ToList();
        }

        public async Task<bool> DeleteEnrollmentAsync(int enrollmentId, int actorUserId, bool isAdmin)
        {
            var enrollment = await db.Enrollments
                .Include(e => e.Section)
                .Include(e => e.Student)
                .FirstOrDefaultAsync(e => e.Id == enrollmentId);

            if (enrollment == null)
                return false;

            if (!isAdmin && enrollment.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only remove students from your own sections.");

            db.Enrollments.Remove(enrollment);
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<DisplayEnrollmentDto> EnrollByJoinCodeAsync(int studentId, EnrollByJoinCodeDto enrollDto)
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            bool studentExists = await db.Students.AnyAsync(s => s.Id == studentId);
            if (!studentExists)
                throw new KeyNotFoundException("Student account was not found.");

            string normalizedCode = enrollDto.JoinCode.Trim().ToUpperInvariant();
            var section = await db.Sections.FirstOrDefaultAsync(s => s.JoinCode == normalizedCode);
            if (section == null)
                throw new KeyNotFoundException($"Section with join code '{normalizedCode}' was not found.");

            if (!section.IsActive || !await db.Semesters.AnyAsync(s => s.Id == section.SemesterId && s.IsActive))
                throw new InvalidOperationException("The section is not available for enrollment because its semester is inactive.");

            bool alreadyEnrolled = await db.Enrollments.AnyAsync(e =>
                e.StudentId == studentId &&
                e.SectionId == section.Id);

            if (alreadyEnrolled)
                throw new InvalidOperationException("You are already enrolled in this section.");

            if (section.MaxCapacity.HasValue)
            {
                int currentCount = await db.Enrollments.CountAsync(e => e.SectionId == section.Id && e.IsActive);
                if (currentCount >= section.MaxCapacity.Value)
                    throw new InvalidOperationException("The section has reached its maximum capacity.");
            }

            var enrollment = new Enrollment(studentId, section.Id);
            db.Enrollments.Add(enrollment);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            var savedEnrollment = await db.Enrollments.AsNoTracking()
                .Include(e => e.Student)
                .FirstAsync(e => e.Id == enrollment.Id);
            return MapToDisplayDto(savedEnrollment);
        }

        public async Task<DisplayEnrollmentDto?> GetEnrollmentByIdAsync(int enrollmentId, int actorUserId, string actorRole)
        {
            var enrollment = await db.Enrollments
                .AsNoTracking()
                .Include(e => e.Section)
                .FirstOrDefaultAsync(e => e.Id == enrollmentId);

            if (enrollment == null)
                return null;

            if (actorRole == "Student" && enrollment.StudentId != actorUserId)
                throw new UnauthorizedAccessException("You are not authorized to view this enrollment.");

            if (actorRole == "Instructor" && enrollment.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You are not authorized to view enrollments for this section.");

            return MapToDisplayDto(enrollment);
        }

        public async Task<IEnumerable<DisplayEnrollmentDto>> GetEnrollmentsBySectionIdAsync(int sectionId, int actorUserId, bool isAdmin)
        {
            var section = await db.Sections
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == sectionId);

            if (section == null)
                throw new KeyNotFoundException($"Section with ID '{sectionId}' was not found.");

            if (!isAdmin && section.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You are not authorized to view enrollments for this section.");

            var enrollments = await db.Enrollments
                .AsNoTracking()
                .Include(e => e.Student)
                .Where(e => e.SectionId == sectionId)
                .ToListAsync();

            return enrollments.Select(MapToDisplayDto);
        }

        public async Task<IEnumerable<DisplayEnrollmentDto>> GetEnrollmentsByStudentIdAsync(int studentId)
        {
            var enrollments = await db.Enrollments
                .AsNoTracking()
                .Include(e => e.Student)
                .Where(e => e.StudentId == studentId)
                .ToListAsync();

            return enrollments.Select(MapToDisplayDto);
        }

        public async Task<DisplayEnrollmentDto?> UpdateEnrollmentAsync(int enrollmentId, UpdateEnrollmentDto updateEnrollmentDto, int actorUserId, bool isAdmin)
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var enrollment = await db.Enrollments
                .Include(e => e.Section)
                .Include(e => e.Student)
                .FirstOrDefaultAsync(e => e.Id == enrollmentId);

            if (enrollment == null)
                return null;

            if (!isAdmin && enrollment.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only transfer students from your own sections.");

            var targetSection = await db.Sections.FirstOrDefaultAsync(s => s.Id == updateEnrollmentDto.SectionId);
            if (targetSection == null)
                throw new KeyNotFoundException($"Section with ID '{updateEnrollmentDto.SectionId}' was not found.");

            if (!isAdmin && targetSection.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only transfer students to your own sections.");

            if (!targetSection.IsActive ||
                !await db.Semesters.AnyAsync(s => s.Id == targetSection.SemesterId && s.IsActive))
                throw new InvalidOperationException("Cannot transfer to a section in an inactive semester.");

            bool duplicateExists = await db.Enrollments.AnyAsync(e =>
                e.Id != enrollmentId &&
                e.StudentId == enrollment.StudentId &&
                e.SectionId == updateEnrollmentDto.SectionId);

            if (duplicateExists)
                throw new InvalidOperationException("Student is already enrolled in this section.");

            if (targetSection.MaxCapacity.HasValue && enrollment.SectionId != targetSection.Id)
            {
                int currentCount = await db.Enrollments.CountAsync(e => e.SectionId == targetSection.Id && e.IsActive);
                if (currentCount >= targetSection.MaxCapacity.Value)
                    throw new InvalidOperationException("Target section has reached its maximum capacity.");
            }

            enrollment.TransferToSection(updateEnrollmentDto.SectionId);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return MapToDisplayDto(enrollment);
        }

        public static DisplayEnrollmentDto MapToDisplayDto(Enrollment enrollment)
        {
            return new DisplayEnrollmentDto
            {
                Id = enrollment.Id,
                SectionId = enrollment.SectionId,
                StudentFullName = enrollment.Student?.FullName ?? string.Empty,
                StudentEmail = enrollment.Student?.Email ?? string.Empty,
                EnrolledAt = enrollment.EnrolledAt
            };
        }
    }
}