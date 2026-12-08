-- Two-session checks of scripts 771 and 774 (Job Portal JP8, PHASE.md D8-13 W1 and W2): the committed fictional rows both sessions work on.
-- Run this first, then db-test-771-race-session-a.sql and db-test-771-race-session-b.sql started at the same moment, then db-test-771-race-cleanup.sql (also
-- after a failure). E-mails at example.invalid, organization ids 998961 to 998963, jobs "JP8 R ...".
--   Unit 998961: poster RP; jobs RJ1 and RJ3 (Drafts, Everyone), RJ2 and RJ4 (Open, Everyone). Seekers RS1, RS2: adults, Open to Work, of one live diocese.
-- Run: sqlcmd -C -I -b -i db-test-771-race-setup.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp8-r-rp@example.invalid', 3, 998961, N'JP8', N'PosterR', 2, 4, NULL, 998961, N'JP8 Org R', 1, 1, @Now),
       (N'jp8-r-s1@example.invalid', 3, 998962, N'JP8', N'SeekerOne', 3, 1, @D, 998963, N'JP8 Seekers R', 1, 1, @Now),
       (N'jp8-r-s2@example.invalid', 3, 998963, N'JP8', N'SeekerTwo', 3, 1, @D, 998963, N'JP8 Seekers R', 1, 1, @Now);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) SELECT a.Id, 1, @Now FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp8-r-s%@example.invalid';
DECLARE @RP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-r-rp@example.invalid');
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
SELECT 3, 998961, 3, 998961, N'JP8 Org R', v.Title, @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), v.Status, CASE WHEN v.Status = 2 THEN DATEADD(MINUTE, -10, @Now) END,
       1, 2, 2, 1, @RP
FROM (VALUES (N'JP8 R J1', 1), (N'JP8 R J2', 2), (N'JP8 R J3', 1), (N'JP8 R J4', 2)) AS v (Title, Status);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT j.Id, 0, 0 FROM JobPortal.Job AS j WHERE j.Title LIKE N'JP8 R J%' AND j.CreatedBy = @RP;

DECLARE @Msg nvarchar(400) = CONCAT(N'Setup: accounts ', (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp8-r-%@example.invalid'), N', jobs ',
             (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'JP8 R J%' AND CreatedBy = @RP));
PRINT @Msg;
