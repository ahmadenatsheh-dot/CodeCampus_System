# Phase 3 to 4 source inventory
Generated outputs and private runtime data excluded. See report for behavior changes.

|Change|File|Purpose|
|---|---|---|
|Added|.dockerignore|Delivery, configuration and documentation|
|Added|.github/workflows/verify.yml|CI gates|
|Updated|.gitignore|Delivery, configuration and documentation|
|Added|CHANGELOG.md|Delivery, configuration and documentation|
|Updated|Checks/Program.cs|Integration assertions|
|Updated|CodeCampus.API/AppDbContext.cs|Delivery, configuration and documentation|
|Updated|CodeCampus.API/Controllers/AuthController.cs|HTTP access and response handling|
|Updated|CodeCampus.API/Controllers/CoursesController.cs|HTTP access and response handling|
|Updated|CodeCampus.API/Controllers/CourseworkController.cs|HTTP access and response handling|
|Updated|CodeCampus.API/Controllers/ExamAttemptController.cs|HTTP access and response handling|
|Updated|CodeCampus.API/Controllers/ImagesController.cs|HTTP access and response handling|
|Added|CodeCampus.API/Controllers/OversightController.cs|HTTP access and response handling|
|Added|CodeCampus.API/Controllers/ReportsController.cs|HTTP access and response handling|
|Added|CodeCampus.API/Controllers/ReviewController.cs|HTTP access and response handling|
|Updated|CodeCampus.API/Controllers/SemesterController.cs|HTTP access and response handling|
|Added|CodeCampus.API/Controllers/TermsController.cs|HTTP access and response handling|
|Updated|CodeCampus.API/Controllers/WorkspaceController.cs|HTTP access and response handling|
|Updated|CodeCampus.API/DTOs/ExamAttemptDtos.cs|Request or response contract|
|Updated|CodeCampus.API/DTOs/ExamDtos.cs|Request or response contract|
|Updated|CodeCampus.API/DTOs/StudentAnswerDtos.cs|Request or response contract|
|Updated|CodeCampus.API/Middleware/GlobalExceptionMiddleware.cs|Delivery, configuration and documentation|
|Added|CodeCampus.API/Migrations/20261221050308_OversightAndResults.Designer.cs|Schema transition and metadata|
|Added|CodeCampus.API/Migrations/20261221050308_OversightAndResults.cs|Schema transition and metadata|
|Added|CodeCampus.API/Migrations/20261221093000_AcademicLedger.cs|Schema transition and metadata|
|Updated|CodeCampus.API/Migrations/AppDbContextModelSnapshot.cs|Schema transition and metadata|
|Updated|CodeCampus.API/Models/Assignment.cs|Persisted state and constraints|
|Updated|CodeCampus.API/Models/ExamAttempt.cs|Persisted state and constraints|
|Added|CodeCampus.API/Models/Oversight.cs|Persisted state and constraints|
|Updated|CodeCampus.API/Models/Semester.cs|Persisted state and constraints|
|Updated|CodeCampus.API/Models/StudentAnswer.cs|Persisted state and constraints|
|Updated|CodeCampus.API/Models/User.cs|Persisted state and constraints|
|Updated|CodeCampus.API/Program.cs|Application composition and access checks|
|Added|CodeCampus.API/Services/AcademicLedger.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/AnswerKeys.cs|Domain logic and state checks|
|Added|CodeCampus.API/Services/Audience.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/AuthService.cs|Domain logic and state checks|
|Added|CodeCampus.API/Services/ClusterBridge.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/CourseService.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/EnrollmentService.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/ExamAttemptService.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/ExamService.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/ExpiredAttemptWorker.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/IExamAttemptService.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/QuestionService.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/SectionService.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/SemesterLifecycleHostedService.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/SemesterService.cs|Domain logic and state checks|
|Updated|CodeCampus.API/Services/StudentAnswerService.cs|Domain logic and state checks|
|Added|CodeCampus.API/Services/SuspensionExpiry.cs|Domain logic and state checks|
|Added|CodeCampus.API/Services/TermCalendar.cs|Domain logic and state checks|
|Added|CodeCampus.API/Services/VersionStore.cs|Domain logic and state checks|
|Updated|CodeCampus.API/wwwroot/app.js|Bilingual client and visual assets|
|Updated|CodeCampus.API/wwwroot/assessment.js|Bilingual client and visual assets|
|Updated|CodeCampus.API/wwwroot/coursework.js|Bilingual client and visual assets|
|Added|CodeCampus.API/wwwroot/covers.js|Bilingual client and visual assets|
|Updated|CodeCampus.API/wwwroot/identity.js|Bilingual client and visual assets|
|Updated|CodeCampus.API/wwwroot/index.html|Bilingual client and visual assets|
|Added|CodeCampus.API/wwwroot/oversight.js|Bilingual client and visual assets|
|Added|CodeCampus.API/wwwroot/records.css|Bilingual client and visual assets|
|Added|CodeCampus.API/wwwroot/reports.js|Bilingual client and visual assets|
|Added|CodeCampus.API/wwwroot/session.js|Bilingual client and visual assets|
|Added|CodeCampus.API/wwwroot/study0.webp|Bilingual client and visual assets|
|Added|CodeCampus.API/wwwroot/study1.webp|Bilingual client and visual assets|
|Added|CodeCampus.API/wwwroot/terms.js|Bilingual client and visual assets|
|Updated|CodeCampus.API/wwwroot/workspace.js|Bilingual client and visual assets|
|Added|CodeCampus_Phase4_Preview.html|Offline demo|
|Added|CodeCampus_Phase4_Report.md|Delivery, configuration and documentation|
|Added|Dockerfile|Container packaging|
|Updated|FRONTEND_CHECKS.txt|Delivery, configuration and documentation|
|Added|PHASE4_DECISIONS.md|Delivery, configuration and documentation|
|Added|PHASE4_PROGRESS.md|Delivery, configuration and documentation|
|Added|PHASE4_REQUIREMENTS.md|Delivery, configuration and documentation|
|Added|PHASE4_RESUME.md|Delivery, configuration and documentation|
|Added|PHASE4_TEST_RESULTS.md|Delivery, configuration and documentation|
|Updated|README.md|Delivery, configuration and documentation|
|Updated|START_AR.md|Delivery, configuration and documentation|
|Updated|Start-CodeCampus.cmd|Delivery, configuration and documentation|
|Added|TRACEABILITY.md|Delivery, configuration and documentation|
|Added|compose.yaml|Local environment|
|Added|deploy/README.md|Infrastructure and private adapters|
|Added|deploy/gateway/Dockerfile|Infrastructure and private adapters|
|Added|deploy/gateway/gateway.py|Infrastructure and private adapters|
|Added|deploy/kubernetes.yaml|Infrastructure and private adapters|
|Added|reports/screens/V4Archive768.png|Visual evidence|
|Added|reports/screens/V4Attempt360.png|Visual evidence|
|Added|reports/screens/V4Directory1440.png|Visual evidence|
|Added|reports/screens/V4Live1440.png|Visual evidence|
|Added|reports/screens/V4Login1440.png|Visual evidence|
|Added|reports/screens/V4NewExam360.png|Visual evidence|
|Added|reports/screens/V4Person360.png|Visual evidence|
|Added|reports/screens/V4Signup768.png|Visual evidence|
|Added|reports/screens/V4Stats1440.png|Visual evidence|
|Added|reports/screens/V4Subjects1440.png|Visual evidence|
|Added|tests/Seed/Program.cs|Repeatable QA|
|Added|tests/Seed/Seed.csproj|Repeatable QA|
|Added|tests/audit.py|Repeatable QA|
|Added|tests/browser.py|Repeatable QA|
|Added|tests/load.js|Repeatable QA|
|Added|tests/qa.md|Repeatable QA|
|Added|tests/run.sh|Repeatable QA|
|Added|tests/visual.py|Repeatable QA|

## 2026-12-22 — Fixed course and section card consistency
- Locked the desktop course catalog to a stable three-column grid, tablet to two columns, and mobile to one column. A single course no longer expands to page width.
- Reused the established section-card component for the home course-to-section flow.
- Reused the same established section-card markup in the teaching picker after a course is selected, preserving section-cover loading and existing navigation actions.
- Bumped static asset cache versions to 4.3.2. No API, database, or migration changes.
