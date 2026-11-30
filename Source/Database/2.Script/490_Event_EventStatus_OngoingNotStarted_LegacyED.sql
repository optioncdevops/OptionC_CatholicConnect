-- Event: setting an event to Ongoing before it has started is refused (owner request 2026-11-26: "if a Planned event is moved to Ongoing while it is in the future, show a toast").
-- Run ONLY against optionccom_ed, after 107 and 151/152. Safe to run more than once (it changes the definition only when the check is missing). Run with sqlcmd -C -I -b -d optionccom_ed.
--   * Event.usp_Event_Manage ActionId 6 (set status): after the existing check "an event that has not started cannot be Completed" (Result -7), a new check answers Result -12 when the
--     chosen status has SystemKey 3 (Ongoing) and the event starts after now. EventService maps -12 to 422 "An Event Cannot Be Set To Ongoing Before It Has Started.".
--   Nothing else changes.

DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Event_Manage'));
DECLARE @Old nvarchar(max) = N'IF @CurrentStartsUtc > @Now AND EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END
';
DECLARE @New nvarchar(max) = @Old + N'
            IF @CurrentStartsUtc > @Now AND EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 3)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END
';
DECLARE @Start int, @Sql nvarchar(max);

IF @Definition IS NULL
    THROW 50000, N'Event.usp_Event_Manage does not exist: run the earlier Event scripts first.', 1;

IF CHARINDEX(N'SELECT -12 AS Result', @Definition) = 0
BEGIN
    SET @Old = REPLACE(@Old, NCHAR(13) + NCHAR(10), NCHAR(10));
    SET @New = REPLACE(@New, NCHAR(13) + NCHAR(10), NCHAR(10));
    SET @Definition = REPLACE(@Definition, NCHAR(13) + NCHAR(10), NCHAR(10));
    IF (LEN(@Definition + N'x') - LEN(REPLACE(@Definition, @Old, N'') + N'x')) / LEN(@Old) <> 1
        THROW 50000, N'Script 490 found a different number of places than expected; the live definition differs from the earlier scripts.', 1;
    SET @Definition = REPLACE(@Definition, @Old, @New);
    SET @Start = CASE WHEN LEFT(@Definition, 6) = N'CREATE' THEN 1 ELSE PATINDEX(N'%' + NCHAR(10) + N'CREATE%', @Definition) + 1 END;
    SET @Sql = STUFF(@Definition, @Start, LEN(N'CREATE'), N'ALTER');
    EXEC sys.sp_executesql @Sql;
END;
GO
