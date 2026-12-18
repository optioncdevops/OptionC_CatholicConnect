-- Database test of script 928 (Parish.usp_Livestream_Get: the Recorded Homilies follow Sort Order; defect DEF-093).
-- Two homilies: A with Sort Order 5 and B with Sort Order 2 (A is the newer one): B must come first. Fictional rows, ONE transaction rolled back.
-- Run: sqlcmd -S <server> -d optionccom_parish -U <user> -C -I -b -i db-test-928-livestream-homilies-sort-order.sql      (password through SQLCMDPASSWORD). The homilies are the 4th result set: B before A.
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @p int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id), @u int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id);
IF @p IS NULL OR @u IS NULL THROW 50001, 'The test needs one parish and one user.', 1;
SELECT N'homilies ordered by SortOrder first' AS CaseName, CASE WHEN OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_Livestream_Get')) LIKE N'%Kind = 1%ORDER BY v.SortOrder, v.PublishedOn DESC, v.Id DESC%' THEN N'PASS' ELSE N'FAIL' END AS Pass;
INSERT INTO Parish.ParishVideo (ParishId, Title, Kind, SortOrder, PublishedOn, VideoUrl) VALUES (@p, N'ZZ-TEST Homily A sort 5 (newer)', 1, 5, SYSUTCDATETIME(), N'https://example.com/a');
INSERT INTO Parish.ParishVideo (ParishId, Title, Kind, SortOrder, PublishedOn, VideoUrl) VALUES (@p, N'ZZ-TEST Homily B sort 2 (older)', 1, 2, DATEADD(DAY, -1, SYSUTCDATETIME()), N'https://example.com/b');
EXEC Parish.usp_Livestream_Get @ParishId = @p, @UserId = @u;
ROLLBACK TRANSACTION;