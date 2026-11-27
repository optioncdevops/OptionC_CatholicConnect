-- Event: the status list of the event form carries SystemKey again (owner report 2026-11-25: saving a new event said "Status Is Required."). Cause: the form takes the id of the Planned
-- status (SystemKey 2) from this list; script 151 added the column SystemKey to ActionId 9 (form options) of Event.usp_Event_Manage, but the live definition was re-created afterwards
-- without it, so the form found no Planned status and sent no status. Run ONLY against optionccom_ed, after 151. Safe to run more than once (it changes the definition only when the
-- column is missing). Run with sqlcmd -C -I -b -d optionccom_ed.
--   * Event.usp_Event_Manage ActionId 9: "AS IsCompleted FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 4" becomes "AS IsCompleted, s.SystemKey FROM ...". Nothing else changes.

DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Event_Manage'));
DECLARE @Old nvarchar(max) = N'AS IsCompleted FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 4';
DECLARE @New nvarchar(max) = N'AS IsCompleted, s.SystemKey FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 4';
DECLARE @Start int, @Sql nvarchar(max);

IF @Definition IS NULL
    THROW 50000, N'Event.usp_Event_Manage does not exist: run the earlier Event scripts first.', 1;

IF CHARINDEX(@Old, @Definition) > 0
BEGIN
    IF (LEN(@Definition + N'x') - LEN(REPLACE(@Definition, @Old, N'') + N'x')) / LEN(@Old) <> 1
        THROW 50000, N'Script 171 found a different number of places than expected; the live definition differs from the earlier scripts.', 1;
    SET @Definition = REPLACE(@Definition, @Old, @New);
    SET @Start = CASE WHEN LEFT(@Definition, 6) = N'CREATE' THEN 1 ELSE PATINDEX(N'%' + NCHAR(10) + N'CREATE%', @Definition) + 1 END;
    SET @Sql = STUFF(@Definition, @Start, LEN(N'CREATE'), N'ALTER');
    EXEC sys.sp_executesql @Sql;
END;
GO
