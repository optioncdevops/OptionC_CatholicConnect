-- Two-session check of script 762 (Job Portal JP7, the per-unit profile cap, PHASE.md D7-9, D7-13): the committed fictional rows both sessions work on.
-- Case W7 of .claude/phases/JobPortal/phase-7-talent-search/TEST.md. Run this first, then db-test-762-race-session-a.sql and -b.sql started at the same moment,
-- then db-test-762-race-cleanup.sql (also after a failure). E-mails at example.invalid, organization ids 990871 and 990872, source ids 990871 to 990874.
-- Unit 990871: posters UA1, UA2. Seekers US1, US2: adults with Open to Work living in one live diocese (the unit reaches them).
-- Run: sqlcmd -C -I -b -i db-test-762-race-setup.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Now datetime2(3) = SYSUTCDATETIME();
DECLARE @D int = (SELECT TOP (1) d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 ORDER BY d.Id);

INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp7-u-ua1@example.invalid', 3, 990871, N'Ada', N'PosterU', 2, 4, NULL, 990871, N'JP7 Org U1', 1, 1, @Now),
       (N'jp7-u-ua2@example.invalid', 3, 990872, N'Bob', N'PosterU', 2, 4, NULL, 990871, N'JP7 Org U1', 1, 1, @Now),
       (N'jp7-u-us1@example.invalid', 3, 990873, N'Cal', N'SeekerU', 3, 1, @D, 990872, N'JP7 Seekers U', 1, 1, @Now),
       (N'jp7-u-us2@example.invalid', 3, 990874, N'Dot', N'SeekerU', 3, 1, @D, 990872, N'JP7 Seekers U', 1, 1, @Now);
INSERT INTO JobPortal.Preference (AccountId, OpenToWork, CreatedAt) SELECT a.Id, 1, @Now FROM JobPortal.Account AS a WHERE a.Email LIKE N'jp7-u-us%@example.invalid';

DECLARE @Msg nvarchar(400) = CONCAT(N'Setup: accounts ', (SELECT COUNT(1) FROM JobPortal.Account WHERE Email LIKE N'jp7-u-%@example.invalid'));
PRINT @Msg;
