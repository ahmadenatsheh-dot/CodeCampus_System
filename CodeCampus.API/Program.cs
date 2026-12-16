
using Microsoft.EntityFrameworkCore;
using CodeCampus.API.Services;
namespace webapi_new
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers();

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // Database Connection
            builder.Services.AddDbContext<AppDbContext>(options => options
                .UseMySql(
                    builder.Configuration.GetConnectionString("Connection"),
                    new MySqlServerVersion(new Version(8, 2, 12))
                ));
            builder.Services.AddScoped<ICourseService, CourseService>();
            builder.Services.AddScoped<ISemesterService, SemesterService>();
            builder.Services.AddScoped<IExamService, ExamService>();
            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
