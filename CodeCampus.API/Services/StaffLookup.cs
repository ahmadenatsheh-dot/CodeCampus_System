using CodeCampus.API.Models_Users;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services;

internal static class StaffLookup
{
    internal static async Task<Instructor> Resolve(AppDbContext db, string key)
    {
        var value = key.Trim();
        var byEmail = value.Contains('@');
        return await db.Instructors.SingleOrDefaultAsync(i => i.IsActive && i.IsEmailConfirmed &&
            (byEmail ? i.Email == value : i.EmployeeNumber == value))
            ?? throw new ArgumentException("Instructor not found.");
    }
}
