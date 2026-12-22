using CodeCampus.API.DTOs;
using CodeCampus.API.Enums;
using CodeCampus.API.Models;
using CodeCampus.API.QuestionModels;
using CodeCampus.API.Roles;
using Microsoft.EntityFrameworkCore;
using webapi_new;

namespace CodeCampus.API.Services
{
    public class QuestionService : IQuestionService
    {
        private readonly AppDbContext db;

        private readonly ClusterBridge? cluster;
        public QuestionService(AppDbContext db,ClusterBridge? cluster=null)
        {
            this.db = db;this.cluster=cluster;
        }

        public async Task<DisplayQuestionDto> CreateQuestionAsync(CreateQuestionDto dto, int actorUserId, bool isAdmin)
        {
            var batch = await CreateBatchAsync([dto], actorUserId, isAdmin);
            return batch[0];
        }

        public async Task<List<DisplayQuestionDto>> CreateBatchAsync(List<CreateQuestionDto> items, int actorUserId, bool isAdmin)
        {
            if (items.Count==0 || items.Any(x=>x.ExamId!=items[0].ExamId)) throw new ArgumentException("Select one exam.");
            var id=items[0].ExamId;
            await using var tx=await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Exams WHERE Id={id} FOR UPDATE");
            var exam=await db.Exams.Include(e=>e.Section).SingleOrDefaultAsync(e=>e.Id==id)
                ?? throw new KeyNotFoundException("Exam not found.");
            if (!isAdmin && exam.Section!.InstructorId!=actorUserId) throw new UnauthorizedAccessException();
            if(!await db.Semesters.AnyAsync(x=>x.Id==exam.Section!.SemesterId&&x.IsActive))throw new InvalidOperationException("Inactive semester.");
            if (exam.Status!=ExamStatus.Draft) throw new InvalidOperationException("Only drafts can be edited.");
            var questions=items.Select(BuildQuestion).ToList();
            db.Questions.AddRange(questions);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return questions.Select(MapToDisplayDto).ToList();
        }

        private static Question BuildQuestion(CreateQuestionDto dto)
        {
            Question question = dto.QuestionType switch
            {
                QuestionType.MultipleChoice => new MultipleChoiceQuestion(dto.ExamId,dto.QuestionText,dto.Marks,
                    dto.OptionJson ?? throw new ArgumentException("Choices required."), dto.CorrectAnswer ?? throw new ArgumentException("Answer required.")),
                QuestionType.TrueFalse => new True_FalseQuestion(dto.ExamId,dto.QuestionText,dto.Marks,
                    dto.CorrectAnswer ?? throw new ArgumentException("Answer required.")),
                QuestionType.Coding => new CodingQuestion(dto.ExamId,dto.QuestionText,dto.Marks,
                    dto.ProgrammingLanguage ?? throw new ArgumentException("Language required."),
                    string.IsNullOrWhiteSpace(dto.CorrectAnswer)?null:dto.CorrectAnswer.Trim(),dto.StarterCode),
                _ => throw new ArgumentException("Invalid question type.")
            };
            if (dto.QuestionType!=QuestionType.Coding || question.CorrectAnswer!=null)
            {
                question.CorrectAnswer=AnswerKeys.Validate(question,question.CorrectAnswer);
                question.ExactCodeMatch=dto.QuestionType==QuestionType.Coding;
            }
            return question;
        }

