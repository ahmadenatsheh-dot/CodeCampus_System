using CodeCampus.API.DTOs;
using CodeCampus.API.Models;
using CodeCampus.API.Models_Users;
using CodeCampus.API.QuestionModels;
using CodeCampus.API.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MySqlConnector;
using System.Text.Json;
using webapi_new;

var conn = new MySqlConnectionStringBuilder(Environment.GetEnvironmentVariable("CODECAMPUS_TEST_MYSQL")
    ?? throw new Exception("Set CODECAMPUS_TEST_MYSQL to a local test server."));
if (conn.Server is not ("localhost" or "127.0.0.1")) throw new Exception("Local tests only.");
conn.Database = "cc_check_" + Guid.NewGuid().ToString("N");
await using var provider = new ServiceCollection()
    .AddDbContext<AppDbContext>(options => options.UseMySql(conn.ConnectionString,
        new MySqlServerVersion(new Version(8,2,12)))).BuildServiceProvider();
await using var scope = provider.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
void Check(bool passed, string name)
{
    if (!passed) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
try
{
    await db.Database.MigrateAsync();
    Check(!(await db.Database.GetPendingMigrationsAsync()).Any(), "migrations");
    var teacher = new Instructor("Test Teacher","teacher@campus.edu","unused");
    var student = new Student("Test Student","2026001@students.example.edu","unused");
    var course = new Course("Test course","5050");
    teacher.ConfirmEmail();
    student.ConfirmEmail();
    db.AddRange(teacher,student);await db.SaveChangesAsync();course.InstructorId=teacher.Id;db.Add(course);
    await db.SaveChangesAsync();
    var semesters = new SemesterService(db);
    var sections = new SectionService(db,semesters);
    var section = await sections.CreateSectionAsync(new CreateSectionDto
        { CourseId=course.Id, SectionNumber=1 }, teacher.Id,false);
    Check(section.SemesterId == (await semesters.SynchronizeCurrentSemesterAsync()).Id &&
        await db.Semesters.CountAsync(s=>s.IsActive)==1,"automatic semester");
    Check(!string.IsNullOrEmpty(section.JoinCode),"teacher receives join code");
    foreach(var role in new[]{"Admin","Student","Instructor"})
    {
        var view = await sections.GetSectionByIdAsync(section.Id,student.Id,role);
        Check((role == "Admin" ? view != null : view == null) && view?.JoinCode == null, "code hidden from "+role+" outside owner role");
    }
    await new EnrollmentService(db).EnrollByJoinCodeAsync(student.Id,new(){JoinCode=section.JoinCode!});
    var mail = new TestMail();
    var config = new Microsoft.Extensions.Configuration.ConfigurationManager();
    config["Jwt:Key"] = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
    var auth = new AuthService(db,config,mail,NullLogger<AuthService>.Instance);
    var password = Guid.NewGuid().ToString("N")+"@A3";
    await auth.RegisterInstructorAsync(new(){FullName="New Teacher",Email="instructor@campus.edu",Password=password});
    await auth.CreateInstructorByAdminAsync(new(){FullName="New Teacher Two",Email="other@campus.edu",Password=password});
    await auth.CreateStudentByAdminAsync(new(){FullName="New Student",Email="new@campus.edu",Password=password});
    Check(mail.Code==null,"no registration code for admin-created accounts");
    foreach(var email in new[]{"instructor@campus.edu","other@campus.edu","new@campus.edu"})
    {
        mail.Code=null;
        var login = await auth.LoginAsync(new(){Email=email,Password=password});
        Check(login.RequiresTwoFactor && mail.Code?.Length==6,"first login requires code "+email);
        var token = await auth.VerifyTwoFactorAsync(new(){Email=email,Code=mail.Code!});
        Check(token.Token.Length>0,"code accepted "+email);
    }
    var added = await new EnrollmentService(db).AddStudentsByEmailAsync(
        new(){SectionId=section.Id,Emails=["new@campus.edu"]},teacher.Id,false);
    Check(added.Count==1 && added[0].StudentEmail=="new@campus.edu","email enrollment");
    await auth.SetStudentNumberAsync(student.Id,new(){StudentNumber="2026001"});
    Check((await auth.GetCurrentUserAsync(student.Id)).StudentNumber=="2026001","profile student number");
    async Task Reject(Func<Task> operation,string name)
    {
        try { await operation(); }
        catch(ArgumentException) { Check(true,name); return; }
        throw new Exception(name);
    }
    await Reject(()=>auth.SetStudentNumberAsync(student.Id,new(){StudentNumber="2026"}),"partial number rejected");
    await Reject(()=>auth.RegisterStudentAsync(new(){FullName="Test",Email="12345@personal.org",Password=password,StudentNumber="12345"}),"personal domain rejected");
    var teacherAccount=await db.Instructors.SingleAsync(x=>x.Email=="other@campus.edu");
    await auth.SetEmployeeAsync(teacherAccount.Id,new(){EmployeeNumber="E-200"});
    mail.Code=null;
    await auth.ForgotPasswordAsync(new(){Role="Instructor",Number="E-200",Email="wrong@campus.edu"});
    Check(mail.Code==null,"mismatched email and staff number");
    await auth.ForgotPasswordAsync(new(){Role="Instructor", Number="E-200"});
    var resetCode=mail.Code!;
    Check(resetCode?.Length==6,"staff recovery by number");
    await Reject(()=>auth.VerifyRecoveryAsync(new(){Role="Instructor",Number="E-200",Code=resetCode=="111111"?"222222":"111111"},null),"incorrect reset code");
    var challenge=new RecoveryCodeDto{Role="Instructor",Number="E-200",Code=resetCode!};
    var ticket=await auth.VerifyRecoveryAsync(challenge,null);
    await Reject(()=>auth.VerifyRecoveryAsync(challenge,null),"one-time code");
    await Reject(()=>auth.ChangePasswordAsync(teacherAccount.Id,new(){Ticket=ticket,CurrentPassword=password,NewPassword=password+"B"}),"wrong ticket purpose");
    var reset=new ResetPasswordDto{Role="Instructor",Number="E-200",Ticket=ticket,NewPassword=password+"B",ConfirmPassword=password+"B"};
    await auth.ResetPasswordAsync(reset);
    await Reject(()=>auth.ResetPasswordAsync(reset with {NewPassword=password+"C"}),"one-time ticket");
    await Reject(()=>auth.ChangePasswordAsync(teacherAccount.Id,new(){CurrentPassword=password+"B",NewPassword=password+"C"}),"change requires verification");
    var exam = new Exam(section.Id,"Test",60,DateTime.UtcNow.AddMinutes(-1),DateTime.UtcNow.AddMinutes(3),2);
    db.Add(exam);
    await db.SaveChangesAsync();
    var exams = new ExamService(db);
    Check(!(await exams.GetAllExamsAsync(false,student.Id,"Student")).Any(),"hidden draft");
    var q = new True_FalseQuestion(exam.Id,"Test question",3,"true");
    db.Add(q);
    exam.Publish();
    await db.SaveChangesAsync();
    async Task<StudentExamAttemptDto?> Start()
    {
        await using var other = provider.CreateAsyncScope();
        var attempts = new ExamAttemptService(other.ServiceProvider.GetRequiredService<AppDbContext>());
        try { return await attempts.StartAttemptAsync(student.Id,new(){ExamId=exam.Id}); }
        catch(InvalidOperationException ex) when(ex.Message.Contains("active attempt")) {return null;}
    }
    await sections.DeactivateSectionAsync(section.Id,teacher.Id,false);
    try { await Start(); throw new Exception("Inactive section allowed"); }
    catch(KeyNotFoundException) {Check(true,"inactive section rejected");}
    await sections.ActivateSectionAsync(section.Id,teacher.Id,false);
    var results = await Task.WhenAll(Start(),Start());
    Check(results.Count(a=>a!=null)==1 && await db.ExamAttempts.CountAsync()==1,"concurrent start");
    var attempt = results.Single(a=>a!=null)!;
    Check(attempt.ExpiresAt == attempt.StartedAt.AddMinutes(60) && attempt.ExpiresAt>exam.EndTime,"full duration");
    var answers = new StudentAnswerService(db);
    foreach(var choice in new[]{"false","true"})
    {
        var saved = await answers.SaveOrUpdateAnswerAsync(student.Id,new(){ExamAttemptId=attempt.Id,QuestionId=q.Id,Revision=choice=="true"?1:0,SelectedAnswer=choice});
        var json = JsonSerializer.Serialize(saved);
        Check(!json.Contains("IsCorrect") && !json.Contains("EarnedMarks"),"hidden grades on save "+choice);
    }
    Check((await answers.GetAnswersByAttemptIdAsync(attempt.Id,student.Id,"Student")).Single().EarnedMarks==null,"hidden grade on read");
    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE ExamAttempts SET StartedAt={DateTime.UtcNow.AddHours(-2)}, ExpiresAt={DateTime.UtcNow.AddMinutes(-1)} WHERE Id={attempt.Id}");
    db.ChangeTracker.Clear();
    var worker = new ExpiredAttemptWorker(provider.GetRequiredService<IServiceScopeFactory>(),NullLogger<ExpiredAttemptWorker>.Instance);
    await worker.ProcessBatchAsync(default);
    var done = await db.ExamAttempts.SingleAsync();
    Check(done.IsSubmitted && done.TotalScore==3 && done.SubmittedAt==done.ExpiresAt,"expired attempt scored");
    Check(await worker.ProcessBatchAsync(default)==0,"idempotent worker");
    try { await answers.SaveOrUpdateAnswerAsync(student.Id,new(){ExamAttemptId=attempt.Id,QuestionId=q.Id,SelectedAnswer="false"}); throw new Exception("Changed after submission"); }
    catch(InvalidOperationException ex) when(ex.Message.Contains("submission")) {Check(true,"immutable submission");}

    var manager = new Admin("Manager","manager@example.edu","unused");
    manager.ConfirmEmail();
    db.Add(manager);
    await db.SaveChangesAsync();
    var courses = new CourseService(db);
    var module = await courses.CreateCourseAsync(new(){CourseName="Test module",CourseCode="5071",InstructorKey=teacher.Email},manager.Id,true);
    Check(await db.Courses.AnyAsync(c=>c.Id==module.Id && c.InstructorId==teacher.Id),"course delegated by email");
    var self = await sections.CreateSectionAsync(new(){CourseId=module.Id,SectionNumber=1},manager.Id,true);
    Check(self.JoinCode==null && await db.Sections.AnyAsync(s=>s.Id==self.Id && s.InstructorId==manager.Id),"admin owns a section");
    var owned = await sections.CreateSectionAsync(new(){CourseId=module.Id,SectionNumber=2,InstructorId=manager.Id,DisplayName="Display only"},teacher.Id,false);
    Check(owned.DisplayName=="Display only" && await db.Sections.AnyAsync(s=>s.Id==owned.Id && s.InstructorId==teacher.Id),"display name and client input cannot reassign owner");
    try {await sections.UpdateSectionAsync(self.Id,new(){SectionNumber=7},teacher.Id,false); throw new Exception("cross edit");}
    catch(UnauthorizedAccessException){Check(true,"other instructor cannot edit admin section");}
    try {await sections.CreateSectionAsync(new(){CourseId=module.Id,SectionNumber=7},teacherAccount.Id,false); throw new Exception("cross course");}
    catch(UnauthorizedAccessException){Check(true,"unassigned instructor cannot create section");}
    await Reject(()=>new EnrollmentService(db).AddStudentsByEmailAsync(new(){SectionId=self.Id,Emails=["2026001",student.Email]},manager.Id,true),"reject student numbers in email lists");
    var byEmail = await new EnrollmentService(db).AddStudentsByEmailAsync(new(){SectionId=self.Id,Emails=[student.Email.ToUpperInvariant(),student.Email]},manager.Id,true);
    Check(byEmail.Count==1,"email addresses deduplicated");
    try {await courses.CreateCourseAsync(new(){CourseName="Duplicate",CourseCode="5071"},teacher.Id,false);throw new Exception("duplicate");}
    catch(InvalidOperationException){Check(true,"per instructor course code uniqueness");}
    var independent=await courses.CreateCourseAsync(new(){CourseName="Independent",CourseCode="5071"},teacherAccount.Id,false);
    var otherOwnerSection = await sections.CreateSectionAsync(new(){CourseId=independent.Id,SectionNumber=1},teacherAccount.Id,false);
    var register = new EnrollmentService(db);
    async Task ExpectCourseConflict(Func<Task> call)
    {
        try { await call(); }
        catch (InvalidOperationException ex) when (ex.Message.Contains("another section of this course"))
        { Check(true, "duplicate course enrollment blocked"); return; }
        throw new Exception("Duplicate course enrollment accepted");
    }
    await ExpectCourseConflict(() => register.EnrollByJoinCodeAsync(student.Id,new(){JoinCode=otherOwnerSection.JoinCode!}));
    await ExpectCourseConflict(() => register.CreateEnrollmentAsync(new(){StudentId=student.Id,SectionId=owned.Id},teacher.Id,false));
    await ExpectCourseConflict(() => register.AddStudentsByEmailAsync(new(){SectionId=owned.Id,Emails=[student.Email]},teacher.Id,false));
    var originId = await db.Enrollments.Where(e=>e.StudentId==student.Id && e.SectionId==section.Id).Select(e=>e.Id).SingleAsync();
    await ExpectCourseConflict(() => register.UpdateEnrollmentAsync(originId,new(){SectionId=owned.Id},teacher.Id,false));
    await courses.DeactivateCourseAsync(independent.Id);
    Check((await courses.GetCourseByIdAsync(module.Id))!.IsActive && !(await courses.GetCourseByIdAsync(independent.Id))!.IsActive,"same number independent owners");
    var second=await db.Students.SingleAsync(u=>u.Email=="new@campus.edu");
    var secondAttempt=new ExamAttempt(exam,second.Id);
    db.Add(secondAttempt);
    await db.SaveChangesAsync();
    var answerB=new StudentAnswer(secondAttempt.Id,q.Id,"false");
    answerB.AutoGrade(q);
    db.Add(answerB);
    secondAttempt.Submit(0);
    var closed=await db.Exams.SingleAsync(x=>x.Id==exam.Id);
    closed.HoldGrades=true;
    closed.Close();
    await db.SaveChangesAsync();
    db.ChangeTracker.Clear();
    try {await AnswerKeys.RegradeAsync(db,q.Id,"false",teacherAccount.Id,false);throw new Exception("unauthorized regrade");}
    catch(KeyNotFoundException){Check(true,"other instructor blocked");}
    await Reject(()=>AnswerKeys.RegradeAsync(db,q.Id,"maybe",teacher.Id,false),"invalid true false key");
    db.ChangeTracker.Clear();
    Check(await AnswerKeys.RegradeAsync(db,q.Id,"false",teacher.Id,false)==2,"all attempts regraded after close");
    db.ChangeTracker.Clear();
    Check((await db.ExamAttempts.FindAsync(attempt.Id))!.TotalScore==0 && (await db.ExamAttempts.FindAsync(secondAttempt.Id))!.TotalScore==3,"score decrease and increase");
    Check((await answers.GetAnswersByAttemptIdAsync(secondAttempt.Id,second.Id,"Student")).Single().EarnedMarks==null,"regrading keeps scores hidden");
    var hw=new Assignment{SectionId=section.Id,Title="Test homework",DueAt=DateTime.UtcNow.AddDays(-1),Expected="x",Points=7,HoldGrades=true};
    db.Add(hw);
    await db.SaveChangesAsync();
    db.AddRange(new HomeworkSubmission{AssignmentId=hw.Id,StudentId=student.Id,Answer="x",Score=7,SubmittedAt=DateTime.UtcNow},
        new HomeworkSubmission{AssignmentId=hw.Id,StudentId=second.Id,Answer="y",Score=0,SubmittedAt=DateTime.UtcNow});
    await db.SaveChangesAsync();
    db.ChangeTracker.Clear();
    await AnswerKeys.HomeworkAsync(db,hw.Id,"Y",teacher.Id,false);
    db.ChangeTracker.Clear();
    Check(await db.HomeworkSubmissions.AnyAsync(h=>h.StudentId==student.Id&&h.Score==0)&&await db.HomeworkSubmissions.AnyAsync(h=>h.StudentId==second.Id&&h.Score==7)&&
        await db.Assignments.AnyAsync(a=>a.Id==hw.Id&&a.HoldGrades),"homework regrade both directions and hold");
    var scheduledWork = new Assignment { SectionId=section.Id, Title="Scheduled homework", DueAt=DateTime.UtcNow.AddHours(4), Points=5, Status=CodeCampus.API.Enums.ExamStatus.Draft, PublishAt=DateTime.UtcNow.AddHours(1) };
    var manualWork = new Assignment { SectionId=section.Id, Title="Manual homework", DueAt=DateTime.UtcNow.AddHours(4), Points=5, Status=CodeCampus.API.Enums.ExamStatus.Draft };
    db.AddRange(scheduledWork,manualWork);
    await db.SaveChangesAsync();
    Check(await PublicationWorker.PublishDueAssignmentsAsync(db)==0,"no early assignment publication");
    var viewer = new CodeCampus.API.Controllers.CourseworkController(db,null!);
    viewer.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext {
        HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext {
            User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
                new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, student.Id.ToString()),
                        new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, "Student") }, "test"))
        }
    };
    var workResponse = (Microsoft.AspNetCore.Mvc.OkObjectResult)await viewer.List();
    var notices = JsonSerializer.SerializeToElement(workResponse.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    var scheduledNotice = notices.EnumerateArray().Single(x=>x.GetProperty("id").GetInt32()==scheduledWork.Id);
    Check(scheduledNotice.GetProperty("publishAt").ValueKind==JsonValueKind.String &&
        !scheduledNotice.TryGetProperty("instructions",out _) && !scheduledNotice.TryGetProperty("expected",out _) &&
        !scheduledNotice.TryGetProperty("hasFile",out _) &&
        !notices.EnumerateArray().Any(x=>x.GetProperty("id").GetInt32()==manualWork.Id),"assignment notices exclude content and manual drafts");
    await db.Assignments.Where(a=>a.Id==scheduledWork.Id).ExecuteUpdateAsync(x=>x.SetProperty(a=>a.PublishAt,DateTime.UtcNow.AddMinutes(-1)));
    Check(await PublicationWorker.PublishDueAssignmentsAsync(db)==1 && await PublicationWorker.PublishDueAssignmentsAsync(db)==0,"homework scheduled publication once");
    Check(await db.Assignments.AnyAsync(a=>a.Id==scheduledWork.Id&&a.Status==CodeCampus.API.Enums.ExamStatus.Published&&a.PublishAt==null) &&
        await db.Assignments.AnyAsync(a=>a.Id==manualWork.Id&&a.Status==CodeCampus.API.Enums.ExamStatus.Draft),"homework publication preserves manual drafts");
    var scheduled=await exams.CreateExamAsync(new(){SectionId=section.Id,Title="Scheduled",StartTime=DateTime.UtcNow.AddHours(2),DurationInMinutes=20,PublishAt=DateTime.UtcNow.AddHours(1)},teacher.Id,false);
    var manual=await exams.CreateExamAsync(new(){SectionId=section.Id,Title="Manual",StartTime=DateTime.UtcNow.AddHours(2),DurationInMinutes=20},teacher.Id,false);
    var qs=new QuestionService(db);
    CreateQuestionDto item=new(){ExamId=scheduled.Id,Marks=2,QuestionType=CodeCampus.API.Roles.QuestionType.MultipleChoice,QuestionText="Which?",OptionJson="[\"A\",\"B\",\"C\",\"D\",\"E\"]",CorrectAnswer="C"};
    await Reject(()=>qs.CreateBatchAsync([item,item with{CorrectAnswer="Z"}],teacher.Id,false),"batch validation");
    Check(!await db.Questions.AnyAsync(x=>x.ExamId==scheduled.Id),"bad batch not partially saved");
    await qs.CreateBatchAsync([item,item with{QuestionText="Second?"}],teacher.Id,false);
    await qs.CreateQuestionAsync(item with{ExamId=manual.Id},teacher.Id,false);
    Check(await PublicationWorker.PublishDueAsync(db)==0,"no early exam publication");
    var previews = (await exams.GetAllExamsAsync(false,student.Id,"Student")).ToList();
    Check(previews.Any(e=>e.Id==scheduled.Id && e.PublishAt.HasValue && e.IsUpcoming && !e.CanStartNewAttempt)
        && !previews.Any(e=>e.Id==manual.Id),"scheduled exam notice only");
    Check(await exams.GetExamByIdAsync(scheduled.Id,student.Id,"Student")==null,"scheduled exam details inaccessible");
    await db.Exams.Where(x=>x.Id==scheduled.Id).ExecuteUpdateAsync(x=>x.SetProperty(e=>e.PublishAt,DateTime.UtcNow.AddMinutes(-1)));
    db.ChangeTracker.Clear();
    Check(await PublicationWorker.PublishDueAsync(db)==1 && await PublicationWorker.PublishDueAsync(db)==0,"scheduled publication once");
    var visible=await exams.GetAllExamsAsync(false,student.Id,"Student");
    Check(visible.Any(e=>e.Id==scheduled.Id)&&!visible.Any(e=>e.Id==manual.Id),"only published exam visible");
    Check(await exams.PublishExamAsync(manual.Id,teacher.Id,false),"manual publication");
    var draft = await exams.CreateExamAsync(new(){SectionId=section.Id,Title="Cancel schedule",DurationInMinutes=30,
        StartTime=DateTime.UtcNow.AddHours(3),PublishAt=DateTime.UtcNow.AddHours(1)},teacher.Id,false);
    var changed=await exams.UpdateExamAsync(draft.Id,new(){Title=draft.Title,DurationInMinutes=30,StartTime=draft.StartTime,PublishAt=null},teacher.Id,false);
    Check(!(await exams.GetAllExamsAsync(false,student.Id,"Student")).Any(e=>e.Id==draft.Id),"cancelled notice disappears");
    Check(changed!.PublishAt==null && changed.Status==CodeCampus.API.Enums.ExamStatus.Draft,"schedule can return to manual draft");
    await Reject(()=>exams.CreateExamAsync(new(){SectionId=section.Id,Title="Too late",DurationInMinutes=30,
        StartTime=DateTime.UtcNow.AddHours(1),EndTime=DateTime.UtcNow.AddHours(2),PublishAt=DateTime.UtcNow.AddHours(3)},teacher.Id,false),"publication after entry window rejected");
    var coding = new CodingQuestion(draft.Id,"Print",4,"C#");
    db.Questions.Add(coding);
    await db.SaveChangesAsync();
    var response = new StudentAnswer(secondAttempt.Id,coding.Id,"Print()");
    response.AutoGrade(coding);
    Check(response.EarnedMarks==null,"code without key graded manually");
    coding.ExactCodeMatch=true;
    coding.CorrectAnswer="print()";
    response.AutoGrade(coding);
    Check(response.EarnedMarks==0,"code matching respects case");
    coding.CorrectAnswer="Print()";
    response.AutoGrade(coding);
    Check(response.EarnedMarks==4,"exact code match");
}
finally
{
    await db.Database.EnsureDeletedAsync(); // Only the random cc_check database above.
}

sealed class TestMail : IEmailService
{
    public string? Code { get; set; }
    public Task SendTwoFactorCodeAsync(string email,string name,string code)
    {
        Code=code;
        return Task.CompletedTask;
    }
    public Task SendEmailAsync(string email,string subject,string body) => throw new Exception("Unexpected email");
    public Task SendVerificationCodeAsync(string email,string name,string code) => throw new Exception("Unexpected verification");
    public Task SendPasswordResetCodeAsync(string email,string name,string code) {Code=code;return Task.CompletedTask;}
    public Task SendPasswordChangedNotificationAsync(string email,string name) => Task.CompletedTask;
}
