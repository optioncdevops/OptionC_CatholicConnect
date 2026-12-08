-- Two-session checks of scripts 751 and 752 (Job Portal JP7, PHASE.md D7-13 and D7-16): the committed fictional rows both sessions work on.
-- Cases W1 to W6 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md. Run this first, then db-test-752-race1-session-a.sql and -b.sql (W1, W2, W3 both
-- orders) started at the same moment, then db-test-752-race2-session-a.sql and -b.sql (W4 both orders, W5, W6) started at the same moment, then
-- db-test-752-race-cleanup.sql (also after a failure). E-mails at example.invalid, organization ids 990791 to 990793, jobs "JP7 R ...".
-- Run: sqlcmd -C -I -b -i db-test-752-race-setup.sql against optionccom_parish.
--   Unit 990791: posters PA1, PA2; jobs RJ1, RJ2 (Everyone, Open). Unit 990792: poster PA3, job RJ3. Unit 990793: poster PA4.
--   Seekers RS1 to RS10: adults with Open to Work, living in one live diocese (every unit reaches them). Pending invitations of unit 990791 to RJ1 for RS6
--   (W4 order a), RS7 (W4 order b) and RS8 (W5).

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
DECLARE @Cat int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-r-pa1@example.invalid', 3, 990791, N'Ann', N'PosterR', 2, 4, NULL, 990791, N'JP7 Org R1', 1, 1, @Now),
       (N'jp7-r-pa2@example.invalid', 3, 990792, N'Ben', N'PosterR', 2, 4, NULL, 990791, N'JP7 Org R1', 1, 1, @Now),
       (N'jp7-r-pa3@example.invalid', 3, 990793, N'Cid', N'PosterR', 2, 4, NULL, 990792, N'JP7 Org R2', 1, 1, @Now),
       (N'jp7-r-pa4@example.invalid', 3, 990794, N'Dee', N'PosterR', 2, 4, NULL, 990793, N'JP7 Org R3', 1, 1, @Now);
;WITH n AS (SELECT TOP (10) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS k FROM sys.all_columns)
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
SELECT CONCAT(N'jp7-r-s', k, N'@example.invalid'), 3, 990800 + k, N'Rae', CONCAT(N'Seeker', k), 3, 1, @D, 990799, N'JP7 Seekers R', 1, 1, @Now FROM n;
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) SELECT a.Id, 1, @Now FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp7-r-s%@example.invalid';

DECLARE @PA1 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa1@example.invalid'), @PA3 int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp7-r-pa3@example.invalid');
INSERT INTO JobPortal.Job (OwnerKind, OwnerId, HiringKind, HiringId, HiringName, Title, CategoryId, EmploymentTypeId, AboutRole, WorkplaceTypeId, Location, ClosingDate,
                           Status, PublishAt, ApplyMethod, ResumeMode, CoverLetterMode, Openings, CreatedBy)
VALUES (3, 990791, 3, 990791, N'JP7 Org R1', N'JP7 R J1', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, 2, 2, 1, @PA1),
       (3, 990791, 3, 990791, N'JP7 Org R1', N'JP7 R J2', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, 2, 2, 1, @PA1),
       (3, 990792, 3, 990792, N'JP7 Org R2', N'JP7 R J3', @Cat, 1, N'<p>x</p>', 1, N'Here', DATEADD(DAY, 30, @Today), 2, DATEADD(MINUTE, -10, @Now), 1, 2, 2, 1, @PA3);
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) SELECT j.Id, 0, 0 FROM JobPortal.Job AS j WHERE j.Title LIKE N'JP7 R J%' AND j.CreatedBy IN (@PA1, @PA3);

INSERT INTO JobPortal.Invitation (JobId, SeekerAccountId, UnitKind, UnitId, UnitName, InvitedBy, Status, SentAt)
SELECT (SELECT Id FROM JobPortal.Job WHERE Title = N'JP7 R J1' AND CreatedBy = @PA1), a.Id, 3, 990791, N'JP7 Org R1', @PA1, 1, @Now
FROM JobPortal.Account AS a WHERE a.Email IN (N'jp7-r-s6@example.invalid', N'jp7-r-s7@example.invalid', N'jp7-r-s8@example.invalid');

DECLARE @Msg nvarchar(400) = CONCAT(N'Setup: accounts ', (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp7-r-%@example.invalid'), N', jobs ',
             (SELECT COUNT(1) FROM JobPortal.Job WHERE Title LIKE N'JP7 R J%'), N', invitations ', (SELECT COUNT(1) FROM JobPortal.Invitation WHERE UnitId = 990791));
PRINT @Msg;
