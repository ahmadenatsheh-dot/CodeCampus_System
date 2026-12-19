using CodeCampus.API.Models;
using CodeCampus.API.Models_Users;
using CodeCampus.API.QuestionModels;
using Microsoft.EntityFrameworkCore;

namespace webapi_new
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Course>().HasIndex(c => c.CourseCode).IsUnique();

            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<User>().Property(u => u.TokenVersion).HasDefaultValue(1);

            modelBuilder.Entity<Student>().HasIndex(s => s.StudentNumber).IsUnique();

            modelBuilder.Entity<Section>().HasIndex(s => s.JoinCode).IsUnique();
            modelBuilder.Entity<Section>()
                .HasIndex(s => new { s.CourseId, s.SemesterId, s.SectionNumber })
                .IsUnique();

            modelBuilder.Entity<Enrollment>()
                .HasIndex(e => new { e.StudentId, e.SectionId })
                .IsUnique();

            modelBuilder.Entity<Exam>().Property(e => e.Title).HasMaxLength(150);
            modelBuilder.Entity<Exam>()
                .HasIndex(e => new { e.SectionId, e.Title })
                .IsUnique();

            modelBuilder.Entity<ExamAttempt>()
                .HasIndex(a => new { a.ExamId, a.StudentId, a.AttemptNumber })
                .IsUnique();
            modelBuilder.Entity<ExamAttempt>().Property(a => a.ScreenshotViolations).HasDefaultValue(0);
            modelBuilder.Entity<ExamAttempt>().Property(a => a.CopyPasteViolations).HasDefaultValue(0);
            modelBuilder.Entity<ExamAttempt>().Property(a => a.TabExitViolations).HasDefaultValue(0);

            modelBuilder.Entity<StudentAnswer>()
                .HasIndex(sa => new { sa.ExamAttemptId, sa.QuestionId })
                .IsUnique();

            modelBuilder.Entity<ExamAttempt>()
                .HasOne(e => e.Exam)
                .WithMany(e => e.Attempts)
                .HasForeignKey(e => e.ExamId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Question>()
                .HasOne(q => q.Exam)
                .WithMany(e => e.Questions)
                .HasForeignKey(q => q.ExamId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StudentAnswer>()
                .HasOne(ea => ea.ExamAttempt)
                .WithMany(sa => sa.StudentAnswers)
                .HasForeignKey(sa => sa.ExamAttemptId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StudentAnswer>()
                .HasOne(sa => sa.Question)
                .WithMany(q => q.StudentAnswers)
                .HasForeignKey(sa => sa.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExamAttempt>()
                .HasOne(ea => ea.Student)
                .WithMany(s => s.ExamAttempts)
                .HasForeignKey(ea => ea.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.Section)
                .WithMany(s => s.Enrollments)
                .HasForeignKey(e => e.SectionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Section>()
                .HasOne(s => s.Course)
                .WithMany(c => c.Sections)
                .HasForeignKey(s => s.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.Student)
                .WithMany(s => s.Enrollments)
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Exam>()
                .HasOne(e => e.Section)
                .WithMany(s => s.Exams)
                .HasForeignKey(e => e.SectionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Section>()
                .HasOne(s => s.Semester)
                .WithMany(s => s.Sections)
                .HasForeignKey(s => s.SemesterId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Section>()
                .HasOne(s => s.Instructor)
                .WithMany(i => i.Sections)
                .HasForeignKey(s => s.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        public DbSet<Exam> Exams { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<ExamAttempt> ExamAttempts { get; set; }
        public DbSet<Question> Questions { get; set; }
        public DbSet<StudentAnswer> StudentAnswers { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<Section> Sections { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<True_FalseQuestion> True_FalseQuestions { get; set; }
        public DbSet<MultipleChoiceQuestion> MultipleChoiceQuestions { get; set; }
        public DbSet<CodingQuestion> CodingQuestions { get; set; }
        public DbSet<Semester> Semesters { get; set; }
        public DbSet<Instructor> Instructors { get; set; }
    }
}