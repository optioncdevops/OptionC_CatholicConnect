-- Two-session check of script 711 (Job Portal JP4, PHASES.md open item 12), session A: an apply holds the job row lock until its transaction ends.
-- Case A17 of .claude/phases/JobPortal/phase-4-find-and-apply/TEST.md. Session A creates fictional rows (e-mails at example.invalid, organization ids 990431 and
-- 990432) in one transaction, applies (usp_Application_Manage 1 locks the JobPortal.Job row with UPDLOCK, HOLDLOCK and sets FormLockedAt; inside this outer
-- transaction the lock is held), waits 15 seconds and rolls everything back. Session B (db-test-711-form-lock-session-b.sql), started about 5 seconds later, tries
-- the poster's form save (usp_JobForm_Manage 2, which takes the same lock) with LOCK_TIMEOUT 4000 and must time out (error 1222): the questions cannot change
-- while an apply reads and stores its answers.
-- Run both at once: session A first, session B within 10 seconds (e2e helper: Start-Job), each with sqlcmd -C -I -b against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @R TABLE (Result int, ResumeRecorded bit);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp4-l-poster@example.invalid', 3, 990431, N'JP4', N'Poster', 3, 4, 990431, N'JP4 Org L', 1, 1, SYSUTCDATETIME()),
       (N'jp4-l-seeker@example.invalid', 3, 990432, N'JP4', N'Seeker', 3, 1, 990432, N'JP4 Seekers L', 1, 1, SYSUTCDATETIME());
DECLARE @AP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-l-poster@example.invalid'),
        @A1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp4-l-seeker@example.invalid');
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ResumeMode, CoverLetterMode, CreatedBy)
VALUES (3, 990431, 3, 990431, N'JP4 Org L', N'JP4 L J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 2, 2, @AP);
DECLARE @J1 int = (SELECT Id FROM JobPortal.Job WHERE CreatedBy = @AP);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@J1, 0, 0);
INSERT INTO JobPortal.JobQuestion (JobId, SortOrder, Kind, Text, HelpText, IsRequired) VALUES (@J1, 1, 1, N'Short', NULL, 0);

INSERT INTO @R EXEC JobPortal.usp_Application_Manage @ActionId = 1, @AccountId = @A1, @JobId = @J1;
DECLARE @Msg nvarchar(400) = CONCAT(N'A17 session A: apply result ', (SELECT Result FROM @R), N', FormLockedAt set ',
                                    CASE WHEN (SELECT FormLockedAt FROM JobPortal.Job WHERE Id = @J1) IS NULL THEN 0 ELSE 1 END, N'; holding the job row for 15 seconds');
PRINT @Msg;
WAITFOR DELAY '00:00:15';

ROLLBACK TRANSACTION;
PRINT N'A17 session A: rolled back.';
