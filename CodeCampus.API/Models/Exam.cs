﻿
using CodeCampus.API.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace CodeCampus.API.Models
{
    public class Exam
    {
        public DateTime? PublishAt { get; private set; }

        public void SchedulePublication(DateTime? when)
        {
            EnsureDraft();
            if (when.HasValue && (when.Value <= DateTime.UtcNow || when.Value.Kind != DateTimeKind.Utc ||
                (EndTime.HasValue && when.Value >= EndTime.Value)))
                throw new ArgumentException("Publication must be in the future and before the latest start.");
            PublishAt = when;
        }

        public bool HoldGrades { get; set; }
        private int id;
        private int sectionId;
        private string title = string.Empty;
        private int durationInMinutes;
        private DateTime startTime;
        private DateTime? endTime;
        private int maxAttempts;
        private int? maxAllowedViolations;
        private ExamStatus status;

        private Exam()
        {
            
        }

        public Exam(
            int sectionId,
            string title,
            int durationInMinutes,
            DateTime startTime,
            DateTime? endTime = null,
            int maxAttempts = 1,
            int? maxAllowedViolations = null)
        {
            this.SectionId = sectionId;
            this.Status = ExamStatus.Draft;

            this.SetTitle(title);
            this.SetDuration(durationInMinutes);
            this.SetMaxAttempts(maxAttempts);
            this.SetMaxAllowedViolations(maxAllowedViolations);
            this.SetSchedule(startTime, endTime);
        }

        public int SectionId
        {
            get { return sectionId; }
            private set
            {
                if (value <= 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Section ID must be greater than 0.");
                sectionId = value;
            }
        }
        public int Id
        {
            get { return id; }
            private set { id = value; }
        }

        public string Title
        {
            get { return title; }
            private set { title = value; }
        }

        public int DurationInMinutes
        {
            get { return durationInMinutes; }
            private set { durationInMinutes = value; }
        }

        public DateTime StartTime
        {
            get { return startTime; }
            private set { startTime = value; }
        }

        public DateTime? EndTime
        {
            get { return endTime; }
            private set { endTime = value; }
        }

        public int MaxAttempts
        {
            get { return maxAttempts; }
            private set { maxAttempts = value; }
        }

        public int? MaxAllowedViolations
        {
            get { return maxAllowedViolations; }
            private set { maxAllowedViolations = value; }
        }

        public ExamStatus Status
        {
            get { return status; }
            private set { status = value; }
        }

        

        private void EnsureDraft()
        {
            if (Status != ExamStatus.Draft)
                throw new InvalidOperationException(
                    "Only draft exams can be modified.");
        }

        private static void ValidateUtc(DateTime date)
        {
            if (date == default)
                throw new ArgumentException(
                    "Date cannot be the default value.");

            if (date.Kind != DateTimeKind.Utc)
                throw new ArgumentException(
                    "Date must be in UTC format.");
        }


        public void SetTitle(string newTitle)
        {
            EnsureDraft();

            if (string.IsNullOrWhiteSpace(newTitle))
                throw new ArgumentException(
                    "Exam title cannot be empty.");

            this.Title = newTitle.Trim();
        }

        public void SetDuration(int newDuration)
        {
            EnsureDraft();

            if (newDuration <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(newDuration),
                    "Duration must be greater than 0 minutes.");

            this.DurationInMinutes = newDuration;
        }

        public void SetMaxAttempts(int newMaxAttempts)
        {
            EnsureDraft();

            if (newMaxAttempts <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(newMaxAttempts),
                    "Max attempts must be at least 1.");

            this.MaxAttempts = newMaxAttempts;
        }

        public void SetMaxAllowedViolations(int? newMaxViolations)
        {
            EnsureDraft();

            if (newMaxViolations.HasValue &&
                newMaxViolations.Value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(newMaxViolations),
                    "Max allowed violations cannot be negative.");
            }

            this.MaxAllowedViolations = newMaxViolations;
        }

        public void SetSchedule(
            DateTime newStartTime,
            DateTime? newEndTime)
        {
            EnsureDraft();

            ValidateUtc(newStartTime);

            if (newEndTime.HasValue)
            {
                ValidateUtc(newEndTime.Value);

                if (newEndTime.Value <= newStartTime)
                    throw new ArgumentException(
                        "EndTime must be after StartTime.");

            }

            this.StartTime = newStartTime;
            this.EndTime = newEndTime;
        }


        public void Publish()
        {
            if (Status != ExamStatus.Draft)
                throw new InvalidOperationException(
                    "Only draft exams can be published.");

            if (string.IsNullOrWhiteSpace(Title))
                throw new InvalidOperationException(
                    "Exam title is required.");

            if (DurationInMinutes <= 0)
                throw new InvalidOperationException(
                    "Exam duration must be valid.");

            if (StartTime == default)
                throw new InvalidOperationException(
                    "Exam start time is required.");

            if (EndTime.HasValue &&
                DateTime.UtcNow > EndTime.Value)
            {
                throw new InvalidOperationException(
                    "Cannot publish an expired exam.");
            }

            PublishAt = null;
            Status = ExamStatus.Published;
        }

        public void Close()
        {
            if (Status == ExamStatus.Closed)
                return;

            if (Status != ExamStatus.Published)
                throw new InvalidOperationException(
                    "Only published exams can be closed.");

            Status = ExamStatus.Closed;
        }


        [NotMapped]
        public bool IsVisibleToStudents =>
            Status == ExamStatus.Published;

        [NotMapped]
        public bool IsClosed =>
            Status == ExamStatus.Closed;

        [NotMapped]
        public bool IsUpcoming =>
            Status == ExamStatus.Published &&
            DateTime.UtcNow < StartTime;

        [NotMapped]
        public bool IsExpired =>
            EndTime.HasValue &&
            DateTime.UtcNow > EndTime.Value;

        [NotMapped]
        public bool CanStartNewAttempt =>
            Status == ExamStatus.Published &&
            DateTime.UtcNow >= StartTime &&
            (!EndTime.HasValue ||
             DateTime.UtcNow <= EndTime.Value);
        //علاقة الامتحان بعدد المحاولات
        public ICollection<ExamAttempt> Attempts { get; set; } = new List<ExamAttempt>();
        //علاقة الامتحان بالاسئلة
        public ICollection<Question> Questions { get; set; } = new List<Question>();
        //علاقة الامتحان بالشعبة
        [ForeignKey(nameof(SectionId))]
        public Section? Section { get; private set; }
    }

}
