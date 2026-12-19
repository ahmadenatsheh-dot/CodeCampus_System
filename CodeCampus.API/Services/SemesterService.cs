using System.Data;
using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class SemesterService : ISemesterService
    {
        private readonly AppDbContext db;

        public SemesterService(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<DisplaySemesterDto> CreateCurrentSemesterAsync()
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var newSemester = Semester.CreateCurrent();

            bool alreadyExists = await db.Semesters.AnyAsync(s =>
                s.Type == newSemester.Type &&
                s.StartDate.Year == newSemester.StartDate.Year);

            if (alreadyExists)
                throw new InvalidOperationException($"Semester '{newSemester.DisplayName}' already exists.");

            // تعطيل أي فصل فعّال سابق قبل تفعيل الفصل الجديد
            var activeSemesters = await db.Semesters.Where(s => s.IsActive).ToListAsync();
            foreach (var sem in activeSemesters)
            {
                sem.Deactivate();
            }

            db.Semesters.Add(newSemester);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return MapToDisplayDto(newSemester);
        }

        public async Task<DisplaySemesterDto?> GetSemesterByIdAsync(int semesterId)
        {
            var semester = await db.Semesters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == semesterId);

            return semester == null ? null : MapToDisplayDto(semester);
        }

        public async Task<DisplaySemesterDto?> GetActiveSemesterAsync()
        {
            var semester = await db.Semesters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.IsActive);

            return semester == null ? null : MapToDisplayDto(semester);
        }

        public async Task<IEnumerable<DisplaySemesterDto>> GetAllSemestersAsync(bool onlyActive = false)
        {
            var query = db.Semesters.AsNoTracking();

            if (onlyActive)
                query = query.Where(s => s.IsActive);

            var semesters = await query
                .OrderByDescending(s => s.StartDate)
                .ToListAsync();

            return semesters.Select(MapToDisplayDto);
        }

        public async Task<bool> ActivateSemesterAsync(int semesterId)
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var semester = await db.Semesters.FirstOrDefaultAsync(s => s.Id == semesterId);
            if (semester == null)
                return false;

            // تعطيل باقي الفصول لضمان وجود فصل واحد فعّال فقط
            var otherActive = await db.Semesters
                .Where(s => s.IsActive && s.Id != semesterId)
                .ToListAsync();

            foreach (var other in otherActive)
            {
                other.Deactivate();
            }

            semester.Activate();
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }

        public async Task<bool> DeactivateSemesterAsync(int semesterId)
        {
            var semester = await db.Semesters.FirstOrDefaultAsync(s => s.Id == semesterId);
            if (semester == null)
                return false;

            semester.Deactivate();
            await db.SaveChangesAsync();
            return true;
        }

        private static DisplaySemesterDto MapToDisplayDto(Semester semester)
        {
            return new DisplaySemesterDto
            {
                Id = semester.Id,
                Type = semester.Type,
                DisplayName = semester.DisplayName,
                StartDate = semester.StartDate,
                EndDate = semester.EndDate,
                IsActive = semester.IsActive,
                IsCurrentlyOpen = semester.IsCurrentlyOpen
            };
        }
    }
}