-- 704_JobPortal_Profile_Manage.sql
-- Job Portal, phase JP3 seeker profile (2026-12-04, .claude/phases/JobPortal/phase-3-seeker-profile/PHASE.md D3-1 to D3-6): My Profile.
--
--   JobPortal.fn_SeekerAccount(@AccountId)   (inline) one row (AccountId, IsAdult) when the account is current (JobPortal.fn_AccountCurrent, JP0) and a Job Seeker
--                                     (PortalRole 1); no row otherwise. Every seeker procedure (704, 705, 706) starts with it, so a direct call cannot bypass the
--                                     [SeekerAccess] filter of the API (D3-1).
--   JobPortal.fn_AccountBadge(@AccountId)    (inline) the Verified badges of a current account, computed live from our records (D3-3, JP-D14): Kind, SourceId, Label.
--                                     "Today" is the UTC date. The live and current conditions, from the scripts that own the tables:
--     1 Parishioner of {parish}   Parish.Member (064) of the account: the kind-2 account's own member (Id = SourceId), or the member row of the kind-1 user
--                                 (Member.UserId, UX_Member_UserId); live = IsDeleted 0, IsActive 1, IsArchived 0, in a parish not deleted. SourceId = Member.Id.
--     2 {role} at {parish}        dbo.ParishClergy (013, 613: RoleId 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor; the other clergy of a parish) of the user,
--                                 and dbo.Parish.PastorId (the parish priest, 613), shown with the name of role 6; the parish not deleted, the role not deleted. One
--                                 badge per parish (the parish priest first, then the lowest role id). SourceId = Parish.Id.
--     3 {role} of {place}         dbo.UserDetails.PrimaryRoleId of the user when it is a clergy, religious or staff role (dbo.Role, 004: 4 Bishop, 5 Vicar General,
--                                 6 Pastor, 7 Staff, 8 Religious Men, 9 Religious Women, 11 Associate Pastor, 12 Assistant Pastor, 35 Seminarian); the place is the
--                                 user's parish when it has one (not deleted), else its diocese (not deleted). SourceId = UserDetails.Id.
--     4 Member of {ministry}      Diocese.MinistryMember (089) of the user: IsDeleted 0, Status 1 Active (2 Inactive and 3 Exit are not), DateFrom today or earlier
--                                 and DateTo empty or today or later; Diocese.Ministry IsDeleted 0 and IsActive 1. One badge per ministry. SourceId = Ministry.Id.
--     5 Member of {congregation}  dbo.CongregationMember (471) of the user (UserId, a pastor) or of the user's dbo.ReligiousPerson (UX_ReligiousPerson_UserId, not
--                                 deleted): IsDeleted 0, MemberStatus 1 Active, 2 In Formation, 3 Retired, 4 Infirm or 5 Exclaustrated (6 Left The Congregation
--                                 and 7 Deceased are not); its dbo.CongregationPresence (460) IsDeleted 0 and Status 1 Active; dbo.Congregation IsDeleted 0 and
--                                 IsActive 1. One badge per congregation. SourceId = Congregation.Id.
--     6 Staff of {institution}    dbo.InstitutionStaff (622) of the user (UserId), of the account's live member rows (MemberId) or of the user's religious person
--                                 (ReligiousPersonId): IsDeleted 0, IsActive 1, DateFrom today or earlier, DateTo empty or today or later; dbo.Institution (620)
--                                 IsDeleted 0, IsActive 1, ClosedOn empty or after today (the rule of fn_PosterHiringUnit, 691). One badge per institution.
--                                 SourceId = Institution.Id.
--     7 User of {organization}    a kind-3 account (an organization user of optionccom_ed): JobPortal.Account.OrganizationName. SourceId = OrganizationId.
--   JobPortal.usp_Profile_Manage      My Profile. Every action starts with fn_SeekerAccount: not a current Job Seeker = -2 (the reads return empty result sets).
--
-- JobPortal.usp_Profile_Manage, @ActionId in ascending order with no gap. Not the default meanings of rule 0.25 (1 insert, 2 update, 3 delete, 4 get by id,
-- 5 list): there is one profile per account, created by the first save of any section, and each section is saved alone as a whole list (D3-5), so there is no
-- insert, delete or list of profiles; the "no gap" rule wins (recorded in backend-api-standards references/known-deviations.md, as usp_Employer_Manage):
--   1 (DefaultNumber.One)    get my profile: nine result sets, all empty when the account is not a current Job Seeker: (1) the account (FirstName, LastName, Email,
--                            DioceseName, VicariateName, ParishName, OrganizationName, IsAdult), (2) the summary (Headline, About; no row before the first save),
--                            (3) the experiences, (4) the education, (5) the certifications (months as 'yyyy-MM-dd' text), (6) the skills (Id, Name, IsActive) in
--                            the seeker's order, (7) the languages (Name, LevelId, LevelName), (8) the badges the function returns now with IsShown (no stored row =
--                            hidden), (9) the completeness items (Code, IsDone) in a fixed order: headline, about, experience, education, skills (at least 3),
--                            languages, resume, preferences (D3-6; computed here, never stored)
--   2 (DefaultNumber.Two)    the options of the profile form: the active skills (Id, Name by name), the education levels and the language levels (by SortOrder);
--                            empty for an account that is not a current Job Seeker
--   3 (DefaultNumber.Three)  save the summary: @Headline (up to 150), @About (up to 2,000); trimmed of tab, line feed, carriage return and space, empty = NULL
--   4 (DefaultNumber.Four)   save the experiences: @Items, a JSON array of at most 20 {Title, Organization, Location, StartMonth, EndMonth, Description}
--   5 (DefaultNumber.Five)   save the education: @Items, at most 10 {School, Qualification, Field, EducationLevelId, StartYear, EndYear}
--   6 (DefaultNumber.Six)    save the certifications: @Items, at most 20 {Name, Issuer, IssuedMonth, ExpiresMonth, Link, Description}
--   7 (DefaultNumber.Seven)  save the skills: @SkillIds, a JSON array of at most 50 distinct skill ids; each active, or already on the profile (JP1c: an inactive
--                            skill may stay; checked under the profile lock)
--   8 (DefaultNumber.Eight)  save the languages: @Items, at most 10 {Name, LevelId}, names unique (case-insensitive)
--   9 (DefaultNumber.Nine)   save the badge choices: @Items, at most 100 {Kind, SourceId, IsShown}, each once and each a badge fn_AccountBadge returns now; the set
--                            replaces the stored choices (a choice not sent, or of a badge that no longer exists, is dropped)
--   any other value: THROW 50001.
-- Every save replaces its section in one transaction, after a lock on the profile row (UPDLOCK, HOLDLOCK on PK_Profile: one save of a profile at a time), and
-- creates the profile row when there is none. Texts are trimmed in SQL and checked on their trimmed length; months are 'yyyy-MM-dd' text of the first day of a
-- month (TRY_CONVERT, so a wrong value is a refusal, never an error). The text parameters are nvarchar(max) on purpose: a longer value reaches the procedure and
-- is refused, never cut silently. @Items longer than 1,000,000 characters (DATALENGTH, its own IF before ISJSON and OPENJSON) is refused: 20 experiences of the
-- longest form take under 400,000 characters even with every character escaped as \uXXXX.
-- Result of the saves (JobPortal Infrastructure enum SeekerStatus): 1 done, -2 not a current Job Seeker, -3 the section breaks a rule (count, length, date,
-- format), -4 an id is unknown (education level, skill not on the list, language level, a badge that does not exist now). A refusal inside the transaction
-- COMMITs its own empty transaction (nothing was written) and never ROLLBACKs, so it is safe under INSERT ... EXEC (Msg 3915).
-- Indexes relied on: PK_Account (fn_AccountCurrent by id), PK_Profile and the clustered (AccountId, ...) keys of the child tables (every read and replace is a
-- seek on one account), PK_Skill, PK_LanguageLevel, PK_EducationLevel; for the badges PK_Member, UX_Member_UserId, IX_ParishClergy_UserId, IX_Parish_PastorId,
-- PK_UserDetails, IX_MinistryMember_UserId (filtered IsDeleted = 0), IX_CongregationMember_UserId, IX_CongregationMember_ReligiousPersonId,
-- UX_ReligiousPerson_UserId, IX_InstitutionStaff_UserId, IX_InstitutionStaff_MemberId, IX_InstitutionStaff_ReligiousPersonId. No list: every action reads one
-- account's rows (at most 50 per section), so the 100,000-row list check applies to the place list and fn_VisibleJob (706), not here.
-- Depends on: 703_JobPortal_SeekerProfile_Tables.sql, 675 (fn_AccountCurrent), 691, 698 (Skill.IsActive), dbo.Parish, dbo.Diocese, dbo.Role, dbo.UserDetails,
-- dbo.ParishClergy, Parish.Member, Diocese.Ministry, Diocese.MinistryMember, dbo.ReligiousPerson, dbo.CongregationMember, dbo.CongregationPresence,
-- dbo.Congregation, dbo.InstitutionStaff, dbo.Institution (all read only).
-- Check: Source/Tests/Database/JobPortal/phase-3-seeker-profile/db-test-704-profile.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- the current Job Seeker account: one row, or none (not current, or a Poster)
CREATE OR ALTER FUNCTION JobPortal.fn_SeekerAccount(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT a.AccountId, a.IsAdult
    FROM JobPortal.fn_AccountCurrent() AS a
    WHERE a.AccountId = @AccountId AND a.PortalRole = 1
);
GO

