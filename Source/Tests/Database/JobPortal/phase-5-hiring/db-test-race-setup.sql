-- Two-session checks of scripts 719 / 724, 721 and 723 (Job Portal JP5, PHASE.md D5-6 and D5-10): the committed fictional rows both sessions work on.
-- Cases R1 to R6 of .claude/phases/JobPortal/phase-5-hiring/TEST.md. Run this first, then the session pairs (db-test-719-race-session-a/-b.sql, then
-- db-test-721-race-session-a/-b.sql, then db-test-720-race-session-a/-b.sql (R6, script 726), each pair started at the same time), then db-test-race-cleanup.sql (also after a failure). E-mails at example.invalid,
-- organization ids 990601 to 990603, job "JP5 R J1". Run: sqlcmd -C -I -b -i db-test-race-setup.sql against optionccom_parish.
--   App1 Applied (R1, R2), App2 Shortlisted with a Proposed interview (R3), App3 Shortlisted with a Proposed interview (R4), App4 Shortlisted without one (R5).

SET NOCOUNT ON;
DECLARE @Msg nvarchar(max);
SET XACT_ABORT ON;

DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @RR TABLE (Result int, ResumeRecorded bit);
DECLARE @R TABLE (Result int);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp5-r-pa1@example.invalid', 3, 990611, N'Ann', N'PosterR', 3, 4, 990601, N'JP5 Org R', 1, 1, @Now),
       (N'jp5-r-pa2@example.invalid', 3, 990612, N'Ben', N'PosterR', 3, 4, 990601, N'JP5 Org R', 1, 1, @Now),
       (N'jp5-r-s1@example.invalid', 3, 990613, N'Ria', N'One', 3, 1, 990603, N'JP5 Seekers R', 1, 1, @Now),
       (N'jp5-r-s2@example.invalid', 3, 990614, N'Rob', N'Two', 3, 1, 990603, N'JP5 Seekers R', 1, 1, @Now),
       (N'jp5-r-s3@example.invalid', 3, 990615, N'Ray', N'Three', 3, 1, 990603, N'JP5 Seekers R', 1, 1, @Now),
       (N'jp5-r-s4@example.invalid', 3, 990616, N'Rex', N'Four', 3, 1, 990603, N'JP5 Seekers R', 1, 1, @Now);
DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp5-r-pa1@example.invalid');
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990601, 3, 990601, N'JP5 Org R', N'JP5 R J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, 2, 2, 1, @PA1);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @PA1 AND Title = N'JP5 R J1');
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J1, 0, 0);

DECLARE @S int, @App int, @In3 datetime2(0) = DATEADD(DAY, 3, @Now), @k int = 1;
WHILE @k <= 4
BEGIN
    SET @S = (SELECT Id FROM JobPortal.Account WHERE Email = CONCAT(N'jp5-r-s', @k, N'@example.invalid'));
    INSERT INTO @RR EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @S, @JobId = @J1, @CoverLetter = N'Race';
    SET @App = (SELECT Id FROM JobPortal.Application WHERE JobId = @J1 AND AccountId = @S);
    IF @k > 1
        INSERT INTO @R EXEC JobPortal.usp_Applicant_Manage @ActionId = 2, @AccountId = @PA1, @Id = @App, @ExpectedStatus = 1, @Status = 2;
    IF @k IN (2, 3)
        INSERT INTO @R EXEC JobPortal.usp_Interview_Manage @ActionId = 1, @AccountId = @PA1, @Id = @App, @StartsAt = @In3, @TimeZoneId = 'UTC', @DurationMinutes = 30, @Mode = 3, @Location = N'Call';
    SET @k += 1;
END

SET @Msg = CONCAT(N'Race setup: job ', @J1, N', applications ', (SELECT STRING_AGG(CONCAT(Id, N':', Status), N',') WITHIN GROUP (ORDER BY Id) FROM JobPortal.Application WHERE JobId = @J1),
             N', interviews ', (SELECT COUNT(1) FROM JobPortal.Interview AS i JOIN JobPortal.Application AS a ON a.Id = i.ApplicationId WHERE a.JobId = @J1 AND i.Status = 1));
PRINT @Msg;
