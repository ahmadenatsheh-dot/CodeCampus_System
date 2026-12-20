# CodeCampus – Custom Requirements Implementation

This update is based on the original `CodeCampus_System-main.zip`. The original application files were preserved; no controllers, services, models, DTOs, or migrations were deleted.

## Implemented behavior

### 1. Automatic semester lifecycle
- Added `SemesterLifecycleHostedService`.
- It synchronizes the current semester when the API starts and every six hours.
- The current semester is derived from the existing `Semester.CreateCurrent()` calendar rules.
- The current semester is activated automatically.
- Previously active semesters are archived by setting `IsActive = false`.
- Archived semester records are retained in the database; they are not deleted.
- Manual create/activate/deactivate semester endpoints were removed.
- Students only see the active semester in semester listing/detail endpoints.
- New sections and student enrollment are restricted to the active semester.

### 2. Section joining and JoinCode
- Students cannot create enrollments by sending `StudentId` or `SectionId`; their enrollment path remains `POST /api/Enrollment/join` using a JoinCode.
- Added `POST /api/Enrollment/add-by-email` for instructors and admins.
- The instructor can add registered, active, email-confirmed students by email to their own section.
- The instructor ownership check is enforced in the service.
- JoinCode is serialized only for the instructor who owns the section. It is omitted for students and admins.
- Student enrollment is rejected for inactive sections or archived semesters.

### 3. Exam EndTime semantics
- `StartTime` is the earliest permitted start time.
- `EndTime` is the latest permitted time to START an attempt.
- Once the student starts, `ExpiresAt` is calculated as `StartedAt + DurationInMinutes`.
- The attempt receives the full configured duration even if that means it expires after the exam's `EndTime`.
- Removed validation that incorrectly required the entire duration to fit between `StartTime` and `EndTime`.

### 4. Student exam visibility
- Student exam queries return only `Published` exams.
- Draft and Closed exams are not returned to students.
- `ExamStatus` is no longer included in the student exam DTO; staff DTOs retain it.
- Student exam visibility is also restricted to active semesters.
- Students do not receive `MaxAllowedViolations`.
- Student answer retrieval hides `IsCorrect` and `EarnedMarks` until the attempt has been submitted.

### 5. User profile IDs
- Removed the account `Id` from `CurrentUserDto` (`GET /api/Auth/me`).
- Removed `UserId` from the login response DTO.
- The internal user identifier remains in the JWT NameIdentifier claim because the API needs it for authenticated authorization. It is not returned as a profile field.
- Resource identifiers used internally by API routes remain where required for normal application operations; the frontend should not render these as user-facing labels or profile fields.

### 6. Student number
- Students can add a missing student number through `PUT /api/Auth/me/student-number`.
- The endpoint is restricted to the authenticated Student role.
- The number must be unique.
- It can only be set when the account does not already have a student number.

### 7. Admin-created accounts and access
- Added `POST /api/Auth/admin/create-student`.
- Added `POST /api/Auth/admin/create-instructor`.
- Both endpoints require the Admin role.
- Accounts created through these endpoints are activated and email-confirmed immediately; no registration verification code is sent.
- The normal login flow remains unchanged and still requires the 2FA code.
- Existing Admin bypasses in course, section, enrollment, exam, question, and grading services were preserved.

## API additions

### Admin creates a student
`POST /api/Auth/admin/create-student`

Uses the existing `RegisterStudentDto` request shape.

### Admin creates an instructor
`POST /api/Auth/admin/create-instructor`

Uses the existing `RegisterInstructorDto` request shape.

### Student adds student number
`PUT /api/Auth/me/student-number`

Request:
```json
{
  "studentNumber": "2026xxxx"
}
```

### Instructor/admin enrolls students by email
`POST /api/Enrollment/add-by-email`

Request:
```json
{
  "sectionId": 12,
  "emails": [
    "student1@example.edu",
    "student2@example.edu"
  ]
}
```

Only existing, active, email-confirmed Student accounts can be added. If an email is not registered as an active student, the operation fails rather than creating an account implicitly.

## Database and migrations
No database columns or entity relationships were added or removed, so no EF Core migration was generated. The existing MySQL/Pomelo provider and .NET 10 target framework were preserved.

## Verification limitations
- Static source checks were performed for preserved original files, removed semester mutation endpoints, automatic semester service registration, student-only published exam filtering, full-duration attempt expiry, and new admin/email/student-number endpoints.
- A .NET build and automated test run could not be executed in this environment because the .NET SDK (`dotnet`) is not installed.
- Apply the existing database migrations in your development environment, then run `dotnet build` and test the new endpoints against your MySQL database before deploying.


## Follow-up hardening (2026-12-20)
- Removed `InstructorId` from the section display response DTO. The instructor identity remains internal to authorization and database relationships. The admin-only section creation request may still accept an instructor ID for assignment; it is not returned as display data.
- Removed `StudentId` from exam-attempt response DTOs and from the student start-attempt request DTO. The backend always derives the student identity from the authenticated JWT claim.
- The university academic calendar was reviewed. The published 2025/2026 PPU calendar confirms that actual teaching dates differ from the previous generic month-based semester boundaries, and it notes dates may be amended. A complete 2026/2027 calendar was not available in the sources checked. Therefore, semester date boundaries were deliberately not guessed or replaced with invented dates; they still require the university's confirmed calendar before production use.
