-- Check of 158_Diocese_BishopMessage_Version.sql and 159_Diocese_TimeZone_BishopMessage_V2.sql: every ActionId of Diocese.usp_BishopMessage_Manage (save, unchanged, conflict, missing expected
-- version, restore, already current, not found, list with UTC bounds, get version, get current, time zone) and Diocese.usp_DioceseTimeZone_Manage, inside one transaction that is rolled back, so
-- the database is left as it was. Run with sqlcmd -C -I -b -i against optionccom_parish. Expected results are in the PRINT lines.
-- Not covered here (needs two connections at the same time): the concurrent first save and the concurrent edit; see the two-session check at the end of this file.
SET NOCOUNT ON;
SELECT 'versions' AS What, COUNT(*) AS N FROM Diocese.BishopMessageVersion;
SELECT 'messages' AS What, COUNT(*) AS N FROM Diocese.BishopMessage;
DECLARE @d int = (SELECT TOP 1 Id FROM dbo.Diocese ORDER BY Id);
DECLARE @u int = (SELECT TOP 1 Id FROM dbo.UserDetails WHERE DioceseId = @d AND IsDeleted = 0 ORDER BY Id);
-- Runs before the transaction on purpose: the procedure sets XACT_ABORT ON, so its THROW would make an outer transaction uncommittable. It writes nothing.
PRINT 'save without an expected version (expect error 50002)';
BEGIN TRY
    EXEC Diocese.usp_BishopMessage_Manage @ActionId = 2, @DioceseId = @d, @Message = N'<p>No expected.</p>', @CreatedBy = @u, @UpdatedBy = @u, @ChangeSummary = N'none';
    PRINT 'FAIL: no error';
END TRY
BEGIN CATCH
    PRINT CONCAT('ok: error ', ERROR_NUMBER());
END CATCH
BEGIN TRANSACTION;
DECLARE @cur int = ISNULL((SELECT MAX(VersionNo) FROM Diocese.BishopMessageVersion WHERE DioceseId = @d), 0);


PRINT 'save1 (first or edit), expected = the current version (expect 1)';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 2, @DioceseId = @d, @Message = N'<p>Peace be with you.</p>', @CreatedBy = @u, @UpdatedBy = @u, @ChangeSummary = N'test one', @ExpectedVersionNo = @cur;
SET @cur += 1;
PRINT 'save same text (expect 2)';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 2, @DioceseId = @d, @Message = N'<p>Peace be with you.</p>', @CreatedBy = @u, @UpdatedBy = @u, @ChangeSummary = N'dup', @ExpectedVersionNo = @cur;
PRINT 'save changed (expect 1)';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 2, @DioceseId = @d, @Message = N'<p>Peace be with you all.</p>', @CreatedBy = @u, @UpdatedBy = @u, @ChangeSummary = N'test two', @ExpectedVersionNo = @cur;
SET @cur += 1;
DECLARE @max int = (SELECT MAX(VersionNo) FROM Diocese.BishopMessageVersion WHERE DioceseId = @d);
PRINT CONCAT('latest version is ', @max, ' and the test expects ', @cur, ' (must be equal)');
PRINT 'save with a stale expected version (expect 3)';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 2, @DioceseId = @d, @Message = N'<p>Stale.</p>', @UpdatedBy = @u, @ExpectedVersionNo = 0;
PRINT 'save with expected 0 while versions exist (expect 3, the check also holds for 0)';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 2, @DioceseId = @d, @Message = N'<p>Zero.</p>', @UpdatedBy = @u, @ExpectedVersionNo = 0;
PRINT 'duplicate version numbers (expect 0 rows)';
SELECT DioceseId, VersionNo, COUNT(*) AS N FROM Diocese.BishopMessageVersion WHERE DioceseId = @d GROUP BY DioceseId, VersionNo HAVING COUNT(*) > 1;
PRINT 'restore version of text one';
DECLARE @one int = (SELECT TOP 1 VersionNo FROM Diocese.BishopMessageVersion WHERE DioceseId = @d AND Message = N'<p>Peace be with you.</p>' ORDER BY VersionNo);
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 5, @DioceseId = @d, @UpdatedBy = @u, @VersionNo = @one, @ExpectedVersionNo = @max, @ChangeSummary = N'restored';
PRINT 'restore again (expect 4 already current)';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 5, @DioceseId = @d, @UpdatedBy = @u, @VersionNo = @one;
PRINT 'restore missing (expect 2)';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 5, @DioceseId = @d, @UpdatedBy = @u, @VersionNo = 99999;
PRINT 'list';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 3;
PRINT 'list with UTC bounds: from now minus one hour (inclusive) to now plus one hour (exclusive), expect the versions of this test';
DECLARE @from datetime2(3) = DATEADD(HOUR, -1, SYSUTCDATETIME());
DECLARE @to datetime2(3) = DATEADD(HOUR, 1, SYSUTCDATETIME());
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 50, @UpdatedFromUtc = @from, @UpdatedToUtc = @to;
PRINT 'list with an upper bound in the past (expect 0 rows, total 0)';
DECLARE @past datetime2(3) = DATEADD(HOUR, -1, SYSUTCDATETIME());
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 3, @DioceseId = @d, @PageNumber = 1, @PageSize = 50, @UpdatedFromUtc = NULL, @UpdatedToUtc = @past;
PRINT 'get version';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 4, @DioceseId = @d, @VersionNo = @one;
PRINT 'get current';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 1, @DioceseId = @d;

PRINT 'time zone of the diocese (ActionId 6: one row, NULL until configured)';
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 6, @DioceseId = @d;
PRINT 'save an unsupported zone (expect 2) and a supported one (expect 1)';
EXEC Diocese.usp_DioceseTimeZone_Manage @ActionId = 2, @DioceseId = @d, @TimeZoneId = N'Asia/Kolkata', @UpdatedBy = @u;
EXEC Diocese.usp_DioceseTimeZone_Manage @ActionId = 2, @DioceseId = @d, @TimeZoneId = N'America/Chicago', @UpdatedBy = @u;
PRINT 'read back (expect America/Chicago, from both procedures)';
EXEC Diocese.usp_DioceseTimeZone_Manage @ActionId = 1, @DioceseId = @d;
EXEC Diocese.usp_BishopMessage_Manage @ActionId = 6, @DioceseId = @d;
PRINT 'the check constraint refuses an unsupported zone written directly (expect an error)';
BEGIN TRY
    UPDATE dbo.Diocese SET TimeZoneId = N'Europe/London' WHERE Id = @d;
    PRINT 'FAIL: no error';
END TRY
BEGIN CATCH
    PRINT CONCAT('ok: error ', ERROR_NUMBER());
END CATCH
ROLLBACK TRANSACTION;
SELECT 'versions after rollback' AS What, COUNT(*) AS N FROM Diocese.BishopMessageVersion;

-- Two-session check (run by hand, then clean up): in session 1 run BEGIN TRANSACTION and EXEC the save with @ExpectedVersionNo = 0 for a diocese that has no message and
-- do not commit; in session 2 run the same save. Session 2 waits on the application lock 'Diocese.BishopMessage:{DioceseId}' (it does not insert a second version 1). After
-- session 1 commits, session 2 answers Result 3 (conflict) and the table holds exactly one version 1.
