-- Seminary Portal: academics. Semesters, courses with credit hours and faculty, enrollment of seminarians in courses with their grade, and the transcript releases to the sponsor.
-- URD sections 5.5, 7.7; Fields and Pages section 5. No GPA, no marks: a grade from the seminary's scale, or Pass/Fail, or Incomplete / Withdrawn. Depends on 612 to 616.
-- Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b.
--
-- Codes
--   Semester.Term        1 Fall, 2 January Term, 3 Spring, 4 Summer. Status 1 Open, 2 Grading, 3 Locked (grades can no longer change; credits are totalled).
--   Course.GradingMode   1 Grade Scale, 2 Pass/Fail.
--   CourseEnrollment     PassFail 1 Pass, 2 Fail; SpecialGrade 1 Incomplete, 2 Withdrawn. At most one of GradeScaleId, PassFail, SpecialGrade is set.
--                        CreditsEarned is set when the semester is locked (only locked results appear on the transcript).

IF OBJECT_ID(N'Seminary.Semester', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Semester
    (
        Id             int          IDENTITY (1, 1) NOT NULL,
        SeminaryId     int          NOT NULL,
        AcademicYearId int          NOT NULL,
        Term           tinyint      NOT NULL,
        StartDate      date         NULL,
        EndDate        date         NULL,
        Status         tinyint      NOT NULL CONSTRAINT DF_Semester_Status DEFAULT (1),
        LockedBy       int          NULL,
        LockedAt       datetime2(3) NULL,
        CreatedBy      int          NULL,
        CreatedAt      datetime2(3) NOT NULL CONSTRAINT DF_Semester_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int          NULL,
        UpdatedAt      datetime2(3) NULL,
        CONSTRAINT PK_Semester PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Semester_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Semester_AcademicYear FOREIGN KEY (AcademicYearId) REFERENCES Seminary.AcademicYear (Id),
        CONSTRAINT CK_Semester_Term CHECK (Term BETWEEN 1 AND 4),
        CONSTRAINT CK_Semester_Status CHECK (Status BETWEEN 1 AND 3 AND (Status <> 3 OR LockedAt IS NOT NULL)),
        CONSTRAINT CK_Semester_Dates CHECK (EndDate IS NULL OR StartDate IS NULL OR EndDate >= StartDate)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Semester') AND name = N'UX_Semester_Term')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Semester_Term ON Seminary.Semester (AcademicYearId, Term) INCLUDE (SeminaryId, Status);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Semester') AND name = N'IX_Semester_Seminary')
    CREATE NONCLUSTERED INDEX IX_Semester_Seminary ON Seminary.Semester (SeminaryId, AcademicYearId, Term, Id) INCLUDE (Status);
GO

IF OBJECT_ID(N'Seminary.Course', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.Course
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        SeminaryId     int           NOT NULL,
        SemesterId     int           NOT NULL,
        CourseCode     nvarchar(20)  NOT NULL,
        Title          nvarchar(200) NOT NULL,
        AreaId         int           NOT NULL,
        CreditHours    decimal(4,1)  NOT NULL,
        FacultyStaffId int           NULL,
        GradingMode    tinyint       NOT NULL CONSTRAINT DF_Course_GradingMode DEFAULT (1),
        IsActive       bit           NOT NULL CONSTRAINT DF_Course_IsActive DEFAULT (1),
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_Course_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_Course PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Course_Seminary FOREIGN KEY (SeminaryId) REFERENCES Seminary.Seminary (Id),
        CONSTRAINT FK_Course_Semester FOREIGN KEY (SemesterId) REFERENCES Seminary.Semester (Id),
        CONSTRAINT FK_Course_Area FOREIGN KEY (AreaId) REFERENCES Seminary.MasterValue (Id),
        CONSTRAINT FK_Course_Faculty FOREIGN KEY (FacultyStaffId) REFERENCES Seminary.Staff (Id),
        CONSTRAINT CK_Course_Credits CHECK (CreditHours >= 0),
        CONSTRAINT CK_Course_GradingMode CHECK (GradingMode IN (1, 2))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Course') AND name = N'UX_Course_Code')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Course_Code ON Seminary.Course (SemesterId, CourseCode);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.Course') AND name = N'IX_Course_Faculty')
    CREATE NONCLUSTERED INDEX IX_Course_Faculty ON Seminary.Course (FacultyStaffId, SemesterId, Id) INCLUDE (CourseCode, Title, CreditHours) WHERE FacultyStaffId IS NOT NULL;
