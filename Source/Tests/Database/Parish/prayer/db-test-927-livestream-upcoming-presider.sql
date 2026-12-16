-- Database test of script 927 (Parish.usp_Livestream_Get: the upcoming list, the second result set, answers Presider and StartsAt; defect DEF-096).
-- A live event is added (it becomes the featured one) and a future event with a Presider and a Tag; the second result set must show the future one with both and its start. Fictional rows, ONE transaction rolled back.
-- Run: sqlcmd -S <server> -d optionccom_parish -U <user> -C -I -b -i db-test-927-livestream-upcoming-presider.sql      (password through SQLCMDPASSWORD)
-- Result sets printed: 1 the procedure is patched (PASS), 2 the featured event, 3 the UPCOMING list (look for QA-TEST Future Event 709 with Fr QA Presider, QA-Tag709 and a StartsAt), then homilies and videos.
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @p int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id), @u int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id);
IF @p IS NULL OR @u IS NULL THROW 50001, 'The test needs one parish and one user.', 1;
SELECT N'procedure answers Presider and StartsAt in the upcoming list' AS CaseName,
       CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_Livestream_Get')) LIKE N'%e.Title, e.Presider, e.StartsAt, e.WhenText, e.Tag%' THEN N'PASS' ELSE N'FAIL' END AS Pass;
INSERT INTO Parish.LivestreamEvent (ParishId, Title, Presider, StartsAt, EndsAt, Tag) VALUES (@p, N'QA-TEST Live Now', N'Fr Live', DATEADD(MINUTE, -10, SYSUTCDATETIME()), DATEADD(HOUR, 1, SYSUTCDATETIME()), N'');
INSERT INTO Parish.LivestreamEvent (ParishId, Title, Presider, StartsAt, EndsAt, Tag) VALUES (@p, N'QA-TEST Future Event 709', N'Fr QA Presider', DATEADD(DAY, 30, SYSUTCDATETIME()), DATEADD(HOUR, 31 * 24, SYSUTCDATETIME()), N'QA-Tag709');
EXEC Parish.usp_Livestream_Get @ParishId = @p, @UserId = @u;
ROLLBACK TRANSACTION;