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

        // Called automatically at application startup and periodically by the hosted service.
        // Old semesters are archived by setting IsActive=false; records are never deleted.
        public async Task<DisplaySemesterDto> SynchronizeCurrentSemesterAsync()
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var current = Semester.CreateCurrent();
            var semester = await db.Semesters.FirstOrDefaultAsync(s =>
                s.Type == current.Type && s.StartDate == current.StartDate);

            if (semester == null)
            {
                semester = current;
                db.Semesters.Add(semester);
            }

            var activeSemesters = await db.Semesters
                .Where(s => s.IsActive && s.Id != semester.Id)
                .ToListAsync();

            foreach (var oldSemester in activeSemesters)
                oldSemester.Deactivate();

            if (!semester.IsActive)
                semester.Activate();

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return MapToDisplayDto(semester);
        }

        public async Task<DisplaySemesterDto?> GetSemesterByIdAsync(int semesterId)
        {
            var semester = await db.Semesters.AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == semesterId);
            return semester == null ? null : MapToDisplayDto(semester);
        }

        public async Task<DisplaySemesterDto?> GetActiveSemesterAsync()
        {
            var semester = await db.Semesters.AsNoTracking()
                .FirstOrDefaultAsync(s => s.IsActive);
            return semester == null ? null : MapToDisplayDto(semester);
        }

        public async Task<IEnumerable<DisplaySemesterDto>> GetAllSemestersAsync(bool onlyActive = false)
        {
            var query = db.Semesters.AsNoTracking();
            if (onlyActive)
                query = query.Where(s => s.IsActive);

            var semesters = await query.OrderByDescending(s => s.StartDate).ToListAsync();
            return semesters.Select(MapToDisplayDto);
        }

        private static DisplaySemesterDto MapToDisplayDto(Semester semester) => new()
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
