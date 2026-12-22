using CodeCampus.API.Models;
using CodeCampus.API.Services;
using CodeCampus.API.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using webapi_new;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

void Assert(bool ok,string label){if(!ok)throw new Exception(label);}
async Task Reject(Func<Task> attempt, bool blocked=false){
    try { await attempt(); }
    catch(OtpBlockedException e) when (blocked && e.Seconds>0){return;}
    catch(Exception e) when (!blocked && e is UnauthorizedAccessException or ArgumentException){return;}
    throw new Exception("Unexpected verification result");
}
var mysql = new DbContextOptionsBuilder<AppDbContext>().UseMySql("Server=localhost;database=checks",new MySqlServerVersion(new Version(8,2,12))).Options;
using(var context=new AppDbContext(mysql)){
 Assert(!context.Database.HasPendingModelChanges(),"EF snapshot");
 Assert(context.GetService<IMigrator>().GenerateScript("20261221153000_VerificationCooldown").Contains("OtpWindows"),"Migration SQL");
}
var enrollmentOptions=new DbContextOptionsBuilder<AppDbContext>()
 .UseInMemoryDatabase(Guid.NewGuid().ToString())
 .ConfigureWarnings(w=>w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)).Options;
using(var db=new AppDbContext(enrollmentOptions)){
 var term=Semester.CreateCurrent();
 var student=new Student("Test Student","learner@campus.edu","unused");
 student.ConfirmEmail();
 db.AddRange(term,student);await db.SaveChangesAsync();
 var section=new Section(1,term.Id,10,1);
 db.Add(section);await db.SaveChangesAsync();
 var service=new EnrollmentService(db);
 await Reject(()=>service.AddStudentsByEmailAsync(new(){SectionId=section.Id,Emails=["202601",student.Email]},10,false));
 Assert(!db.Enrollments.Any(),"No partial enrollment");
 var batch=await service.AddStudentsByEmailAsync(new(){SectionId=section.Id,Emails=[student.Email,student.Email.ToUpperInvariant()]},10,false);
 Assert(batch.Count==1 && batch[0].StudentEmail==student.Email,"Email enrollment");
 Console.WriteLine("PASS email-only enrollment and duplicate removal");
}
var cfg=new ConfigurationManager();
cfg["Jwt:Key"]=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
var password=Guid.NewGuid()+"@aB4";
var hash=BCrypt.Net.BCrypt.HashPassword(password,4);
foreach(var use in Enum.GetValues<OtpUse>()){
 var options=new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
 using var db=new AppDbContext(options);
 var time=new Clock();
 var mail=new Mail();
 var auth=new AuthService(db,cfg,mail,NullLogger<AuthService>.Instance,time);
 const string address="tester@campus.edu";
 var user=new Student("Test Student",address,hash);
 if(use!=OtpUse.Activation)user.ConfirmEmail();
 db.Add(user);await db.SaveChangesAsync();int id=user.Id;
 LinkAcademicDto Link(string? code)=>new(){Email="2026001@students.example.edu",StudentNumber="2026001",Code=code,CurrentPassword=code==null?password:null};
 async Task Send(){
   switch(use){
    case OtpUse.Activation:await auth.ResendVerificationCodeAsync(new(){Email=address});break;
    case OtpUse.Login:await auth.LoginAsync(new(){Email=address,Password=password});break;
    case OtpUse.Reset:await auth.ForgotPasswordAsync(new(){Email=address,Role="Student"});break;
    case OtpUse.Change:await auth.RequestChangeAsync(id);break;
    case OtpUse.Link:await auth.LinkAcademicAsync(id,Link(null));break;
   }
 }
 async Task Enter(string code){
   switch(use){
    case OtpUse.Activation:await auth.ConfirmEmailAsync(new(){Email=address,Code=code});break;
    case OtpUse.Login:await auth.VerifyTwoFactorAsync(new(){Email=address,Code=code});break;
    case OtpUse.Reset:await auth.VerifyRecoveryAsync(new(){Email=address,Role="Student",Code=code},null);break;
    case OtpUse.Change:await auth.VerifyRecoveryAsync(new(){Code=code},id);break;
    case OtpUse.Link:await auth.LinkAcademicAsync(id,Link(code));break;
   }
 }
 var now=time.Utc;
 foreach(var delay in new[]{60,120,240,480,600,600}){
  var prior=mail.Count;
  await Send();
  Assert(mail.Count==prior+1,"issued "+use);
  Assert(user.ResendIn(use,time.Utc)==delay,"delay "+use);
  var end=use switch {OtpUse.Login=>user.TwoFactorCodeExpiresAt,OtpUse.Activation=>user.EmailVerificationCodeExpiresAt,_=>user.PasswordResetCodeExpiresAt};
  Assert(end==time.Utc.AddMinutes(User.Lifetime(use)),"expiry "+use);
  if(delay==60){time.Advance(User.Lifetime(use)*60);await Reject(()=>Enter(mail.Code));}
  else time.Advance(delay);
 }
 time.Advance(901);
 for(var round=0;round<3;round++){
   await Send();
   int count=mail.Count;
   await Send();Assert(count==mail.Count,"premature resend");
   for(int i=1;i<=3;i++){
    await Reject(()=>Enter("000000"),round==2&&i==3);
    db.ChangeTracker.Clear();user=await db.Students.SingleAsync();
    Assert(!user.IsLockedOut,"password lockout");
   }
   await Reject(()=>Enter(mail.Code),round==2);
   if(round<2)time.Advance(60<<round);
 }
 Assert(user.BlockedFor(use,time.Utc)==900,"9 attempts "+use);
 Assert(user.BlockedFor(use==OtpUse.Login?OtpUse.Reset:OtpUse.Login,time.Utc)==0,"isolation");
 var before=mail.Count;
 if(use==OtpUse.Login)await Reject(Send,true);else await Send();
 Assert(before==mail.Count,"blocked send");
 time.Advance(900);
 await Send();
 Assert(mail.Count==before+1,"resumed");
 await Reject(()=>Enter("000000"));
 await Enter(mail.Code);
 Assert(user.OtpWindows==null,"successful reset");
 if(use!=OtpUse.Link)await Reject(()=>Enter(mail.Code));
 Console.WriteLine($"PASS {use} lifetime, resend, cap, 3/9, persistence, unlock, success");
}
var check=new Student("Example","example@campus.edu",hash);
var epoch=DateTime.UtcNow;
for(int i=0;i<3;i++){
 var point=epoch.AddMinutes(10*i);
 check.SetEmailVerificationCode("dummy",point.AddMinutes(10));
 for(int j=0;j<3;j++)check.RecordFailedEmailVerificationAttempt(point);
 Assert(check.BlockedFor(OtpUse.Activation,point)==0,"rolling window");
}
Console.WriteLine("PASS sliding window / EF migration");
sealed class Clock:TimeProvider{
 public DateTime Utc{get;private set;}=DateTime.UtcNow;
 public override DateTimeOffset GetUtcNow()=>new(Utc);
 public void Advance(int seconds)=>Utc=Utc.AddSeconds(seconds);
}
sealed class Mail:IEmailService{
 public int Count; public string Code="";
 Task Capture(string code){if(code.Length!=6)throw new Exception("Missing code");Count++;Code=code;return Task.CompletedTask;}
 public Task SendEmailAsync(string email,string subject,string body)=>Capture(Regex.Match(body,@"\d{6}").Value);
 public Task SendVerificationCodeAsync(string email,string name,string code)=>Capture(code);
 public Task SendTwoFactorCodeAsync(string email,string name,string code)=>Capture(code);
 public Task SendPasswordResetCodeAsync(string email,string name,string code)=>Capture(code);
 public Task SendPasswordChangedNotificationAsync(string email,string name)=>Task.CompletedTask;
}
