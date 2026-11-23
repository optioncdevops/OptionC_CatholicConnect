-- Event: one meaning of "funds raised" (test report 2026-11-19, issue 13: "Budgets shows Fund Raised 10,000 USD (the sponsor); Donations shows 0.00 USD").
-- The rule, now the same on every page: funds raised = the donations received (Event.Donation) + the cash sponsorships (Event.Sponsor, DonationType 1, not deleted). A pledge is a promise and
-- stays out of it. The Budgets page and the dashboard income cards already counted both; the event cards of the dashboard (Event.usp_Dashboard_Get, result set 6, CollectedAmount) counted
-- the donations only. This script changes exactly that: CollectedAmount adds the cash sponsorships of the event through a second OUTER APPLY (an index seek on the sponsors of the event).
-- The live definition (the latest one: scripts 120, 137 and 143 and nothing later) is patched with REPLACE instead of being copied: two exact texts, each found exactly once, or the script
-- stops with an error; nothing else in the procedure changes. Re-runnable: it does nothing when the sponsorship term is already there.
-- The Donations page and the Budgets page get the same figures from the API (QueryText.EventFunds, no script needed).
-- Run ONLY against optionccom_ed, after 143. Run with sqlcmd -C -I -b -d optionccom_ed.
GO
DECLARE @Name nvarchar(200) = N'Event.usp_Dashboard_Get';
DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(@Name));
IF @Definition IS NULL THROW 50000, N'Event.usp_Dashboard_Get does not exist: run the dashboard scripts first.', 1;

IF CHARINDEX(N'ISNULL(sp.Total, 0)', @Definition) = 0
BEGIN
    DECLARE @OldCollected nvarchar(max) = N'CAST(ISNULL(dn.Total, 0) AS decimal(18, 2)) AS CollectedAmount,';
    DECLARE @NewCollected nvarchar(max) = N'CAST(ISNULL(dn.Total, 0) + ISNULL(sp.Total, 0) AS decimal(18, 2)) AS CollectedAmount,';
    DECLARE @OldApply nvarchar(max) = N'OUTER APPLY (SELECT SUM(d.Amount) AS Total FROM Event.Donation AS d WHERE d.EventId = e.Id) AS dn';
    DECLARE @NewApply nvarchar(max) = @OldApply + NCHAR(13) + NCHAR(10)
        + N'    OUTER APPLY (SELECT SUM(s.Amount) AS Total FROM Event.Sponsor AS s WHERE s.EventId = e.Id AND s.IsDeleted = 0 AND s.DonationType = 1) AS sp';

    IF (LEN(@Definition + N'x') - LEN(REPLACE(@Definition, @OldCollected, N'') + N'x')) / LEN(@OldCollected) <> 1
       OR (LEN(@Definition + N'x') - LEN(REPLACE(@Definition, @OldApply, N'') + N'x')) / LEN(@OldApply) <> 1
        THROW 50000, N'Script 149 expected exactly one CollectedAmount column and one donation total in Event.usp_Dashboard_Get; the live definition differs from scripts 137 and 143.', 1;

    DECLARE @Sql nvarchar(max) = REPLACE(REPLACE(@Definition, @OldCollected, @NewCollected), @OldApply, @NewApply);
    -- The definition may start with comment lines that contain the word CREATE: the statement starts at the first line that begins with it.
    DECLARE @Start int = CASE WHEN LEFT(@Sql, 6) = N'CREATE' THEN 1 ELSE PATINDEX(N'%' + NCHAR(10) + N'CREATE%', @Sql) + 1 END;
    SET @Sql = STUFF(@Sql, @Start, LEN(N'CREATE'), N'ALTER');
    EXEC sys.sp_executesql @Sql;
END;
GO
