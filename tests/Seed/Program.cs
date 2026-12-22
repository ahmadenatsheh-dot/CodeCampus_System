using CodeCampus.API.Models;
using CodeCampus.API.Models_Users;
using Microsoft.EntityFrameworkCore;
using webapi_new;
var guard=new MySqlConnector.MySqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ConnectionStrings__Connection"));
if(guard.Server is not ("127.0.0.1" or "localhost")||!guard.Database.StartsWith("cc_ui_")||string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TEMP_PASSWORD"))) throw new Exception("Disposable local UI databases only.");
var builder=new DbContextOptionsBuilder<AppDbContext>().UseMySql(Environment.GetEnvironmentVariable("ConnectionStrings__Connection"),new MySqlServerVersion(new Version(8,2,12)));
using var db=new AppDbContext(builder.Options);
await db.Database.MigrateAsync();
var pass=BCrypt.Net.BCrypt.HashPassword(Environment.GetEnvironmentVariable("TEMP_PASSWORD"));
User[] users=[new Admin("Test Admin","admin@campus.edu",pass),new Instructor("Instructor Name","teacher@campus.edu",pass){EmployeeNumber="E-22"},new Student("أحمد النتشة","123456@students.example.edu",pass,"123456")];
foreach(var u in users)u.ConfirmEmail();
db.AddRange(users);
await db.SaveChangesAsync();
var instructor=(Instructor)users[1];instructor.EmployeeNumber="T-55";
var term=Semester.CreateCurrent();var course=new Course("تراكيب البيانات","5050"){InstructorId=instructor.Id};
db.AddRange(term,course);await db.SaveChangesAsync();
var section=new Section(course.Id,term.Id,instructor.Id,1);db.Add(section);await db.SaveChangesAsync();
var exam=new Exam(section.Id,"اختبار البرمجة",60,DateTime.UtcNow.AddMinutes(-5),DateTime.UtcNow.AddDays(2),1,0);
var hw=new Assignment{SectionId=section.Id,Title="تطبيق المكدس",Instructions="Implement a stack",DueAt=DateTime.UtcNow.AddDays(1),Points=10};
db.AddRange(exam,hw,new Enrollment(users[2].Id,section.Id));await db.SaveChangesAsync();
var code=new CodeCampus.API.QuestionModels.CodingQuestion(exam.Id,"اطبع الرقم 42",5,"C++","print(42)"){ExactCodeMatch=true};
db.AddRange(code,new CodeCampus.API.QuestionModels.True_FalseQuestion(exam.Id,"Stack uses LIFO",5,"true"));
exam.Publish();await db.SaveChangesAsync();
for(int i=1;i<=24;i++){
 var u=new Student("Student "+i.ToString("D2"),$"9{i:D6}@students.example.edu",pass,$"9{i:D6}");u.ConfirmEmail();db.Add(u);await db.SaveChangesAsync();
 var a=new ExamAttempt(exam,u.Id);a.Submit(i%11);db.AddRange(a,new Enrollment(u.Id,section.Id),new HomeworkSubmission{AssignmentId=hw.Id,StudentId=u.Id,SubmittedAt=DateTime.UtcNow,Answer="A",Score=i%10});await db.SaveChangesAsync();
}
if(Environment.GetEnvironmentVariable("BULK")=="yes"){
 var fields=await db.Database.SqlQueryRaw<string>("SELECT COLUMN_NAME AS Value FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='Users' AND COLUMN_NAME<>'Id' ORDER BY ORDINAL_POSITION").ToListAsync();
 string cols=string.Join(",",fields.Select(x=>$"`{x}`"));
 string vals=string.Join(",",fields.Select(x=>x switch{"FullName"=>"concat('Demo ',digits.n+@base)","Email"=>"concat('s',digits.n+@base,'@example.invalid')","StudentNumber"=>"cast(digits.n+@base AS CHAR)","PasswordHash"=>"'unused'",_=>$"u.`{x}`"}));
 var digits="(SELECT 0 i UNION ALL SELECT 1 UNION ALL SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4 UNION ALL SELECT 5 UNION ALL SELECT 6 UNION ALL SELECT 7 UNION ALL SELECT 8 UNION ALL SELECT 9)";
 var seq=$"(SELECT a.i+b.i*10+c.i*100+d.i*1000 AS n FROM {digits} a CROSS JOIN {digits} b CROSS JOIN {digits} c CROSS JOIN {digits} d) digits";
 for(int i=0;i<100;i++){
  await db.Database.ExecuteSqlRawAsync($"INSERT INTO Users ({cols}) SELECT {vals} FROM Users u CROSS JOIN {seq} WHERE u.Id=@student",new MySqlConnector.MySqlParameter("@base",20000000+i*10000),new MySqlConnector.MySqlParameter("@student",users[2].Id));
  if(i%10==0)Console.WriteLine(i);
 }
 Console.WriteLine(await db.Users.CountAsync());
}
