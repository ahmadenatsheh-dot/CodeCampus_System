using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using webapi_new;
namespace CodeCampus.API.Migrations;

// Side tables maintained with transactional SQL. Existing academic rows keep their keys.
[DbContext(typeof(AppDbContext)),Migration("20261221093000_AcademicLedger")]
public sealed class AcademicLedger : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.Sql("""
        ALTER TABLE StudentAnswers ADD Revision int NOT NULL DEFAULT 0;
        CREATE TABLE ExamSections(ActivityId int NOT NULL,SectionId int NOT NULL,PRIMARY KEY(ActivityId,SectionId),
          FOREIGN KEY(ActivityId) REFERENCES Exams(Id) ON DELETE CASCADE, FOREIGN KEY(SectionId) REFERENCES Sections(Id),INDEX(SectionId,ActivityId));
        CREATE TABLE AssignmentSections(ActivityId int NOT NULL,SectionId int NOT NULL,PRIMARY KEY(ActivityId,SectionId),
          FOREIGN KEY(ActivityId) REFERENCES Assignments(Id) ON DELETE CASCADE, FOREIGN KEY(SectionId) REFERENCES Sections(Id),INDEX(SectionId,ActivityId));
        ALTER TABLE ExamAttempts ADD OriginSection int NULL, ADD FOREIGN KEY(OriginSection) REFERENCES Sections(Id);
        ALTER TABLE HomeworkSubmissions ADD OriginSection int NULL, ADD FOREIGN KEY(OriginSection) REFERENCES Sections(Id);
        CREATE TABLE TermControl (Id int PRIMARY KEY);
        INSERT INTO TermControl VALUES (1);
        CREATE TABLE TermPlans (TermId int PRIMARY KEY, Name varchar(100) NOT NULL, AcademicYear varchar(20) NOT NULL,
          State varchar(12) NOT NULL, FOREIGN KEY(TermId) REFERENCES Semesters(Id), INDEX(State));
        INSERT INTO TermPlans SELECT Id,CONCAT(YEAR(StartDate),' / ',Type),CAST(YEAR(StartDate) AS CHAR),IF(IsActive,'active','archived') FROM Semesters;
        ALTER TABLE Semesters ADD ActiveSlot tinyint GENERATED ALWAYS AS (IF(IsActive,1,NULL)) STORED,
          ADD UNIQUE INDEX OneActiveTerm(ActiveSlot), ADD INDEX TermStart(StartDate,EndDate);
        CREATE TABLE AcademicTrail (Id bigint AUTO_INCREMENT PRIMARY KEY, Subject varchar(24) NOT NULL, Target int NOT NULL,
          Action varchar(48) NOT NULL, Actor int NULL, OccurredAt datetime(6) NOT NULL, BeforeScore double NULL,
          AfterScore double NULL, Reason varchar(500), VersionId bigint NULL, INDEX(Subject,Target,Id));
        CREATE TABLE ExamVersions(Id bigint AUTO_INCREMENT PRIMARY KEY, ExamId int NOT NULL, Body longtext NOT NULL,
          CreatedAt datetime(6) NOT NULL, FOREIGN KEY(ExamId) REFERENCES Exams(Id), UNIQUE(ExamId));
        CREATE TABLE AttemptContext(AttemptId int PRIMARY KEY,VersionId bigint NOT NULL,SectionId int NOT NULL,LastSeen datetime(6) NOT NULL,
          FOREIGN KEY(AttemptId) REFERENCES ExamAttempts(Id), FOREIGN KEY(VersionId) REFERENCES ExamVersions(Id),
          FOREIGN KEY(SectionId) REFERENCES Sections(Id),INDEX(SectionId,AttemptId));
        CREATE TABLE RetiredActivity(Kind varchar(8) NOT NULL, Target int NOT NULL, PRIMARY KEY(Kind,Target));
        """);
    }
    protected override void Down(MigrationBuilder migration) =>
        throw new NotSupportedException("Restore the pre-upgrade backup to preserve academic history.");
}
