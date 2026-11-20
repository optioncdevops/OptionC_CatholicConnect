-- Event: correction of script 151 (the effective status name). The list statement of Event.usp_Event_Manage reads its rows through a derived table that has no OrgId column, so the call
-- Event.fn_EffectiveStatusName(p.OrgId, p.StatusId, ...) failed with "Invalid column name 'OrgId'" (the get by id and the calendar were fine). The organisation is the one of the stored status row
-- itself, so the function no longer takes it:
--   * Event.fn_EffectiveStatusName(@StatusId, @StartsUtc, @EndsUtc) replaces the four parameter version (same rule as 151: a stored Planned or Ongoing follows the dates, anything else is shown as stored).
--   * The four calls (Event.usp_Event_Manage get and the two list statements, Event.usp_Calendar_Get) are rewritten with REPLACE on the live text, each found the expected number of times or the script
--     stops with an error. Re-runnable: a procedure that already uses the three parameter form is left alone.
-- Run ONLY against optionccom_ed, after 151. Run with sqlcmd -C -I -b -d optionccom_ed.
GO
CREATE OR ALTER FUNCTION Event.fn_EffectiveStatusName (@StatusId int, @StartsUtc datetime2(0), @EndsUtc datetime2(0))
RETURNS nvarchar(50)
AS
BEGIN
    DECLARE @Name nvarchar(50), @Key tinyint, @OrgId int, @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    SELECT @Name = s.Name, @Key = s.SystemKey, @OrgId = s.OrgId FROM Event.SupportData AS s WHERE s.Id = @StatusId;

    IF @Key IN (2, 3)
        RETURN ISNULL((SELECT TOP (1) s.Name FROM Event.SupportData AS s
                       WHERE s.OrgId = @OrgId AND s.NodeId = 4 AND s.SystemKey = CASE WHEN @EndsUtc < @Now THEN 1 WHEN @StartsUtc > @Now THEN 2 ELSE 3 END), @Name);

    RETURN @Name;
END;
GO
DECLARE @Patch TABLE (Position int IDENTITY(1, 1), ProcName nvarchar(200) NOT NULL, Guard nvarchar(200) NOT NULL, OldText nvarchar(max) NOT NULL, NewText nvarchar(max) NOT NULL, Expected int NOT NULL);
INSERT INTO @Patch (ProcName, Guard, OldText, NewText, Expected) VALUES
    (N'Event.usp_Event_Manage', N'fn_EffectiveStatusName(e.StatusId', N'Event.fn_EffectiveStatusName(p.OrgId, p.StatusId, p.StartsAtUtc, p.EndsAtUtc)', N'Event.fn_EffectiveStatusName(p.StatusId, p.StartsAtUtc, p.EndsAtUtc)', 1),
    (N'Event.usp_Event_Manage', N'fn_EffectiveStatusName(e.StatusId', N'Event.fn_EffectiveStatusName(e.OrgId, e.StatusId, e.StartsAtUtc, e.EndsAtUtc)', N'Event.fn_EffectiveStatusName(e.StatusId, e.StartsAtUtc, e.EndsAtUtc)', 2),
    (N'Event.usp_Calendar_Get', N'fn_EffectiveStatusName(e.StatusId', N'Event.fn_EffectiveStatusName(e.OrgId, e.StatusId, e.StartsAtUtc, e.EndsAtUtc)', N'Event.fn_EffectiveStatusName(e.StatusId, e.StartsAtUtc, e.EndsAtUtc)', 1);

DECLARE @Names TABLE (Position int IDENTITY(1, 1), ProcName nvarchar(200) NOT NULL);
INSERT INTO @Names (ProcName) SELECT DISTINCT ProcName FROM @Patch ORDER BY ProcName;

DECLARE @Position int = 1, @ProcName nvarchar(200), @Definition nvarchar(max), @Guard nvarchar(200), @Step int, @Steps int, @Old nvarchar(max), @New nvarchar(max), @Expected int, @Sql nvarchar(max), @Start int;
WHILE @Position <= (SELECT COUNT(*) FROM @Names)
BEGIN
    SELECT @ProcName = ProcName FROM @Names WHERE Position = @Position;
    SET @Definition = OBJECT_DEFINITION(OBJECT_ID(@ProcName));
    IF @Definition IS NULL THROW 50000, N'A procedure of script 152 does not exist: run the earlier Event scripts first.', 1;
    SELECT TOP (1) @Guard = Guard FROM @Patch WHERE ProcName = @ProcName ORDER BY Position;

    IF CHARINDEX(@Guard, @Definition) = 0
    BEGIN
        SELECT @Step = MIN(Position), @Steps = MAX(Position) FROM @Patch WHERE ProcName = @ProcName;
        WHILE @Step <= @Steps
        BEGIN
            SELECT @Old = OldText, @New = NewText, @Expected = Expected FROM @Patch WHERE Position = @Step AND ProcName = @ProcName;
            IF @@ROWCOUNT = 1
            BEGIN
                IF (LEN(@Definition + N'x') - LEN(REPLACE(@Definition, @Old, N'') + N'x')) / LEN(@Old) <> @Expected
                    THROW 50000, N'Script 152 found a different number of places than expected; the live definition differs from script 151.', 1;
                SET @Definition = REPLACE(@Definition, @Old, @New);
            END;
            SET @Step += 1;
        END;
        SET @Start = CASE WHEN LEFT(@Definition, 6) = N'CREATE' THEN 1 ELSE PATINDEX(N'%' + NCHAR(10) + N'CREATE%', @Definition) + 1 END;
        SET @Sql = STUFF(@Definition, @Start, LEN(N'CREATE'), N'ALTER');
        EXEC sys.sp_executesql @Sql;
    END;
    SET @Position += 1;
END;
GO
