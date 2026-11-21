using Microsoft.EntityFrameworkCore;
//using webapi_new.Models;
namespace webapi_new
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }


    }
}