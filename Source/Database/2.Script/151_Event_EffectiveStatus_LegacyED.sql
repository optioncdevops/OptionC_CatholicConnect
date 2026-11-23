-- Event: the status of an event follows its dates (test report 2026-11-19, issue 2: "Events > Ongoing lists 'test' (status Planned); 'Dev Test Event' (status Ongoing) shows as Upcoming. The demo event
-- stayed Planned after its start time"). The Ongoing, Upcoming and Past tabs are computed from the dates and the clock, while the status was whatever someone last chose, so the two disagreed.
-- The rule from now on: Planned, Ongoing and Completed are the life cycle of an event and follow the dates; Cancelled, and any status the organisation added itself, is a manual choice that is shown as set.
--   * Event.SupportData.SystemKey (script 081) gets three more keys on node 4 (Status): 2 Planned, 3 Ongoing, 4 Cancelled (1 Completed already). A keyed status can be renamed but not deleted.
--       Existing rows named Planned, Ongoing or Cancelled are keyed here; new organisations get the keys from the seed (the two seed texts below).
--   * Event.fn_EffectiveStatusName(@OrgId, @StatusId, @StartsUtc, @EndsUtc): the name to show. A stored status with key 2 or 3 is replaced by the status of the dates: not started = key 2 (Planned),
--       started and not ended = key 3 (Ongoing), ended = key 1 (Completed); any other stored status (Completed, Cancelled, a custom one) is shown as stored. When the organisation has no row for the
--       status of the dates (it deleted a custom copy before the keys existed) the stored name is shown.
--   * StatusName of Event.usp_Event_Manage (get by id, and the two list statements of ActionId 5) and of Event.usp_Calendar_Get is the effective name, so every screen that shows a status shows the
--       one the tabs agree with. IsCompleted and the Completed lock are NOT changed: they still follow the stored status (Completed is a lock someone sets and can undo); an ended event reads Completed
--       in the status column and is locked once it is closed.
--   * Event.usp_Event_Manage ActionId 9 (form options) returns SystemKey with each status, so the screen can offer Complete, Cancel and Reopen and not the automatic ones.
-- Event.usp_Event_Manage, Event.usp_Calendar_Get and Event.usp_SupportData_Manage are patched with REPLACE on the live text (exact texts, each found the expected number of times, or the script stops with
-- an error; nothing else changes). Re-runnable: a procedure that already calls the function is left alone.
-- Run ONLY against optionccom_ed, after 081 (through 105), 146 and 148. Run with sqlcmd -C -I -b -d optionccom_ed.
GO
UPDATE Event.SupportData SET SystemKey = 2 WHERE NodeId = 4 AND Name = N'Planned' AND SystemKey IS NULL;
UPDATE Event.SupportData SET SystemKey = 3 WHERE NodeId = 4 AND Name = N'Ongoing' AND SystemKey IS NULL;
UPDATE Event.SupportData SET SystemKey = 4 WHERE NodeId = 4 AND Name = N'Cancelled' AND SystemKey IS NULL;
GO
CREATE OR ALTER FUNCTION Event.fn_EffectiveStatusName (@OrgId int, @StatusId int, @StartsUtc datetime2(0), @EndsUtc datetime2(0))
RETURNS nvarchar(50)
AS
BEGIN
    DECLARE @Name nvarchar(50), @Key tinyint, @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    SELECT @Name = s.Name, @Key = s.SystemKey FROM Event.SupportData AS s WHERE s.Id = @StatusId;

    IF @Key IN (2, 3)
        RETURN ISNULL((SELECT TOP (1) s.Name FROM Event.SupportData AS s
                       WHERE s.OrgId = @OrgId AND s.NodeId = 4 AND s.SystemKey = CASE WHEN @EndsUtc < @Now THEN 1 WHEN @StartsUtc > @Now THEN 2 ELSE 3 END), @Name);

    RETURN @Name;
END;
GO
DECLARE @Patch TABLE (Position int IDENTITY(1, 1), ProcName nvarchar(200) NOT NULL, Guard nvarchar(200) NOT NULL, OldText nvarchar(max) NOT NULL, NewText nvarchar(max) NOT NULL, Expected int NOT NULL);
DECLARE @KeyCase nvarchar(max) = N'CASE WHEN d.NodeId = 4 AND d.Name = N''Completed'' THEN CAST(1 AS tinyint) END';
DECLARE @NewKeyCase nvarchar(max) = N'CASE WHEN d.NodeId = 4 THEN CASE d.Name WHEN N''Completed'' THEN CAST(1 AS tinyint) WHEN N''Planned'' THEN CAST(2 AS tinyint) WHEN N''Ongoing'' THEN CAST(3 AS tinyint) WHEN N''Cancelled'' THEN CAST(4 AS tinyint) END END';
INSERT INTO @Patch (ProcName, Guard, OldText, NewText, Expected) VALUES
    -- the list statements (dynamic text, the alias p) first, then the get and the list with the alias e
    (N'Event.usp_Event_Manage', N'fn_EffectiveStatusName', N'p.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,', N'p.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, Event.fn_EffectiveStatusName(p.OrgId, p.StatusId, p.StartsAtUtc, p.EndsAtUtc) AS StatusName,', 1),
    (N'Event.usp_Event_Manage', N'fn_EffectiveStatusName', N'e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,', N'e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, Event.fn_EffectiveStatusName(e.OrgId, e.StatusId, e.StartsAtUtc, e.EndsAtUtc) AS StatusName,', 2),
    (N'Event.usp_Event_Manage', N'fn_EffectiveStatusName', @KeyCase, @NewKeyCase, 1),
    (N'Event.usp_Event_Manage', N'fn_EffectiveStatusName', N'SELECT TOP (500) s.Id, s.Name, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted FROM Event.SupportData AS s', N'SELECT TOP (500) s.Id, s.Name, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted, s.SystemKey FROM Event.SupportData AS s', 1),
    (N'Event.usp_Calendar_Get', N'fn_EffectiveStatusName', N's.Name AS StatusName,', N'Event.fn_EffectiveStatusName(e.OrgId, e.StatusId, e.StartsAtUtc, e.EndsAtUtc) AS StatusName,', 1),
    (N'Event.usp_SupportData_Manage', N'WHEN N''Cancelled'' THEN CAST(4', @KeyCase, @NewKeyCase, 1);

DECLARE @Names TABLE (Position int IDENTITY(1, 1), ProcName nvarchar(200) NOT NULL);
INSERT INTO @Names (ProcName) SELECT DISTINCT ProcName FROM @Patch ORDER BY ProcName;

DECLARE @Position int = 1, @ProcName nvarchar(200), @Definition nvarchar(max), @Guard nvarchar(200), @Step int, @Steps int, @Old nvarchar(max), @New nvarchar(max), @Expected int, @Sql nvarchar(max), @Start int;
WHILE @Position <= (SELECT COUNT(*) FROM @Names)
BEGIN
    SELECT @ProcName = ProcName FROM @Names WHERE Position = @Position;
    SET @Definition = OBJECT_DEFINITION(OBJECT_ID(@ProcName));
    IF @Definition IS NULL THROW 50000, N'A procedure of script 151 does not exist: run the earlier Event scripts first.', 1;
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
                    THROW 50000, N'Script 151 found a different number of places than expected; the live definition differs from the earlier scripts.', 1;
                SET @Definition = REPLACE(@Definition, @Old, @New);
            END;
            SET @Step += 1;
        END;
        -- The statement starts at the first line that begins with CREATE (a header comment may contain the word).
        SET @Start = CASE WHEN LEFT(@Definition, 6) = N'CREATE' THEN 1 ELSE PATINDEX(N'%' + NCHAR(10) + N'CREATE%', @Definition) + 1 END;
        SET @Sql = STUFF(@Definition, @Start, LEN(N'CREATE'), N'ALTER');
        EXEC sys.sp_executesql @Sql;
    END;
    SET @Position += 1;
END;
GO
