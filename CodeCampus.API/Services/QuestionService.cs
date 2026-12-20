﻿using CodeCampus.API.DTOs;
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

        public QuestionService(AppDbContext db)
        {
            this.db = db;
        }

        public async Task<DisplayQuestionDto> CreateQuestionAsync(CreateQuestionDto dto, int actorUserId, bool isAdmin)
        {
            var exam = await db.Exams
                .Include(e => e.Section)
                .FirstOrDefaultAsync(e => e.Id == dto.ExamId);

            if (exam == null)
                throw new KeyNotFoundException($"Exam with ID '{dto.ExamId}' was not found.");

            if (!isAdmin && exam.Section?.InstructorId != actorUserId)
                throw new UnauthorizedAccessException("You can only add questions to exams in your own sections.");

            if (exam.Status != ExamStatus.Draft)
                throw new InvalidOperationException("Questions can only be added to draft exams.");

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
                    string.IsNullOrWhiteSpace(dto.CorrectAnswer) ? null : dto.CorrectAnswer.Trim(),
                    dto.StarterCode),

                _ => throw new ArgumentException("Invalid question type.")
            };

            db.Questions.Add(question);
            await db.SaveChangesAsync();

            return MapToDisplayDto(question);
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
                .Where(q => q.ExamId == examId)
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
                bool isEnrolled = await db.Enrollments.AnyAsync(e =>
                    e.StudentId == actorUserId &&
                    e.SectionId == exam.SectionId &&
                    e.IsActive);

                if (!isEnrolled)
                    throw new UnauthorizedAccessException("You are not actively enrolled in this exam's section.");

                bool semesterIsActive = await db.Sections
                    .Where(s => s.Id == exam.SectionId)
                    .AnyAsync(s => s.Semester != null && s.Semester.IsActive);
                if (!semesterIsActive || exam.Status != ExamStatus.Published)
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
            }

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

        public async Task<bool> DeleteQuestionAsync(int questionId, int actorUserId, bool isAdmin)
        {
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