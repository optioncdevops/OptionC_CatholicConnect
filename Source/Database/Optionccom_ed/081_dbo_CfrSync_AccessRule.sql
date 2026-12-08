-- CFR: a product can be enabled only when the organisation has that access (QA follow-up 2026-12-07): Event CFR needs Event Access (dbo.Organizations.IsEMSAccess = 1), Donor CFR needs DMS Access
-- (IsDMSAccess = 1). The rule itself is checked by the service (EDCommon CfrSyncService.UpdateCfrEnabledAsync, answer 422); this script only lets it, and the CFR tab, see the two flags:
--   dbo.usp_CfrSync_Manage  version 5 (text of 080): ActionId 1 (status), first result set, two more columns HasEventAccess and HasDonorAccess (bit, from dbo.Organizations).
-- ActionIds stay 1 to 5, no gap, no new one; no table, column or index changes; the plan does not change (the columns come from the row of the organisation the status already reads).
-- Depends on: 080. ONLY FOR optionccom_ed (run with sqlcmd -C -I -b -d optionccom_ed). The live text is patched with REPLACE after its count is checked (a different count stops the script; a procedure that
-- already holds the new text is left alone). Safe to run more than once. No secrets, no personal data.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

DECLARE @Old nvarchar(200) = N'CAST(ISNULL(c.IsDonorEnabled, 0) AS bit) AS IsDonorEnabled,',
        @New nvarchar(600) = N'CAST(ISNULL(c.IsDonorEnabled, 0) AS bit) AS IsDonorEnabled,
               CAST(ISNULL(o.IsEMSAccess, 0) AS bit) AS HasEventAccess,   -- 081: the access of the organisation, checked by the service before a product is enabled
               CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS HasDonorAccess,',
        @Def nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_CfrSync_Manage')), @Hits int, @At int;
SET @Hits = CASE WHEN CHARINDEX(N'AS HasEventAccess', @Def) > 0 THEN 0 ELSE (LEN(@Def) - LEN(REPLACE(@Def, @Old, N''))) / LEN(@Old) END;
IF @Hits = 0
    PRINT N'dbo.usp_CfrSync_Manage: already patched';
ELSE IF @Hits <> 1
    THROW 50081, 'A text was found a different number of times than expected: the procedure was changed since this script was written; nothing was patched.', 1;
ELSE
BEGIN
    SET @Def = REPLACE(@Def, @Old, @New);
    SET @At = CHARINDEX(N'PROCEDURE', @Def);
    SET @Def = N'CREATE OR ALTER ' + SUBSTRING(@Def, @At, LEN(@Def));
    EXEC sys.sp_executesql @Def;
    PRINT N'dbo.usp_CfrSync_Manage: patched (1 place)';
END
GO
