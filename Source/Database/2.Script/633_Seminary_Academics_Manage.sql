-- Seminary Portal, module 7 (Academics): semesters, courses, enrollment, grades, locking a semester (credits totalled) and transcripts with their release to the sponsor. URD sections
-- 5.5, 7.7; Fields and Pages section 5. No GPA and no marks: a grade from the seminary's scale, or Pass/Fail, or Incomplete / Withdrawn. Depends on 612 to 632 and on dbo.Diocese,
-- dbo.Congregation (read only). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema.
-- The caller's seminary (@SeminaryId) and account (@UserId, a Seminary.UserAccount id) come from the token; the API checks the menu right (feature 6) and, for semesters, courses,
-- enrollment and the lock, the Administration group (checked again here).
--
-- Two columns of script 619's tables are added here (guarded, so this works whether 619 was applied or not):
--   Seminary.Course.GradesSubmittedAt         when the teacher handed in the grades (NULL = not yet; cleared when a seminarian is enrolled later).
--   Seminary.CourseEnrollment.GradeComment    the teacher's comment on a grade (never on the transcript).
--
-- Who does what: an Admin with the Administration group sets up semesters and courses, enrolls seminarians and locks a semester; the course's Faculty member (FacultyStaffId) or an Admin
-- enters and submits its grades until the semester is locked; an Admin opens the transcripts and releases one to the sponsor (needs a signed consent form). A course is seen by an Admin
-- and by its Faculty member. CreditsEarned is set when the semester is locked: the course's credit hours for a passing grade (GradeScale.IsPassing) or Pass, otherwise 0; a missing grade
-- blocks the lock unless it is marked Incomplete (SpecialGrade 1).
--
-- Seminary.usp_Academics_Manage, @ActionId in order with no gap:
--   1 = lookups (One)            result 1 the caller (IsAdmin, CanAdminister), 2 the semesters, 3 the academic years, 4 the course areas, 5 the Faculty, 6 the active year levels, 7 the active
--                                 grade scale, 8 the seminarians in formation (Active or On Leave).
--   2 = courses (Two)            one page of the courses of @SemesterId the caller sees (search on code and title); sort Code (default), Title, Faculty with Id as tie-breaker; result 2
--                                 TotalCount.
--   3 = course (Three)           result 1 Result (1, -6 not found, -38 not the caller's course: only this result set); 2 the course with the caller's permissions; 3 the enrolled seminarians
--                                 and their grades.
--   4 = lock preview (Four)      the courses of @SemesterId with missing grades and how many.
--   5 = transcripts (Five)       one page of the seminarians (not on the Minor Seminary Pathway) with their credits, prerequisites and last release (Admin only; otherwise empty); sort Name
--                                 (default), Credits, LastRelease with Id as tie-breaker; result 2 TotalCount.
--   6 = transcript (Six)         result 1 Result (1, -6, -21 not an Admin); 2 the header, 3 the locked results by semester, 4 the releases.
--   7 = add semester (Seven)     @AcademicYearId, @Term, @StartDate, @EndDate. Returns Result: the new id, -1 the term is already set up, -6 the academic year is not of the seminary,
--                                 -32 not an Admin with Administration.
--   8 = save course (Eight)      @Id (0 adds), @SemesterId, @Code, @Name (title), @AreaId, @CreditHours, @GradingMode, @StaffId (Faculty). Returns Result: the course id, -1 the code is
--                                 already in the semester, -6, -32, -33 the semester is locked.
--   9 = enroll (Nine)            @Id the course, @YearLevelId (everyone in formation of that year level) or @SeminarianIdsJson. Returns Result: the number enrolled, -6, -32, -33, -39
--                                 everyone chosen is already enrolled.
--   10 = remove (Ten)            @Id the course, @SeminarianId. Returns Result: 1, -6, -32, -33.
--   11 = save grades (Eleven)    @Id the course, @GradesJson [{"SeminarianId":1,"GradeScaleId":2,"PassFail":null,"SpecialGrade":null,"Comment":".."}], @Submit. Returns Result: 1, -6,
--                                 -33, -35 a grade is missing (submit), -36 a grade does not fit the course's grading mode or scale, -38 not the caller's course.
--   12 = lock (Twelve)           @SemesterId, @MarkIncomplete. Returns Result: 1, -6, -32, -33 already locked, -35 grades are missing and not marked Incomplete.
--   13 = release (Thirteen)      @SeminarianId, @AcademicYearId (optional), @Note. Returns Result: 1, -6, -21, -37 the consent form is not signed.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: IX_Semester_Seminary, UX_Semester_Term, UX_Course_Code, IX_Course_Faculty, UX_CourseEnrollment_Seminarian, IX_CourseEnrollment_Transcript,
-- IX_TranscriptRelease_Seminarian, IX_Seminarian_List, IX_MasterValue_Order, IX_YearLevel_Order.

IF COL_LENGTH(N'Seminary.Course', N'GradesSubmittedAt') IS NULL
    ALTER TABLE Seminary.Course ADD GradesSubmittedAt datetime2(3) NULL;
GO
IF COL_LENGTH(N'Seminary.CourseEnrollment', N'GradeComment') IS NULL
    ALTER TABLE Seminary.CourseEnrollment ADD GradeComment nvarchar(500) NULL;
GO

CREATE OR ALTER PROCEDURE Seminary.usp_Academics_Manage
    @ActionId          int,
    @UserId            int            = NULL,
    @SeminaryId        int            = NULL,
    @Id                int            = NULL,
    @SemesterId        int            = NULL,
    @AcademicYearId    int            = NULL,
    @Term              tinyint        = NULL,
    @StartDate         date           = NULL,
    @EndDate           date           = NULL,
    @Code              nvarchar(20)   = NULL,
    @Name              nvarchar(200)  = NULL,
    @AreaId            int            = NULL,
    @CreditHours       decimal(4,1)   = NULL,
    @GradingMode       tinyint        = NULL,
    @StaffId           int            = NULL,
    @YearLevelId       int            = NULL,
    @SeminarianId      int            = NULL,
    @SeminarianIdsJson nvarchar(max)  = NULL,
    @GradesJson        nvarchar(max)  = NULL,
    @Submit            bit            = 0,
    @MarkIncomplete    bit            = 0,
    @Note              nvarchar(500)  = NULL,
    @PageNumber        int            = 1,
    @PageSize          int            = 20,
    @Search            nvarchar(100)  = NULL,
    @SortBy            nvarchar(50)   = NULL,
    @SortDescending    bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @CallerStaffId int, @IsAdmin bit = 0, @CanAdminister bit = 0;
    SELECT TOP (1) @CallerStaffId = s.Id, @IsAdmin = s.IsAdmin, @CanAdminister = CASE WHEN s.IsAdmin = 1 THEN s.HasAdministration ELSE 0 END
    FROM Seminary.Staff AS s
    WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today);

    DECLARE @PhilosophyNeed decimal(5,1) = 30, @TheologyNeed decimal(5,1) = 12;
    SELECT @PhilosophyNeed = st.PhilosophyCreditMinimum, @TheologyNeed = st.TheologyCreditMinimum FROM Seminary.Setting AS st WHERE st.SeminaryId = @SeminaryId;

    IF @ActionId IN (7, 8, 9, 10, 12) AND @CanAdminister = 0
    BEGIN
        SELECT -32 AS Result;
        RETURN;
    END

    -- the course of actions 3, 9, 10 and 11
    DECLARE @CSemesterId int, @CSemesterStatus tinyint, @CFaculty int, @CMode tinyint, @CCode nvarchar(20), @CMine bit = 0;
    IF @ActionId IN (3, 9, 10, 11)
    BEGIN
        SELECT @CSemesterId = c.SemesterId, @CSemesterStatus = sm.Status, @CFaculty = c.FacultyStaffId, @CMode = c.GradingMode, @CCode = c.CourseCode,
               @CMine = CASE WHEN @IsAdmin = 1 OR c.FacultyStaffId = @CallerStaffId THEN 1 ELSE 0 END
        FROM Seminary.Course AS c
        JOIN Seminary.Semester AS sm ON sm.Id = c.SemesterId
        WHERE c.Id = @Id AND c.SeminaryId = @SeminaryId AND c.IsActive = 1 AND @CallerStaffId IS NOT NULL;

        IF @CSemesterId IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @ActionId IN (3, 11) AND @CMine = 0
        BEGIN
            SELECT -38 AS Result;
            RETURN;
        END

        IF @ActionId IN (9, 10, 11) AND @CSemesterStatus = 3
        BEGIN
            SELECT -33 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- lookups
    BEGIN
        SELECT @IsAdmin AS IsAdmin, @CanAdminister AS CanAdminister;

        SELECT sm.Id, sm.AcademicYearId, ay.Name AS AcademicYear, sm.Term, sm.StartDate, sm.EndDate, sm.Status, sm.LockedAt
        FROM Seminary.Semester AS sm JOIN Seminary.AcademicYear AS ay ON ay.Id = sm.AcademicYearId
        WHERE sm.SeminaryId = @SeminaryId AND @CallerStaffId IS NOT NULL
        ORDER BY ay.StartDate DESC, sm.Term DESC, sm.Id DESC;

        SELECT ay.Id, ay.Name, ay.IsCurrent FROM Seminary.AcademicYear AS ay WHERE ay.SeminaryId = @SeminaryId ORDER BY ay.StartDate DESC, ay.Id DESC;

        SELECT a.Id, a.Value AS Name, a.CreditCategory FROM Seminary.MasterValue AS a WHERE a.SeminaryId = @SeminaryId AND a.MasterType = 1 AND a.IsActive = 1 ORDER BY a.SortOrder, a.Id;

        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name
        FROM Seminary.Staff AS s JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.IsFaculty = 1 AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;

        SELECT y.Id, y.Name, y.StageId FROM Seminary.YearLevel AS y WHERE y.SeminaryId = @SeminaryId AND y.IsActive = 1 ORDER BY y.SortOrder, y.Id;

        SELECT g.Id, g.Grade AS Name, g.Description, g.IsPassing FROM Seminary.GradeScale AS g WHERE g.SeminaryId = @SeminaryId AND g.IsActive = 1 ORDER BY g.SortOrder, g.Id;

        SELECT m.Id, LTRIM(m.FirstName + N' ' + m.LastName) AS Name, m.CurrentStageId AS StageId, m.CurrentYearLevelId AS YearLevelId
        FROM Seminary.Seminarian AS m
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status IN (1, 2) AND @CanAdminister = 1
        ORDER BY m.LastName, m.FirstName, m.Id;
    END
    ELSE IF @ActionId = 2   -- courses
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Courses TABLE (Id int PRIMARY KEY, SemesterId int, CourseCode nvarchar(20), Title nvarchar(200), AreaId int, AreaName nvarchar(150), CreditHours decimal(4,1),
                                GradingMode tinyint, FacultyStaffId int, FacultyName nvarchar(201), Submitted bit, SemesterStatus tinyint);

        INSERT INTO @Courses
        SELECT c.Id, c.SemesterId, c.CourseCode, c.Title, c.AreaId, a.Value, c.CreditHours, c.GradingMode, c.FacultyStaffId, LTRIM(fu.FirstName + N' ' + ISNULL(fu.LastName, N'')),
               CAST(CASE WHEN c.GradesSubmittedAt IS NULL THEN 0 ELSE 1 END AS bit), sm.Status
        FROM Seminary.Course AS c
        JOIN Seminary.Semester AS sm ON sm.Id = c.SemesterId
        JOIN Seminary.MasterValue AS a ON a.Id = c.AreaId
        LEFT JOIN Seminary.Staff AS fs ON fs.Id = c.FacultyStaffId
        LEFT JOIN Seminary.UserAccount AS fu ON fu.Id = fs.UserId
        WHERE c.SeminaryId = @SeminaryId AND c.SemesterId = @SemesterId AND c.IsActive = 1 AND @CallerStaffId IS NOT NULL
          AND (@IsAdmin = 1 OR c.FacultyStaffId = @CallerStaffId)
          AND (@Like IS NULL OR c.CourseCode LIKE @Like OR c.Title LIKE @Like);

        SELECT r.Id, r.SemesterId, r.CourseCode, r.Title, r.AreaId, r.AreaName, r.CreditHours, r.GradingMode, r.FacultyStaffId, r.FacultyName,
               (SELECT COUNT(*) FROM Seminary.CourseEnrollment AS ce WHERE ce.CourseId = r.Id) AS Enrolled,
               (SELECT COUNT(*) FROM Seminary.CourseEnrollment AS ce WHERE ce.CourseId = r.Id AND (ce.GradeScaleId IS NOT NULL OR ce.PassFail IS NOT NULL OR ce.SpecialGrade IS NOT NULL)) AS GradesEntered,
               r.Submitted, r.SemesterStatus
        FROM @Courses AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Title' THEN r.Title END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Title' THEN r.Title END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Faculty' THEN r.FacultyName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Faculty' THEN r.FacultyName END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Code') NOT IN (N'Title', N'Faculty') THEN r.CourseCode END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Code') NOT IN (N'Title', N'Faculty') THEN r.CourseCode END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Courses;
    END
    ELSE IF @ActionId = 3   -- course
    BEGIN
        SELECT 1 AS Result;

        SELECT c.Id, c.SemesterId, ay.Name AS AcademicYear, sm.Term, sm.Status AS SemesterStatus, c.CourseCode, c.Title, c.AreaId, a.Value AS AreaName, c.CreditHours, c.GradingMode,
               c.FacultyStaffId, LTRIM(fu.FirstName + N' ' + ISNULL(fu.LastName, N'')) AS FacultyName, c.GradesSubmittedAt,
               CAST(CASE WHEN sm.Status <> 3 THEN 1 ELSE 0 END AS bit) AS CanEdit, @CanAdminister AS CanAdminister
        FROM Seminary.Course AS c
        JOIN Seminary.Semester AS sm ON sm.Id = c.SemesterId
        JOIN Seminary.AcademicYear AS ay ON ay.Id = sm.AcademicYearId
        JOIN Seminary.MasterValue AS a ON a.Id = c.AreaId
        LEFT JOIN Seminary.Staff AS fs ON fs.Id = c.FacultyStaffId
        LEFT JOIN Seminary.UserAccount AS fu ON fu.Id = fs.UserId
        WHERE c.Id = @Id;

        SELECT ce.SeminarianId, LTRIM(m.FirstName + N' ' + m.LastName) AS Name, y.Name AS YearLevel, ce.GradeScaleId, g.Grade, ce.PassFail, ce.SpecialGrade, ce.GradeComment AS Comment,
               ce.CreditsEarned, ce.GradedAt
        FROM Seminary.CourseEnrollment AS ce
        JOIN Seminary.Seminarian AS m ON m.Id = ce.SeminarianId
        LEFT JOIN Seminary.YearLevel AS y ON y.Id = m.CurrentYearLevelId
        LEFT JOIN Seminary.GradeScale AS g ON g.Id = ce.GradeScaleId
        WHERE ce.CourseId = @Id
        ORDER BY m.LastName, m.FirstName, m.Id;
    END
    ELSE IF @ActionId = 4   -- lock preview
    BEGIN
        SELECT c.Id, c.CourseCode, c.Title, COUNT(*) AS Missing
        FROM Seminary.Course AS c
        JOIN Seminary.CourseEnrollment AS ce ON ce.CourseId = c.Id
        WHERE c.SeminaryId = @SeminaryId AND c.SemesterId = @SemesterId AND c.IsActive = 1 AND @CallerStaffId IS NOT NULL
          AND ce.GradeScaleId IS NULL AND ce.PassFail IS NULL AND ce.SpecialGrade IS NULL
        GROUP BY c.Id, c.CourseCode, c.Title
        ORDER BY c.CourseCode, c.Id;
    END
    ELSE IF @ActionId = 5   -- transcripts
    BEGIN
        DECLARE @TLike nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @People TABLE (Id int PRIMARY KEY, Name nvarchar(201), StageName nvarchar(60), YearLevel nvarchar(60), Status tinyint, Philosophy decimal(6,1), Theology decimal(6,1),
                               Credits decimal(7,1), LastReleasedAt datetime2(3));

        INSERT INTO @People
        SELECT m.Id, LTRIM(m.FirstName + N' ' + m.LastName), st.Name, y.Name, m.Status, ISNULL(cr.Philosophy, 0), ISNULL(cr.Theology, 0), ISNULL(cr.Total, 0), tr.ReleasedAt
        FROM Seminary.Seminarian AS m
        LEFT JOIN Seminary.Stage AS st ON st.Id = m.CurrentStageId
        LEFT JOIN Seminary.YearLevel AS y ON y.Id = m.CurrentYearLevelId
        OUTER APPLY (SELECT SUM(CASE WHEN a.CreditCategory = 1 THEN ce.CreditsEarned END) AS Philosophy, SUM(CASE WHEN a.CreditCategory = 2 THEN ce.CreditsEarned END) AS Theology,
                            SUM(ce.CreditsEarned) AS Total
                     FROM Seminary.CourseEnrollment AS ce JOIN Seminary.Course AS c ON c.Id = ce.CourseId JOIN Seminary.MasterValue AS a ON a.Id = c.AreaId
                     WHERE ce.SeminarianId = m.Id AND ce.CreditsEarned IS NOT NULL) AS cr
        OUTER APPLY (SELECT TOP (1) x.ReleasedAt FROM Seminary.TranscriptRelease AS x WHERE x.SeminarianId = m.Id ORDER BY x.ReleasedAt DESC, x.Id DESC) AS tr
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND ISNULL(m.CurrentStageId, 0) <> 5 AND @IsAdmin = 1
          AND (@TLike IS NULL OR m.FirstName LIKE @TLike OR m.LastName LIKE @TLike OR m.SeminarianNumber LIKE @TLike);

        SELECT p.Id AS SeminarianId, p.Name, p.StageName, p.YearLevel, p.Status, p.Credits AS TotalCredits, p.Philosophy AS PhilosophyCredits, p.Theology AS TheologyCredits,
               CAST(CASE WHEN p.Philosophy >= @PhilosophyNeed AND p.Theology >= @TheologyNeed THEN 1 ELSE 0 END AS bit) AS PrerequisitesMet, p.LastReleasedAt
        FROM @People AS p
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Credits' THEN p.Credits END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Credits' THEN p.Credits END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'LastRelease' THEN p.LastReleasedAt END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'LastRelease' THEN p.LastReleasedAt END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'Credits', N'LastRelease') THEN p.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'Credits', N'LastRelease') THEN p.Name END DESC,
            p.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @People;
    END
    ELSE IF @ActionId = 6   -- transcript
    BEGIN
        IF @IsAdmin = 0
        BEGIN
            SELECT -21 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Seminary.Seminarian AS m WHERE m.Id = @SeminarianId AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        SELECT 1 AS Result;

        DECLARE @Phil decimal(6,1), @Theo decimal(6,1), @Total decimal(7,1);
        SELECT @Phil = ISNULL(SUM(CASE WHEN a.CreditCategory = 1 THEN ce.CreditsEarned END), 0), @Theo = ISNULL(SUM(CASE WHEN a.CreditCategory = 2 THEN ce.CreditsEarned END), 0),
               @Total = ISNULL(SUM(ce.CreditsEarned), 0)
        FROM Seminary.CourseEnrollment AS ce JOIN Seminary.Course AS c ON c.Id = ce.CourseId JOIN Seminary.MasterValue AS a ON a.Id = c.AreaId
        WHERE ce.SeminarianId = @SeminarianId AND ce.CreditsEarned IS NOT NULL;

        SELECT m.Id AS SeminarianId, LTRIM(m.FirstName + N' ' + m.LastName) AS Name, m.SeminarianNumber, m.DateOfBirth, sy.Name AS SeminaryName, ISNULL(d.Name, cg.Name) AS SponsorName,
               st.Name AS StageName, y.Name AS YearLevel, m.ConsentStatus, @Phil AS PhilosophyCredits, @PhilosophyNeed AS PhilosophyNeeded, @Theo AS TheologyCredits,
               @TheologyNeed AS TheologyNeeded, @Total AS TotalCredits
        FROM Seminary.Seminarian AS m
        JOIN Seminary.Seminary AS sy ON sy.Id = m.SeminaryId
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = m.SponsorCongregationId
        LEFT JOIN Seminary.Stage AS st ON st.Id = m.CurrentStageId
        LEFT JOIN Seminary.YearLevel AS y ON y.Id = m.CurrentYearLevelId
        WHERE m.Id = @SeminarianId;

        SELECT sm.Id AS SemesterId, ay.Name AS AcademicYear, sm.Term, c.CourseCode, c.Title, a.Value AS AreaName, a.CreditCategory, c.CreditHours, ce.CreditsEarned, g.Grade, ce.PassFail,
               ce.SpecialGrade
        FROM Seminary.CourseEnrollment AS ce
        JOIN Seminary.Course AS c ON c.Id = ce.CourseId
        JOIN Seminary.Semester AS sm ON sm.Id = c.SemesterId
        JOIN Seminary.AcademicYear AS ay ON ay.Id = sm.AcademicYearId
        JOIN Seminary.MasterValue AS a ON a.Id = c.AreaId
        LEFT JOIN Seminary.GradeScale AS g ON g.Id = ce.GradeScaleId
        WHERE ce.SeminarianId = @SeminarianId AND sm.Status = 3
        ORDER BY ay.StartDate, sm.Term, c.CourseCode, c.Id;

        SELECT tr.ReleasedAt, ay.Name AS AcademicYear, LTRIM(ISNULL(ua.FirstName, N'') + N' ' + ISNULL(ua.LastName, N'')) AS ReleasedBy, tr.Note
        FROM Seminary.TranscriptRelease AS tr
        LEFT JOIN Seminary.AcademicYear AS ay ON ay.Id = tr.AcademicYearId
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = tr.ReleasedBy
        WHERE tr.SeminarianId = @SeminarianId
        ORDER BY tr.ReleasedAt DESC, tr.Id DESC;
    END
    ELSE IF @ActionId = 7   -- add semester
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.AcademicYear AS ay WHERE ay.Id = @AcademicYearId AND ay.SeminaryId = @SeminaryId)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.Semester AS sm WHERE sm.AcademicYearId = @AcademicYearId AND sm.Term = @Term)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        DECLARE @SemesterNew int;
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Seminary.Semester (SeminaryId, AcademicYearId, Term, StartDate, EndDate, CreatedBy) VALUES (@SeminaryId, @AcademicYearId, @Term, @StartDate, @EndDate, @UserId);
            SET @SemesterNew = SCOPE_IDENTITY();

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            SELECT @SeminaryId, @UserId, 1, N'Academics', 11, @SemesterNew, 1,
                   N'Semester set up: ' + CASE @Term WHEN 1 THEN N'Fall' WHEN 2 THEN N'January Term' WHEN 3 THEN N'Spring' ELSE N'Summer' END + N' ' + ay.Name + N'.'
            FROM Seminary.AcademicYear AS ay WHERE ay.Id = @AcademicYearId;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @SemesterNew AS Result;
    END
    ELSE IF @ActionId = 8   -- save course
    BEGIN
        DECLARE @SStatus tinyint = (SELECT sm.Status FROM Seminary.Semester AS sm WHERE sm.Id = @SemesterId AND sm.SeminaryId = @SeminaryId);

        IF @SStatus IS NULL
           OR NOT EXISTS (SELECT 1 FROM Seminary.MasterValue AS a WHERE a.Id = @AreaId AND a.SeminaryId = @SeminaryId AND a.MasterType = 1 AND a.IsActive = 1)
           OR (@StaffId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Seminary.Staff AS s WHERE s.Id = @StaffId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsFaculty = 1))
           OR (ISNULL(@Id, 0) > 0 AND NOT EXISTS (SELECT 1 FROM Seminary.Course AS c WHERE c.Id = @Id AND c.SeminaryId = @SeminaryId AND c.SemesterId = @SemesterId AND c.IsActive = 1))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @SStatus = 3
        BEGIN
            SELECT -33 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.Course AS c WHERE c.SemesterId = @SemesterId AND c.CourseCode = LTRIM(RTRIM(@Code)) AND c.Id <> ISNULL(@Id, 0))
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        DECLARE @CourseId int = NULLIF(@Id, 0);
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @CourseId IS NULL
            BEGIN
                INSERT INTO Seminary.Course (SeminaryId, SemesterId, CourseCode, Title, AreaId, CreditHours, FacultyStaffId, GradingMode, CreatedBy)
                VALUES (@SeminaryId, @SemesterId, LTRIM(RTRIM(@Code)), LTRIM(RTRIM(@Name)), @AreaId, @CreditHours, @StaffId, @GradingMode, @UserId);
                SET @CourseId = SCOPE_IDENTITY();
            END
            ELSE
                UPDATE Seminary.Course
                SET CourseCode = LTRIM(RTRIM(@Code)), Title = LTRIM(RTRIM(@Name)), AreaId = @AreaId, CreditHours = @CreditHours, FacultyStaffId = @StaffId,
                    GradingMode = CASE WHEN EXISTS (SELECT 1 FROM Seminary.CourseEnrollment AS ce WHERE ce.CourseId = @CourseId AND (ce.GradeScaleId IS NOT NULL OR ce.PassFail IS NOT NULL))
                                       THEN GradingMode ELSE @GradingMode END,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @CourseId;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Academics', 10, @CourseId, CASE WHEN NULLIF(@Id, 0) IS NULL THEN 1 ELSE 2 END,
                    LEFT(N'Course ' + LTRIM(RTRIM(@Code)) + CASE WHEN NULLIF(@Id, 0) IS NULL THEN N' added.' ELSE N' details changed.' END, 1000));

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @CourseId AS Result;
    END
    ELSE IF @ActionId = 9   -- enroll
    BEGIN
        DECLARE @Enroll TABLE (SeminarianId int PRIMARY KEY);
        INSERT INTO @Enroll (SeminarianId)
        SELECT m.Id
        FROM Seminary.Seminarian AS m
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status IN (1, 2)
          AND ((@YearLevelId IS NOT NULL AND m.CurrentYearLevelId = @YearLevelId)
               OR (@YearLevelId IS NULL AND m.Id IN (SELECT CAST(j.value AS int) FROM OPENJSON(@SeminarianIdsJson) AS j)))
          AND NOT EXISTS (SELECT 1 FROM Seminary.CourseEnrollment AS ce WHERE ce.CourseId = @Id AND ce.SeminarianId = m.Id);

        IF NOT EXISTS (SELECT 1 FROM @Enroll)
        BEGIN
            SELECT -39 AS Result;
            RETURN;
        END

        DECLARE @Added int = (SELECT COUNT(*) FROM @Enroll);
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Seminary.CourseEnrollment (CourseId, SeminarianId, CreatedBy) SELECT @Id, e.SeminarianId, @UserId FROM @Enroll AS e;
            UPDATE Seminary.Course SET GradesSubmittedAt = NULL, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Academics', 10, @Id, 2, N'Course ' + @CCode + N': ' + CAST(@Added AS nvarchar(10)) + N' seminarian(s) enrolled.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @Added AS Result;
    END
    ELSE IF @ActionId = 10  -- remove an enrollment
    BEGIN
        DECLARE @Removed nvarchar(201);
        SELECT @Removed = LTRIM(m.FirstName + N' ' + m.LastName)
        FROM Seminary.CourseEnrollment AS ce JOIN Seminary.Seminarian AS m ON m.Id = ce.SeminarianId
        WHERE ce.CourseId = @Id AND ce.SeminarianId = @SeminarianId;

        IF @Removed IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE FROM Seminary.CourseEnrollment WHERE CourseId = @Id AND SeminarianId = @SeminarianId;
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Academics', 10, @Id, 3, N'Course ' + @CCode + N': ' + @Removed + N' removed.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 11  -- save grades
    BEGIN
        DECLARE @Grades TABLE (SeminarianId int PRIMARY KEY, GradeScaleId int, PassFail tinyint, SpecialGrade tinyint, Comment nvarchar(500), Valid bit);
        INSERT INTO @Grades (SeminarianId, GradeScaleId, PassFail, SpecialGrade, Comment, Valid)
        SELECT x.SeminarianId, x.GradeScaleId, x.PassFail, x.SpecialGrade, NULLIF(LTRIM(RTRIM(x.Comment)), N''),
               CASE WHEN (CASE WHEN x.GradeScaleId IS NULL THEN 0 ELSE 1 END + CASE WHEN x.PassFail IS NULL THEN 0 ELSE 1 END + CASE WHEN x.SpecialGrade IS NULL THEN 0 ELSE 1 END) > 1 THEN 0
                    WHEN x.SpecialGrade IS NOT NULL THEN CASE WHEN x.SpecialGrade IN (1, 2) THEN 1 ELSE 0 END
                    WHEN x.PassFail IS NOT NULL THEN CASE WHEN @CMode = 2 AND x.PassFail IN (1, 2) THEN 1 ELSE 0 END
                    WHEN x.GradeScaleId IS NOT NULL THEN CASE WHEN @CMode = 1 AND EXISTS (SELECT 1 FROM Seminary.GradeScale AS g WHERE g.Id = x.GradeScaleId AND g.SeminaryId = @SeminaryId AND g.IsActive = 1)
                                                         THEN 1 ELSE 0 END
                    ELSE 1 END
        FROM (SELECT j.SeminarianId, MAX(j.GradeScaleId) AS GradeScaleId, MAX(j.PassFail) AS PassFail, MAX(j.SpecialGrade) AS SpecialGrade, MAX(j.Comment) AS Comment
              FROM OPENJSON(@GradesJson) WITH (SeminarianId int '$.SeminarianId', GradeScaleId int '$.GradeScaleId', PassFail tinyint '$.PassFail', SpecialGrade tinyint '$.SpecialGrade',
                                               Comment nvarchar(500) '$.Comment') AS j
              GROUP BY j.SeminarianId) AS x
        WHERE EXISTS (SELECT 1 FROM Seminary.CourseEnrollment AS ce WHERE ce.CourseId = @Id AND ce.SeminarianId = x.SeminarianId);

        IF EXISTS (SELECT 1 FROM @Grades WHERE Valid = 0)
        BEGIN
            SELECT -36 AS Result;
            RETURN;
        END

        IF @Submit = 1 AND EXISTS (SELECT 1 FROM Seminary.CourseEnrollment AS ce
                                   LEFT JOIN @Grades AS g ON g.SeminarianId = ce.SeminarianId
                                   WHERE ce.CourseId = @Id
                                     AND COALESCE(CAST(g.GradeScaleId AS bit), CAST(g.PassFail AS bit), CAST(g.SpecialGrade AS bit),
                                                  CASE WHEN g.SeminarianId IS NULL AND (ce.GradeScaleId IS NOT NULL OR ce.PassFail IS NOT NULL OR ce.SpecialGrade IS NOT NULL) THEN 1 END) IS NULL)
        BEGIN
            SELECT -35 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE ce
            SET GradeScaleId = g.GradeScaleId, PassFail = g.PassFail, SpecialGrade = g.SpecialGrade, GradeComment = g.Comment,
                GradedBy = CASE WHEN ISNULL(ce.GradeScaleId, 0) <> ISNULL(g.GradeScaleId, 0) OR ISNULL(ce.PassFail, 0) <> ISNULL(g.PassFail, 0) OR ISNULL(ce.SpecialGrade, 0) <> ISNULL(g.SpecialGrade, 0)
                                THEN @UserId ELSE ce.GradedBy END,
                GradedAt = CASE WHEN ISNULL(ce.GradeScaleId, 0) <> ISNULL(g.GradeScaleId, 0) OR ISNULL(ce.PassFail, 0) <> ISNULL(g.PassFail, 0) OR ISNULL(ce.SpecialGrade, 0) <> ISNULL(g.SpecialGrade, 0)
                                THEN SYSUTCDATETIME() ELSE ce.GradedAt END,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.CourseEnrollment AS ce JOIN @Grades AS g ON g.SeminarianId = ce.SeminarianId
            WHERE ce.CourseId = @Id;

            UPDATE Seminary.Course SET GradesSubmittedAt = CASE WHEN @Submit = 1 THEN SYSUTCDATETIME() ELSE GradesSubmittedAt END, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE Seminary.Semester SET Status = 2, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @CSemesterId AND Status = 1;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Academics', 10, @Id, 2,
                    N'Course ' + @CCode + CASE WHEN @Submit = 1 THEN N': grades submitted.'
                                               ELSE N': ' + CAST((SELECT COUNT(*) FROM @Grades WHERE GradeScaleId IS NOT NULL OR PassFail IS NOT NULL OR SpecialGrade IS NOT NULL) AS nvarchar(10))
                                                    + N' grade(s) saved.' END);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 12  -- lock a semester
    BEGIN
        DECLARE @LStatus tinyint, @LName nvarchar(60);
        SELECT @LStatus = sm.Status, @LName = CASE sm.Term WHEN 1 THEN N'Fall' WHEN 2 THEN N'January Term' WHEN 3 THEN N'Spring' ELSE N'Summer' END + N' ' + ay.Name
        FROM Seminary.Semester AS sm JOIN Seminary.AcademicYear AS ay ON ay.Id = sm.AcademicYearId
        WHERE sm.Id = @SemesterId AND sm.SeminaryId = @SeminaryId;

        IF @LStatus IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @LStatus = 3
        BEGIN
            SELECT -33 AS Result;
            RETURN;
        END

        DECLARE @Missing int;
        SELECT @Missing = COUNT(*)
        FROM Seminary.CourseEnrollment AS ce JOIN Seminary.Course AS c ON c.Id = ce.CourseId
        WHERE c.SemesterId = @SemesterId AND c.IsActive = 1 AND ce.GradeScaleId IS NULL AND ce.PassFail IS NULL AND ce.SpecialGrade IS NULL;

        IF @Missing > 0 AND ISNULL(@MarkIncomplete, 0) = 0
        BEGIN
            SELECT -35 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE ce SET SpecialGrade = 1, GradedBy = @UserId, GradedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.CourseEnrollment AS ce JOIN Seminary.Course AS c ON c.Id = ce.CourseId
            WHERE c.SemesterId = @SemesterId AND c.IsActive = 1 AND ce.GradeScaleId IS NULL AND ce.PassFail IS NULL AND ce.SpecialGrade IS NULL;

            UPDATE ce
            SET CreditsEarned = CASE WHEN ce.PassFail = 1 OR g.IsPassing = 1 THEN c.CreditHours ELSE 0 END, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.CourseEnrollment AS ce
            JOIN Seminary.Course AS c ON c.Id = ce.CourseId
            LEFT JOIN Seminary.GradeScale AS g ON g.Id = ce.GradeScaleId
            WHERE c.SemesterId = @SemesterId AND c.IsActive = 1;

            UPDATE Seminary.Semester SET Status = 3, LockedBy = @UserId, LockedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @SemesterId;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Academics', 11, @SemesterId, 2,
                    N'Semester ' + @LName + N' locked' + CASE WHEN @Missing > 0 THEN N' with ' + CAST(@Missing AS nvarchar(10)) + N' incomplete grade(s)' ELSE N'' END + N'; credits totalled.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 13  -- release a transcript
    BEGIN
        IF @IsAdmin = 0
        BEGIN
            SELECT -21 AS Result;
            RETURN;
        END

        DECLARE @RWho nvarchar(201), @RConsent tinyint, @RUser int, @RSponsor nvarchar(200);
        SELECT @RWho = LTRIM(m.FirstName + N' ' + m.LastName), @RConsent = m.ConsentStatus, @RUser = m.UserId, @RSponsor = ISNULL(d.Name, cg.Name)
        FROM Seminary.Seminarian AS m
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = m.SponsorCongregationId
        WHERE m.Id = @SeminarianId AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0;

        IF @RWho IS NULL OR (@AcademicYearId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Seminary.AcademicYear AS ay WHERE ay.Id = @AcademicYearId AND ay.SeminaryId = @SeminaryId))
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @RConsent <> 1
        BEGIN
            SELECT -37 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Seminary.TranscriptRelease (SeminarianId, AcademicYearId, ReleasedBy, Note) VALUES (@SeminarianId, @AcademicYearId, @UserId, NULLIF(LTRIM(RTRIM(@Note)), N''));

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Academics', 2, @SeminarianId, 4, LEFT(N'Transcript of ' + @RWho + N' released to ' + ISNULL(@RSponsor, N'the sponsor') + N'.', 1000));

            IF @RUser IS NOT NULL
                INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                VALUES (@SeminaryId, @RUser, 4, N'Transcript Released', N'Your transcript was released to your sponsor.', 2, @SeminarianId);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