-- the Verified badges of a current account, live from our records (the conditions are in the header)
CREATE OR ALTER FUNCTION JobPortal.fn_AccountBadge(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    WITH Me AS
    (
        SELECT a.AccountId, a.SourceKind, a.OrganizationId, a.OrganizationName,
               CASE WHEN a.SourceKind = 1 THEN s.SourceId END AS UserId,
               CASE WHEN a.SourceKind = 2 THEN s.SourceId END AS MemberId,
               CAST(SYSUTCDATETIME() AS date) AS Today
        FROM JobPortal.fn_AccountCurrent() AS a
        JOIN JobPortal.Account AS s ON s.Id = a.AccountId        -- the source id (fn_AccountCurrent does not return it)
        WHERE a.AccountId = @AccountId
    ),
    MemberRow AS        -- the live parishioner rows of the account: the kind-2 member itself, or the member row of the kind-1 user
    (
        SELECT m.Id, m.ParishId FROM Me JOIN Parish.Member AS m ON m.Id = Me.MemberId WHERE m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
        UNION ALL
        SELECT m.Id, m.ParishId FROM Me JOIN Parish.Member AS m ON m.UserId = Me.UserId WHERE m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
    ),
    Religious AS        -- the religious person of the kind-1 user
    (
        SELECT r.Id FROM Me JOIN dbo.ReligiousPerson AS r ON r.UserId = Me.UserId WHERE r.IsDeleted = 0
    )
    -- 1 Parishioner of {parish}
    SELECT CAST(1 AS tinyint) AS Kind, mr.Id AS SourceId, CAST(N'Parishioner of ' + p.Name AS nvarchar(400)) AS Label
    FROM MemberRow AS mr
    JOIN dbo.Parish AS p ON p.Id = mr.ParishId AND p.IsDeleted = 0
    UNION ALL
    -- 2 {role} at {parish}: the parish priest (dbo.Parish.PastorId, shown as role 6) and the other clergy of dbo.ParishClergy, one badge per parish
    SELECT CAST(2 AS tinyint), x.ParishId, CAST(r.Name + N' at ' + p.Name AS nvarchar(400))
    FROM (SELECT c.ParishId, c.RoleId, ROW_NUMBER() OVER (PARTITION BY c.ParishId ORDER BY c.Rank, c.RoleId) AS RowNo
          FROM (SELECT pp.Id AS ParishId, 6 AS RoleId, 0 AS Rank FROM Me JOIN dbo.Parish AS pp ON pp.PastorId = Me.UserId
                UNION ALL
                SELECT pc.ParishId, pc.RoleId, 1 FROM Me JOIN dbo.ParishClergy AS pc ON pc.UserId = Me.UserId) AS c) AS x
    JOIN dbo.Parish AS p ON p.Id = x.ParishId AND p.IsDeleted = 0
    JOIN dbo.Role AS r ON r.Id = x.RoleId AND r.IsDeleted = 0
    WHERE x.RowNo = 1
    UNION ALL
    -- 3 {role} of {parish, else diocese}: the user's own clergy, religious or staff role
    SELECT CAST(3 AS tinyint), u.Id, CAST(r.Name + N' of ' + CASE WHEN u.ParishId IS NOT NULL THEN p.Name ELSE d.Name END AS nvarchar(400))
    FROM Me
    JOIN dbo.UserDetails AS u ON u.Id = Me.UserId
    JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId AND r.IsDeleted = 0
    LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
    LEFT JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
    WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (4, 5, 6, 7, 8, 9, 11, 12, 35)
      AND CASE WHEN u.ParishId IS NOT NULL THEN p.Name ELSE d.Name END IS NOT NULL
    UNION ALL
    -- 4 Member of {ministry}: an active, current membership of a live, active ministry
    SELECT CAST(4 AS tinyint), mi.Id, CAST(N'Member of ' + mi.Name AS nvarchar(400))
    FROM Me
    JOIN Diocese.MinistryMember AS mm ON mm.UserId = Me.UserId AND mm.IsDeleted = 0 AND mm.Status = 1 AND mm.DateFrom <= Me.Today
                                         AND (mm.DateTo IS NULL OR mm.DateTo >= Me.Today)
    JOIN Diocese.Ministry AS mi ON mi.Id = mm.MinistryId AND mi.IsDeleted = 0 AND mi.IsActive = 1
    GROUP BY mi.Id, mi.Name
    UNION ALL
    -- 5 Member of {congregation}: a live membership (not left, not deceased) through an active presence of a live congregation
    SELECT CAST(5 AS tinyint), c.Id, CAST(N'Member of ' + c.Name AS nvarchar(400))
    FROM (SELECT cm.PresenceId FROM Me JOIN dbo.CongregationMember AS cm ON cm.UserId = Me.UserId WHERE cm.IsDeleted = 0 AND cm.MemberStatus BETWEEN 1 AND 5
          UNION ALL
          SELECT cm.PresenceId FROM Religious AS rp JOIN dbo.CongregationMember AS cm ON cm.ReligiousPersonId = rp.Id WHERE cm.IsDeleted = 0 AND cm.MemberStatus BETWEEN 1 AND 5) AS m
    JOIN dbo.CongregationPresence AS cp ON cp.Id = m.PresenceId AND cp.IsDeleted = 0 AND cp.Status = 1
    JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId AND c.IsDeleted = 0 AND c.IsActive = 1
    GROUP BY c.Id, c.Name
    UNION ALL
    -- 6 Staff of {institution}: a live, active, current staff row of a live, active institution that is not closed
    SELECT CAST(6 AS tinyint), i.Id, CAST(N'Staff of ' + i.Name AS nvarchar(400))
    FROM (SELECT s.InstitutionId, s.DateFrom, s.DateTo, s.IsActive, s.IsDeleted FROM Me JOIN dbo.InstitutionStaff AS s ON s.UserId = Me.UserId
          UNION ALL
          SELECT s.InstitutionId, s.DateFrom, s.DateTo, s.IsActive, s.IsDeleted FROM MemberRow AS mr JOIN dbo.InstitutionStaff AS s ON s.MemberId = mr.Id
          UNION ALL
          SELECT s.InstitutionId, s.DateFrom, s.DateTo, s.IsActive, s.IsDeleted FROM Religious AS rp JOIN dbo.InstitutionStaff AS s ON s.ReligiousPersonId = rp.Id) AS s
    CROSS JOIN (SELECT TOP (1) Today FROM Me) AS t
    JOIN dbo.Institution AS i ON i.Id = s.InstitutionId AND i.IsDeleted = 0 AND i.IsActive = 1 AND (i.ClosedOn IS NULL OR i.ClosedOn > t.Today)
    WHERE s.IsDeleted = 0 AND s.IsActive = 1 AND s.DateFrom <= t.Today AND (s.DateTo IS NULL OR s.DateTo >= t.Today)
    GROUP BY i.Id, i.Name
    UNION ALL
    -- 7 User of {organization}: an organization user of optionccom_ed
    SELECT CAST(7 AS tinyint), Me.OrganizationId, CAST(N'User of ' + Me.OrganizationName AS nvarchar(400))
    FROM Me
    WHERE Me.SourceKind = 3 AND Me.OrganizationId IS NOT NULL AND Me.OrganizationName IS NOT NULL
);
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Profile_Manage
    @ActionId  int,
    @AccountId int,
    @Headline  nvarchar(max) = NULL,
    @About     nvarchar(max) = NULL,
    @Items     nvarchar(max) = NULL,
    @SkillIds  nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Invalid bit = 0, @Lookup bit = 0, @Locked int,
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',        -- the characters a text is trimmed of (as ConversionHelper.TrimSqlWhitespace)
            @ItemsMaxLength int = 1000000,       -- characters of @Items, refused before any ISJSON or OPENJSON
            @SkillIdsMaxLength int = 2000,       -- characters of @SkillIds: far above 50 ids
            @ExperiencesMax int = 20,            -- API ProfileLimits.ExperiencesMax
            @EducationMax int = 10,              -- API ProfileLimits.EducationMax
            @CertificationsMax int = 20,         -- API ProfileLimits.CertificationsMax
            @SkillsMax int = 50,                 -- API ProfileLimits.SkillsMax
            @LanguagesMax int = 10,              -- API ProfileLimits.LanguagesMax
            @BadgesMax int = 100,                -- API ProfileLimits.BadgesMax
            @Now datetime2(3) = SYSUTCDATETIME(),
            @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @MaxYear int = YEAR(@Today) + 10;
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);

    DECLARE @Experience TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, Title nvarchar(max) NULL, Organization nvarchar(max) NULL,
                               Location nvarchar(max) NULL, StartText nvarchar(max) NULL, EndText nvarchar(max) NULL, Description nvarchar(max) NULL);
    DECLARE @Education TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, School nvarchar(max) NULL, Qualification nvarchar(max) NULL,
                              Field nvarchar(max) NULL, LevelText nvarchar(max) NULL, StartText nvarchar(max) NULL, EndText nvarchar(max) NULL);
    DECLARE @Certification TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, Name nvarchar(max) NULL, Issuer nvarchar(max) NULL,
                                  IssuedText nvarchar(max) NULL, ExpiresText nvarchar(max) NULL, Link nvarchar(max) NULL, Description nvarchar(max) NULL);
    DECLARE @Skill TABLE (Position int NOT NULL PRIMARY KEY, SkillId int NULL);
    DECLARE @Language TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, Name nvarchar(max) NULL, LevelText nvarchar(max) NULL);
    DECLARE @Badge TABLE (Position int NOT NULL PRIMARY KEY, IsObject bit NOT NULL, KindText nvarchar(max) NULL, SourceText nvarchar(max) NULL, ShownText nvarchar(max) NULL);

    IF @ActionId = 1        -- my profile: nine result sets, empty when the account is not a current Job Seeker
    BEGIN
        SELECT c.FirstName, c.LastName, c.Email, c.DioceseName, c.VicariateName, c.ParishName, c.OrganizationName, c.IsAdult
        FROM JobPortal.fn_AccountCurrent() AS c
        WHERE c.AccountId = @SeekerId;

        SELECT p.Headline, p.About FROM JobPortal.Profile AS p WHERE p.AccountId = @SeekerId;

        SELECT e.Title, e.Organization, e.Location, CONVERT(char(10), e.StartMonth, 23) AS StartMonth, CONVERT(char(10), e.EndMonth, 23) AS EndMonth, e.Description
        FROM JobPortal.ProfileExperience AS e
        WHERE e.AccountId = @SeekerId
        ORDER BY e.SortOrder;

        SELECT ed.School, ed.Qualification, ed.Field, CAST(ed.EducationLevelId AS int) AS EducationLevelId, l.Name AS EducationLevelName,
               CAST(ed.StartYear AS int) AS StartYear, CAST(ed.EndYear AS int) AS EndYear
        FROM JobPortal.ProfileEducation AS ed
        LEFT JOIN JobPortal.EducationLevel AS l ON l.Id = ed.EducationLevelId
        WHERE ed.AccountId = @SeekerId
        ORDER BY ed.SortOrder;

        SELECT c.Name, c.Issuer, CONVERT(char(10), c.IssuedMonth, 23) AS IssuedMonth, CONVERT(char(10), c.ExpiresMonth, 23) AS ExpiresMonth, c.Link, c.Description
        FROM JobPortal.ProfileCertification AS c
        WHERE c.AccountId = @SeekerId
        ORDER BY c.SortOrder;

        SELECT k.Id, k.Name, k.IsActive
        FROM JobPortal.ProfileSkill AS s
        JOIN JobPortal.Skill AS k ON k.Id = s.SkillId
        WHERE s.AccountId = @SeekerId
        ORDER BY s.SortOrder, k.Name;

        SELECT pl.Name, CAST(pl.LevelId AS int) AS LevelId, ll.Name AS LevelName
        FROM JobPortal.ProfileLanguage AS pl
        JOIN JobPortal.LanguageLevel AS ll ON ll.Id = pl.LevelId
        WHERE pl.AccountId = @SeekerId
        ORDER BY pl.SortOrder;

        SELECT CAST(b.Kind AS int) AS Kind, b.SourceId, b.Label, CAST(ISNULL(pb.IsShown, 0) AS bit) AS IsShown
        FROM JobPortal.fn_AccountBadge(@SeekerId) AS b
        LEFT JOIN JobPortal.ProfileBadge AS pb ON pb.AccountId = @SeekerId AND pb.Kind = b.Kind AND pb.SourceId = b.SourceId
        ORDER BY b.Kind, b.Label, b.SourceId;

        SELECT c.Code, CAST(c.IsDone AS bit) AS IsDone
        FROM (SELECT @SeekerId AS AccountId) AS s
        CROSS APPLY (VALUES
            (1, N'headline', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.Headline IS NOT NULL) THEN 1 ELSE 0 END),
            (2, N'about', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Profile AS p WHERE p.AccountId = s.AccountId AND p.About IS NOT NULL) THEN 1 ELSE 0 END),
            (3, N'experience', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileExperience AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (4, N'education', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileEducation AS e WHERE e.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (5, N'skills', CASE WHEN (SELECT COUNT(1) FROM JobPortal.ProfileSkill AS k WHERE k.AccountId = s.AccountId) >= 3 THEN 1 ELSE 0 END),
            (6, N'languages', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.ProfileLanguage AS l WHERE l.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (7, N'resume', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Resume AS r WHERE r.AccountId = s.AccountId) THEN 1 ELSE 0 END),
            (8, N'preferences', CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Preference AS p WHERE p.AccountId = s.AccountId) THEN 1 ELSE 0 END)
        ) AS c (SortOrder, Code, IsDone)
        WHERE s.AccountId IS NOT NULL
        ORDER BY c.SortOrder;
    END
    ELSE IF @ActionId = 2        -- the options of the profile form
    BEGIN
        SELECT k.Id, k.Name FROM JobPortal.Skill AS k WHERE k.IsActive = 1 AND @SeekerId IS NOT NULL ORDER BY k.Name, k.Id;
        SELECT CAST(l.Id AS int) AS Id, l.Name FROM JobPortal.EducationLevel AS l WHERE @SeekerId IS NOT NULL ORDER BY l.SortOrder;
        SELECT CAST(l.Id AS int) AS Id, l.Name FROM JobPortal.LanguageLevel AS l WHERE @SeekerId IS NOT NULL ORDER BY l.SortOrder;
    END
    ELSE IF @ActionId BETWEEN 3 AND 9        -- the section saves
    BEGIN
        IF @SeekerId IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        -- the JSON list of a section: the length first, in its own IF, before ISJSON or OPENJSON read the text
        IF @ActionId IN (4, 5, 6, 8, 9)
        BEGIN
            IF @Items IS NULL OR DATALENGTH(@Items) / 2 > @ItemsMaxLength
                SET @Invalid = 1;
            ELSE IF ISJSON(@Items) = 0 OR LEFT(LTRIM(@Items), 1) <> N'['
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 7
        BEGIN
            IF @SkillIds IS NULL OR DATALENGTH(@SkillIds) / 2 > @SkillIdsMaxLength
                SET @Invalid = 1;
            ELSE IF ISJSON(@SkillIds) = 0 OR LEFT(LTRIM(@SkillIds), 1) <> N'['
                SET @Invalid = 1;
        END

        IF @ActionId = 3
        BEGIN
            SET @Headline = NULLIF(TRIM(@Ws FROM @Headline), N'');
            SET @About = NULLIF(TRIM(@Ws FROM @About), N'');
            IF LEN(@Headline) > 150 OR LEN(@About) > 2000
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 4 AND @Invalid = 0
        BEGIN
            INSERT INTO @Experience (Position, IsObject, Title, Organization, Location, StartText, EndText, Description)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit),
                   NULLIF(TRIM(@Ws FROM x.Title), N''), NULLIF(TRIM(@Ws FROM x.Organization), N''), NULLIF(TRIM(@Ws FROM x.Location), N''),
                   NULLIF(TRIM(@Ws FROM x.StartText), N''), NULLIF(TRIM(@Ws FROM x.EndText), N''), NULLIF(TRIM(@Ws FROM x.Description), N'')
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
                WITH (Title nvarchar(max) N'$.Title', Organization nvarchar(max) N'$.Organization', Location nvarchar(max) N'$.Location',
                      StartText nvarchar(max) N'$.StartMonth', EndText nvarchar(max) N'$.EndMonth', Description nvarchar(max) N'$.Description') AS x;

            IF (SELECT COUNT(1) FROM @Experience) > @ExperiencesMax
               OR EXISTS (SELECT 1 FROM @Experience AS e
                          CROSS APPLY (SELECT TRY_CONVERT(date, e.StartText) AS StartMonth, TRY_CONVERT(date, e.EndText) AS EndMonth) AS d
                          WHERE e.IsObject = 0 OR e.Title IS NULL OR LEN(e.Title) > 150 OR e.Organization IS NULL OR LEN(e.Organization) > 150
                             OR LEN(e.Location) > 150 OR LEN(e.Description) > 2000
                             OR d.StartMonth IS NULL OR DAY(d.StartMonth) <> 1
                             OR (e.EndText IS NOT NULL AND (d.EndMonth IS NULL OR DAY(d.EndMonth) <> 1 OR d.EndMonth < d.StartMonth)))
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 5 AND @Invalid = 0
        BEGIN
            INSERT INTO @Education (Position, IsObject, School, Qualification, Field, LevelText, StartText, EndText)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit),
                   NULLIF(TRIM(@Ws FROM x.School), N''), NULLIF(TRIM(@Ws FROM x.Qualification), N''), NULLIF(TRIM(@Ws FROM x.Field), N''),
                   x.LevelText, x.StartText, x.EndText
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
                WITH (School nvarchar(max) N'$.School', Qualification nvarchar(max) N'$.Qualification', Field nvarchar(max) N'$.Field',
                      LevelText nvarchar(max) N'$.EducationLevelId', StartText nvarchar(max) N'$.StartYear', EndText nvarchar(max) N'$.EndYear') AS x;

            IF (SELECT COUNT(1) FROM @Education) > @EducationMax
               OR EXISTS (SELECT 1 FROM @Education AS e
                          CROSS APPLY (SELECT TRY_CONVERT(int, e.LevelText) AS LevelId, TRY_CONVERT(int, e.StartText) AS StartYear, TRY_CONVERT(int, e.EndText) AS EndYear) AS v
                          WHERE e.IsObject = 0 OR e.School IS NULL OR LEN(e.School) > 150 OR LEN(e.Qualification) > 150 OR LEN(e.Field) > 150
                             OR (e.LevelText IS NOT NULL AND v.LevelId IS NULL)
                             OR (e.StartText IS NOT NULL AND (v.StartYear IS NULL OR v.StartYear NOT BETWEEN 1950 AND @MaxYear))
                             OR (e.EndText IS NOT NULL AND (v.EndYear IS NULL OR v.EndYear NOT BETWEEN 1950 AND @MaxYear))
                             OR v.EndYear < v.StartYear)
                SET @Invalid = 1;
            ELSE IF EXISTS (SELECT 1 FROM @Education AS e
                            WHERE e.LevelText IS NOT NULL AND NOT EXISTS (SELECT 1 FROM JobPortal.EducationLevel AS l WHERE l.Id = TRY_CONVERT(int, e.LevelText)))
                SET @Lookup = 1;
        END
        ELSE IF @ActionId = 6 AND @Invalid = 0
        BEGIN
            INSERT INTO @Certification (Position, IsObject, Name, Issuer, IssuedText, ExpiresText, Link, Description)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit),
                   NULLIF(TRIM(@Ws FROM x.Name), N''), NULLIF(TRIM(@Ws FROM x.Issuer), N''), NULLIF(TRIM(@Ws FROM x.IssuedText), N''),
                   NULLIF(TRIM(@Ws FROM x.ExpiresText), N''), NULLIF(TRIM(@Ws FROM x.Link), N''), NULLIF(TRIM(@Ws FROM x.Description), N'')
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
                WITH (Name nvarchar(max) N'$.Name', Issuer nvarchar(max) N'$.Issuer', IssuedText nvarchar(max) N'$.IssuedMonth',
                      ExpiresText nvarchar(max) N'$.ExpiresMonth', Link nvarchar(max) N'$.Link', Description nvarchar(max) N'$.Description') AS x;

            IF (SELECT COUNT(1) FROM @Certification) > @CertificationsMax
               OR EXISTS (SELECT 1 FROM @Certification AS c
                          CROSS APPLY (SELECT TRY_CONVERT(date, c.IssuedText) AS IssuedMonth, TRY_CONVERT(date, c.ExpiresText) AS ExpiresMonth) AS d
                          WHERE c.IsObject = 0 OR c.Name IS NULL OR LEN(c.Name) > 150 OR LEN(c.Issuer) > 150 OR LEN(c.Description) > 2000
                             OR (c.IssuedText IS NOT NULL AND (d.IssuedMonth IS NULL OR DAY(d.IssuedMonth) <> 1))
                             OR (c.ExpiresText IS NOT NULL AND (d.ExpiresMonth IS NULL OR DAY(d.ExpiresMonth) <> 1))
                             OR d.ExpiresMonth < d.IssuedMonth
                             OR (c.Link IS NOT NULL AND (LEN(c.Link) > 500 OR c.Link NOT LIKE N'https://_%' OR c.Link LIKE N'%[ ' + NCHAR(9) + NCHAR(10) + NCHAR(13) + N']%')))
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 7 AND @Invalid = 0
        BEGIN
            INSERT INTO @Skill (Position, SkillId)
            SELECT CAST(j.[key] AS int), CASE WHEN j.type = 2 THEN TRY_CONVERT(int, j.value) END FROM OPENJSON(@SkillIds) AS j;

            IF (SELECT COUNT(1) FROM @Skill) > @SkillsMax
               OR EXISTS (SELECT 1 FROM @Skill WHERE SkillId IS NULL OR SkillId <= 0)
               OR EXISTS (SELECT 1 FROM @Skill GROUP BY SkillId HAVING COUNT(1) > 1)
                SET @Invalid = 1;
        END
        ELSE IF @ActionId = 8 AND @Invalid = 0
        BEGIN
            INSERT INTO @Language (Position, IsObject, Name, LevelText)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), NULLIF(TRIM(@Ws FROM x.Name), N''), x.LevelText
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END) WITH (Name nvarchar(max) N'$.Name', LevelText nvarchar(max) N'$.LevelId') AS x;

            IF (SELECT COUNT(1) FROM @Language) > @LanguagesMax
               OR EXISTS (SELECT 1 FROM @Language WHERE IsObject = 0 OR Name IS NULL OR LEN(Name) > 50 OR TRY_CONVERT(int, LevelText) IS NULL)
               OR EXISTS (SELECT 1 FROM @Language WHERE Name IS NOT NULL AND LEN(Name) <= 50 GROUP BY CAST(Name AS nvarchar(50)) HAVING COUNT(1) > 1)
                SET @Invalid = 1;
            ELSE IF EXISTS (SELECT 1 FROM @Language AS l WHERE NOT EXISTS (SELECT 1 FROM JobPortal.LanguageLevel AS ll WHERE ll.Id = TRY_CONVERT(int, l.LevelText)))
                SET @Lookup = 1;
        END
        ELSE IF @ActionId = 9 AND @Invalid = 0
        BEGIN
            INSERT INTO @Badge (Position, IsObject, KindText, SourceText, ShownText)
            SELECT CAST(j.[key] AS int), CAST(CASE WHEN j.type = 5 THEN 1 ELSE 0 END AS bit), x.KindText, x.SourceText, x.ShownText
            FROM OPENJSON(@Items) AS j
            OUTER APPLY OPENJSON(CASE WHEN j.type = 5 THEN j.value ELSE N'{}' END)
                WITH (KindText nvarchar(max) N'$.Kind', SourceText nvarchar(max) N'$.SourceId', ShownText nvarchar(max) N'$.IsShown') AS x;

            IF (SELECT COUNT(1) FROM @Badge) > @BadgesMax
               OR EXISTS (SELECT 1 FROM @Badge WHERE IsObject = 0 OR TRY_CONVERT(int, KindText) IS NULL OR TRY_CONVERT(int, SourceText) IS NULL
                                                  OR ISNULL(ShownText, N'') NOT IN (N'true', N'false'))
               OR EXISTS (SELECT 1 FROM @Badge GROUP BY TRY_CONVERT(int, KindText), TRY_CONVERT(int, SourceText) HAVING COUNT(1) > 1)
                SET @Invalid = 1;
            ELSE IF EXISTS (SELECT 1 FROM @Badge AS b
                            WHERE NOT EXISTS (SELECT 1 FROM JobPortal.fn_AccountBadge(@SeekerId) AS f
                                              WHERE f.Kind = TRY_CONVERT(int, b.KindText) AND f.SourceId = TRY_CONVERT(int, b.SourceText)))
                SET @Lookup = 1;
        END

        IF @Invalid = 1 OR @Lookup = 1
        BEGIN
            SELECT CASE WHEN @Invalid = 1 THEN -3 ELSE -4 END AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            -- one save of a profile at a time: the profile row (or, before the first save, its key range) is locked to the end of the transaction
            SELECT @Locked = AccountId FROM JobPortal.Profile WITH (UPDLOCK, HOLDLOCK) WHERE AccountId = @SeekerId;

            -- the skills: active, or an inactive skill the profile already has (JP1c), checked under the lock
            IF @ActionId = 7 AND EXISTS (SELECT 1 FROM @Skill AS x
                                         WHERE NOT EXISTS (SELECT 1 FROM JobPortal.Skill AS k WHERE k.Id = x.SkillId AND k.IsActive = 1)
                                           AND NOT EXISTS (SELECT 1 FROM JobPortal.ProfileSkill AS ps WHERE ps.AccountId = @SeekerId AND ps.SkillId = x.SkillId))
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -4 AS Result;
                RETURN;
            END

            IF @Locked IS NULL
                INSERT INTO JobPortal.Profile (AccountId) VALUES (@SeekerId);

            IF @ActionId = 3
                UPDATE JobPortal.Profile SET Headline = @Headline, About = @About WHERE AccountId = @SeekerId;
            ELSE IF @ActionId = 4
            BEGIN
                DELETE FROM JobPortal.ProfileExperience WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileExperience (AccountId, SortOrder, Title, Organization, Location, StartMonth, EndMonth, Description)
                SELECT @SeekerId, CAST(ROW_NUMBER() OVER (ORDER BY e.Position) AS tinyint), e.Title, e.Organization, e.Location,
                       TRY_CONVERT(date, e.StartText), TRY_CONVERT(date, e.EndText), e.Description
                FROM @Experience AS e;
            END
            ELSE IF @ActionId = 5
            BEGIN
                DELETE FROM JobPortal.ProfileEducation WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileEducation (AccountId, SortOrder, School, Qualification, Field, EducationLevelId, StartYear, EndYear)
                SELECT @SeekerId, CAST(ROW_NUMBER() OVER (ORDER BY e.Position) AS tinyint), e.School, e.Qualification, e.Field,
                       TRY_CONVERT(tinyint, e.LevelText), TRY_CONVERT(smallint, e.StartText), TRY_CONVERT(smallint, e.EndText)
                FROM @Education AS e;
            END
            ELSE IF @ActionId = 6
            BEGIN
                DELETE FROM JobPortal.ProfileCertification WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileCertification (AccountId, SortOrder, Name, Issuer, IssuedMonth, ExpiresMonth, Link, Description)
                SELECT @SeekerId, CAST(ROW_NUMBER() OVER (ORDER BY c.Position) AS tinyint), c.Name, c.Issuer, TRY_CONVERT(date, c.IssuedText),
                       TRY_CONVERT(date, c.ExpiresText), c.Link, c.Description
                FROM @Certification AS c;
            END
            ELSE IF @ActionId = 7
            BEGIN
                DELETE FROM JobPortal.ProfileSkill WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileSkill (AccountId, SkillId, SortOrder)
                SELECT @SeekerId, s.SkillId, CAST(ROW_NUMBER() OVER (ORDER BY s.Position) AS tinyint) FROM @Skill AS s;
            END
            ELSE IF @ActionId = 8
            BEGIN
                DELETE FROM JobPortal.ProfileLanguage WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileLanguage (AccountId, SortOrder, Name, LevelId)
                SELECT @SeekerId, CAST(ROW_NUMBER() OVER (ORDER BY l.Position) AS tinyint), l.Name, TRY_CONVERT(tinyint, l.LevelText) FROM @Language AS l;
            END
            ELSE
            BEGIN
                DELETE FROM JobPortal.ProfileBadge WHERE AccountId = @SeekerId;
                INSERT INTO JobPortal.ProfileBadge (AccountId, Kind, SourceId, IsShown)
                SELECT @SeekerId, TRY_CONVERT(tinyint, b.KindText), TRY_CONVERT(int, b.SourceText), CAST(CASE WHEN b.ShownText = N'true' THEN 1 ELSE 0 END AS bit)
                FROM @Badge AS b;
            END

            UPDATE JobPortal.Profile SET UpdatedAt = @Now WHERE AccountId = @SeekerId;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Profile_Manage: unknown @ActionId.', 1;
END
GO