        public async Task<IEnumerable<DisplayQuestionDto>> GetQuestionsByExamIdAsync(int examId, int actorUserId, bool isAdmin)
        {
            var exam = await db.Exams
                .AsNoTracking()
                .Include(e => e.Section)
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                throw new KeyNotFoundException($"Exam with ID '{examId}' was not found.");

            if (!isAdmin && exam.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only view questions for exams in your own sections.");

            var questions = await db.Questions
                .AsNoTracking()
                .Where(q => q.ExamId == examId).OrderBy(q=>q.Id)
                .ToListAsync();

            return questions.Select(MapToDisplayDto);
        }

        public async Task<IEnumerable<StudentQuestionDto>> GetStudentQuestionsByExamIdAsync(int examId, int actorUserId, string actorRole)
        {
            var exam = await db.Exams
                .AsNoTracking()
                .Include(e => e.Section)
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                throw new KeyNotFoundException($"Exam with ID '{examId}' was not found.");

            if (actorRole == "Instructor" && exam.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only view questions for exams in your own sections.");

            if (actorRole == "Student")
            {
                var linked=db.Targets(true).Where(x=>x.ActivityId==exam.Id).Select(x=>x.SectionId);
                bool isEnrolled = await db.Enrollments.AnyAsync(e =>
                    e.StudentId == actorUserId &&
                    linked.Contains(e.SectionId) && e.Section!.IsActive &&
                    e.IsActive);

                if (!isEnrolled)
                    throw new UnauthorizedAccessException("You are not actively enrolled in this exam's section.");

                if (exam.Section?.IsActive != true)
                    throw new InvalidOperationException("Exam questions are not currently available.");

                var now = DateTime.UtcNow;
                if (exam.Status != ExamStatus.Published || now < exam.StartTime)
                    throw new InvalidOperationException("Exam questions are not currently available.");

                bool hasActiveAttempt = await db.ExamAttempts.AnyAsync(a =>
                    a.ExamId == examId &&
                    a.StudentId == actorUserId &&
                    !a.IsSubmitted &&
                    a.ExpiresAt > now);

                if (!hasActiveAttempt)
                    throw new InvalidOperationException("You must have an active exam attempt to view the questions.");
                var snapshot=await VersionStore.Read(db,examId,actorUserId,cluster);
                if(snapshot!=null)return snapshot;
            }

            var questions = await db.Questions
                .AsNoTracking()
                .Where(q => q.ExamId == examId).OrderBy(q=>q.Id)
                .ToListAsync();

            return questions.Select(q => new StudentQuestionDto
            {
                Id = q.Id,
                ExamId = q.ExamId,
                QuestionText = q.QuestionText,
                QuestionType = q.QuestionType,
                Marks = q.Marks,
                OptionJson = q.OptionJson,
                ProgrammingLanguage = q is CodingQuestion c ? c.ProgrammingLanguage : null,
                StarterCode = q is CodingQuestion c2 ? c2.StarterCode : null
            });
        }

        public async Task<bool> DeleteQuestionAsync(int questionId, int actorUserId, bool isAdmin)
        {
            await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
            var parent=await db.Questions.Where(q=>q.Id==questionId).Select(q=>q.ExamId).SingleOrDefaultAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT Id FROM Exams WHERE Id={parent} FOR UPDATE");
            var question = await db.Questions
                .Include(q => q.Exam)
                    .ThenInclude(e => e!.Section)
                .FirstOrDefaultAsync(q => q.Id == questionId);

            if (question == null)
                return false;

            if (!isAdmin && question.Exam?.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only delete questions from exams in your own sections.");

            if (question.Exam != null && question.Exam.Status != ExamStatus.Draft)
                throw new InvalidOperationException("Questions can only be deleted from draft exams.");

            bool hasAnswers = await db.StudentAnswers.AnyAsync(a => a.QuestionId == questionId);
            if (hasAnswers)
                throw new InvalidOperationException("Cannot delete a question that already has student answers.");

            db.Questions.Remove(question);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return true;
        }

        private static DisplayQuestionDto MapToDisplayDto(Question q) => new()
        {
            Id = q.Id,
            ExamId = q.ExamId,
            QuestionText = q.QuestionText,
            QuestionType = q.QuestionType,
            Marks = q.Marks,
            OptionJson = q.OptionJson,
            CorrectAnswer = q.CorrectAnswer,
            ProgrammingLanguage = q is CodingQuestion c ? c.ProgrammingLanguage : null,
            StarterCode = q is CodingQuestion c2 ? c2.StarterCode : null
        };
    }
}