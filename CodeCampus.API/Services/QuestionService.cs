using CodeCampus.API.DTOs;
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

        public QuestionService(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<DisplayQuestionDto> CreateQuestionAsync(CreateQuestionDto dto)
        {
            bool examExists = await db.Exams.AnyAsync(e => e.Id == dto.ExamId);
            if (!examExists)
                throw new KeyNotFoundException($"Exam with ID '{dto.ExamId}' was not found.");

            Question question = dto.QuestionType switch
            {
                QuestionType.MultipleChoice => new MultipleChoiceQuestion(
                    dto.ExamId,
                    dto.QuestionText,
                    dto.Marks,
                    dto.OptionJson ?? throw new ArgumentException("OptionJson is required for multiple-choice questions."),
                    dto.CorrectAnswer ?? throw new ArgumentException("CorrectAnswer is required.")),

                QuestionType.TrueFalse => new True_FalseQuestion(
                    dto.ExamId,
                    dto.QuestionText,
                    dto.Marks,
                    dto.CorrectAnswer ?? throw new ArgumentException("CorrectAnswer is required.")),

                QuestionType.Coding => new CodingQuestion(
                    dto.ExamId,
                    dto.QuestionText,
                    dto.Marks,
                    dto.ProgrammingLanguage ?? throw new ArgumentException("ProgrammingLanguage is required for coding questions."),
                    dto.CorrectAnswer ?? string.Empty,
                    dto.StarterCode),

                _ => throw new ArgumentException("Invalid question type.")
            };

            db.Questions.Add(question);
            await db.SaveChangesAsync();

            return MapToDisplayDto(question);
        }

        public async Task<IEnumerable<DisplayQuestionDto>> GetQuestionsByExamIdAsync(int examId)
        {
            var questions = await db.Questions
                .AsNoTracking()
                .Where(q => q.ExamId == examId)
                .ToListAsync();

            return questions.Select(MapToDisplayDto);
        }

        public async Task<IEnumerable<StudentQuestionDto>> GetStudentQuestionsByExamIdAsync(int examId)
        {
            var questions = await db.Questions
                .AsNoTracking()
                .Where(q => q.ExamId == examId)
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

        public async Task<bool> DeleteQuestionAsync(int questionId)
        {
            var question = await db.Questions.FindAsync(questionId);
            if (question == null)
                return false;

            db.Questions.Remove(question);
            await db.SaveChangesAsync();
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