GO

IF OBJECT_ID(N'Seminary.CourseEnrollment', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.CourseEnrollment
    (
        Id            int          IDENTITY (1, 1) NOT NULL,
        CourseId      int          NOT NULL,
        SeminarianId  int          NOT NULL,
        GradeScaleId  int          NULL,
        PassFail      tinyint      NULL,
        SpecialGrade  tinyint      NULL,
        CreditsEarned decimal(4,1) NULL,
        GradedBy      int          NULL,
        GradedAt      datetime2(3) NULL,
        CreatedBy     int          NULL,
        CreatedAt     datetime2(3) NOT NULL CONSTRAINT DF_CourseEnrollment_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int          NULL,
        UpdatedAt     datetime2(3) NULL,
        CONSTRAINT PK_CourseEnrollment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CourseEnrollment_Course FOREIGN KEY (CourseId) REFERENCES Seminary.Course (Id),
        CONSTRAINT FK_CourseEnrollment_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_CourseEnrollment_Grade FOREIGN KEY (GradeScaleId) REFERENCES Seminary.GradeScale (Id),
        CONSTRAINT CK_CourseEnrollment_PassFail CHECK (PassFail IS NULL OR PassFail IN (1, 2)),
        CONSTRAINT CK_CourseEnrollment_Special CHECK (SpecialGrade IS NULL OR SpecialGrade IN (1, 2)),
        CONSTRAINT CK_CourseEnrollment_OneGrade CHECK ((CASE WHEN GradeScaleId IS NULL THEN 0 ELSE 1 END
                                                     + CASE WHEN PassFail IS NULL THEN 0 ELSE 1 END
                                                     + CASE WHEN SpecialGrade IS NULL THEN 0 ELSE 1 END) <= 1),
        CONSTRAINT CK_CourseEnrollment_Credits CHECK (CreditsEarned IS NULL OR CreditsEarned >= 0)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.CourseEnrollment') AND name = N'UX_CourseEnrollment_Seminarian')
    CREATE UNIQUE NONCLUSTERED INDEX UX_CourseEnrollment_Seminarian ON Seminary.CourseEnrollment (CourseId, SeminarianId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.CourseEnrollment') AND name = N'IX_CourseEnrollment_Transcript')
    CREATE NONCLUSTERED INDEX IX_CourseEnrollment_Transcript ON Seminary.CourseEnrollment (SeminarianId, CourseId) INCLUDE (GradeScaleId, PassFail, SpecialGrade, CreditsEarned);
GO

IF OBJECT_ID(N'Seminary.TranscriptRelease', N'U') IS NULL
BEGIN
    CREATE TABLE Seminary.TranscriptRelease
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        SeminarianId   int           NOT NULL,
        AcademicYearId int           NULL,
        ReleasedBy     int           NOT NULL,
        ReleasedAt     datetime2(3)  NOT NULL CONSTRAINT DF_TranscriptRelease_ReleasedAt DEFAULT (SYSUTCDATETIME()),
        Note           nvarchar(500) NULL,
        CONSTRAINT PK_TranscriptRelease PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_TranscriptRelease_Seminarian FOREIGN KEY (SeminarianId) REFERENCES Seminary.Seminarian (Id),
        CONSTRAINT FK_TranscriptRelease_AcademicYear FOREIGN KEY (AcademicYearId) REFERENCES Seminary.AcademicYear (Id)
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.TranscriptRelease') AND name = N'IX_TranscriptRelease_Seminarian')
    CREATE NONCLUSTERED INDEX IX_TranscriptRelease_Seminarian ON Seminary.TranscriptRelease (SeminarianId, ReleasedAt DESC, Id DESC);
GO
