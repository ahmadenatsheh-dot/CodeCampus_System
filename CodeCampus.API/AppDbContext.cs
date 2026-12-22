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

        public DbSet<ExamEvent> ExamEvents => Set<ExamEvent>();
        public DbSet<AccountAction> AccountActions => Set<AccountAction>();
        public DbSet<Assignment> Assignments => Set<Assignment>();
        public DbSet<HomeworkSubmission> HomeworkSubmissions => Set<HomeworkSubmission>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AccountAction>().HasIndex(a=>new {a.UserId,a.Id});
            modelBuilder.Entity<ExamEvent>().HasIndex(a=>new {a.AttemptId,a.EventKey}).IsUnique();
            modelBuilder.Entity<ExamEvent>().HasIndex(a=>new {a.AttemptId,a.Id});
            modelBuilder.Entity<User>().Property(u=>u.FullName).HasColumnType("longtext");
            modelBuilder.Entity<User>().HasIndex(u=>new {u.FullName,u.Id}).HasPrefixLength(100,0);
            modelBuilder.Entity<User>().HasIndex(u=>new {u.Role,u.FullName,u.Id}).HasPrefixLength(0,100,0);
            modelBuilder.Entity<User>().HasIndex(u=>new {u.Suspended,u.SuspendedUntil});
            modelBuilder.Entity<ExamAttempt>().HasIndex(a=>new {a.ExamId,a.IsSubmitted,a.StudentId});
            modelBuilder.Entity<ExamAttempt>().HasIndex(a=>new {a.IsSubmitted,a.ExpiresAt});
            modelBuilder.Entity<HomeworkSubmission>().HasIndex(x => new { x.AssignmentId, x.StudentId }).IsUnique();
            modelBuilder.Entity<Assignment>().HasIndex(a => new { a.Status, a.PublishAt });
            modelBuilder.Entity<Assignment>().Property(a => a.Status).HasDefaultValue(CodeCampus.API.Enums.ExamStatus.Published);
            modelBuilder.Entity<Assignment>().HasOne(x => x.Section).WithMany().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<HomeworkSubmission>().HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Course>().HasOne(c => c.Owner).WithMany().HasForeignKey(c => c.InstructorId).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<Course>().HasMany(c => c.TeachingTeam).WithMany().UsingEntity("CourseStaff");
            modelBuilder.Entity<Course>().HasIndex(c => new { c.InstructorId, c.CourseCode }).IsUnique();

            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<User>().Property(u => u.TokenVersion).HasDefaultValue(1).IsConcurrencyToken();

            modelBuilder.Entity<Instructor>().HasIndex(i => i.EmployeeNumber).IsUnique();
            modelBuilder.Entity<User>().Property(u => u.PasswordResetCodeHash).IsConcurrencyToken();
            modelBuilder.Entity<User>().Property(u => u.TwoFactorCodeHash).IsConcurrencyToken();
            modelBuilder.Entity<User>().Property(u => u.PasswordResetFailedAttempts).IsConcurrencyToken();
            modelBuilder.Entity<Student>().HasIndex(s => s.StudentNumber).IsUnique();

            modelBuilder.Entity<Section>().HasIndex(s => s.JoinCode).IsUnique();
            modelBuilder.Entity<Section>()
                .HasIndex(s => new { s.CourseId, s.SemesterId, s.SectionNumber })
                .IsUnique();

            modelBuilder.Entity<Enrollment>()
                .HasIndex(e => new { e.StudentId, e.SectionId })
                .IsUnique();

            modelBuilder.Entity<Exam>().HasIndex(e => new { e.Status, e.PublishAt });
            modelBuilder.Entity<Exam>().Property(e => e.Status).IsConcurrencyToken();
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
                .WithMany()
                .HasForeignKey(s => s.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        public DbSet<Exam> Exams { get; set; } = null!;
        public DbSet<Student> Students { get; set; } = null!;
        public DbSet<ExamAttempt> ExamAttempts { get; set; } = null!;
        public DbSet<Question> Questions { get; set; } = null!;
        public DbSet<StudentAnswer> StudentAnswers { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Admin> Admins { get; set; } = null!;
        public DbSet<Section> Sections { get; set; } = null!;
        public DbSet<Course> Courses { get; set; } = null!;
        public DbSet<Enrollment> Enrollments { get; set; } = null!;
        public DbSet<True_FalseQuestion> True_FalseQuestions { get; set; } = null!;
        public DbSet<MultipleChoiceQuestion> MultipleChoiceQuestions { get; set; } = null!;
        public DbSet<CodingQuestion> CodingQuestions { get; set; } = null!;
        public DbSet<Semester> Semesters { get; set; } = null!;
        public DbSet<Instructor> Instructors { get; set; } = null!;
    }
}