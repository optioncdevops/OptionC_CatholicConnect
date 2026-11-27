-- Event: budget categories are cost types (test report 2026-11-19, issue 14: "Budget category uses event categories ... Conference, Festival, Fundraiser, Retreat instead of cost types such as Food or Venue").
-- A budget line took its category from the event categories (Event.SupportData node 2). It now has its own list, node 9 "Budget Category", managed like the other lists (menu feature 42
-- "Budget Categories", /budget-categories) and seeded for an organisation the first time it is read with: Venue, Food And Drink, Printing And Signage, Equipment Hire, Decorations,
-- Transport, Marketing, Speakers And Entertainment, Accommodation, Insurance, Other.
--   * CK_SupportData_NodeId allows 1 to 9.
--   * Event.usp_SupportData_Manage accepts node 9 and seeds it. Event.usp_Budget_Manage reads, checks and seeds node 9 instead of node 2 (add, update and the form options).
--       Both live definitions (the latest ones: 105 and 113 and nothing later) are patched with REPLACE instead of being copied: exact texts, each found the expected number of times, or the script stops
--       with an error; nothing else changes. Re-runnable: a procedure that already shows node 9 is left alone.
--   * Existing budget lines keep their label: for each category in use by a budget line the same name is added to node 9 of the organisation and the line points to it.
--   * Event.ModuleFeature 42 "Budget Categories" (Kind 1, /budget-categories) sits in the Setup group after Task Categories; the later items move down by one (only the first time).
-- The Event menu rows are also written by scripts 104, 106 and 145: run 106 and 145 again after this script only together with a re-run of this one.
-- Run ONLY against optionccom_ed, after 105, 113 and 145. Run with sqlcmd -C -I -b -d optionccom_ed.
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SupportData_NodeId' AND parent_object_id = OBJECT_ID(N'Event.SupportData') AND definition NOT LIKE N'%(9)%')
    ALTER TABLE Event.SupportData DROP CONSTRAINT CK_SupportData_NodeId;
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_SupportData_NodeId' AND parent_object_id = OBJECT_ID(N'Event.SupportData'))
    ALTER TABLE Event.SupportData WITH CHECK ADD CONSTRAINT CK_SupportData_NodeId CHECK (NodeId BETWEEN 1 AND 9);
GO
-- The two procedures.
DECLARE @Patch TABLE (Position int IDENTITY(1, 1), ProcName nvarchar(200) NOT NULL, Guard nvarchar(200) NOT NULL, OldText nvarchar(max) NOT NULL, NewText nvarchar(max) NOT NULL, Expected int NOT NULL);
DECLARE @Seed nvarchar(max) = N'(N''Venue''), (N''Food And Drink''), (N''Printing And Signage''), (N''Equipment Hire''), (N''Decorations''), (N''Transport''), (N''Marketing''), (N''Speakers And Entertainment''), (N''Accommodation''), (N''Insurance''), (N''Other'')';
INSERT INTO @Patch (ProcName, Guard, OldText, NewText, Expected) VALUES
    (N'Event.usp_SupportData_Manage', N'(9, N''Venue'')', N'@NodeId NOT IN (1, 2, 3, 4, 5, 6, 7, 8)', N'@NodeId NOT IN (1, 2, 3, 4, 5, 6, 7, 8, 9)', 1),
    (N'Event.usp_SupportData_Manage', N'(9, N''Venue'')', N'(8, N''Student'')', N'(8, N''Student''),' + NCHAR(13) + NCHAR(10) + N'                        (9, N''Venue''), (9, N''Food And Drink''), (9, N''Printing And Signage''), (9, N''Equipment Hire''), (9, N''Decorations''), (9, N''Transport''),'
        + NCHAR(13) + NCHAR(10) + N'                        (9, N''Marketing''), (9, N''Speakers And Entertainment''), (9, N''Accommodation''), (9, N''Insurance''), (9, N''Other'')', 1),
    (N'Event.usp_Budget_Manage', N'NodeId = 9', N'NodeId = 2', N'NodeId = 9', 6),
    (N'Event.usp_Budget_Manage', N'NodeId = 9', N'VALUES (@ParishId, 2);', N'VALUES (@ParishId, 9);', 1),
    (N'Event.usp_Budget_Manage', N'NodeId = 9', N'SELECT @ParishId, 2, d.Name', N'SELECT @ParishId, 9, d.Name', 1),
    (N'Event.usp_Budget_Manage', N'NodeId = 9', N'FROM (VALUES (N''Fundraiser''), (N''Retreat''), (N''Festival''), (N''Conference'')) AS d (Name)', N'FROM (VALUES ' + @Seed + N') AS d (Name)', 1);

DECLARE @Names TABLE (Position int IDENTITY(1, 1), ProcName nvarchar(200) NOT NULL);
INSERT INTO @Names (ProcName) SELECT DISTINCT ProcName FROM @Patch ORDER BY ProcName;

DECLARE @Position int = 1, @ProcName nvarchar(200), @Definition nvarchar(max), @Guard nvarchar(200), @Step int, @Steps int, @Old nvarchar(max), @New nvarchar(max), @Expected int, @Sql nvarchar(max);
WHILE @Position <= (SELECT COUNT(*) FROM @Names)
BEGIN
    SELECT @ProcName = ProcName FROM @Names WHERE Position = @Position;
    SET @Definition = OBJECT_DEFINITION(OBJECT_ID(@ProcName));
    IF @Definition IS NULL THROW 50000, N'A procedure of script 150 does not exist: run the earlier Event scripts first.', 1;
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
                    THROW 50000, N'Script 150 found a different number of places than expected; the live definition differs from the earlier scripts.', 1;
                SET @Definition = REPLACE(@Definition, @Old, @New);
            END;
            SET @Step += 1;
        END;
        SET @Sql = STUFF(@Definition, CHARINDEX(N'CREATE', @Definition), LEN(N'CREATE'), N'ALTER');
        EXEC sys.sp_executesql @Sql;
    END;
    SET @Position += 1;
END;
GO
-- Existing budget lines keep their label: the category names in use are added to node 9 and the lines are pointed at them.
INSERT INTO Event.SupportData (OrgId, NodeId, Name)
SELECT DISTINCT c.OrgId, 9, c.Name
FROM Event.Budget AS b
INNER JOIN Event.SupportData AS c ON c.Id = b.CategoryId AND c.NodeId = 2
WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = c.OrgId AND s.NodeId = 9 AND s.Name = c.Name);

UPDATE b
SET CategoryId = n.Id
FROM Event.Budget AS b
INNER JOIN Event.SupportData AS c ON c.Id = b.CategoryId AND c.NodeId = 2
INNER JOIN Event.SupportData AS n ON n.OrgId = c.OrgId AND n.NodeId = 9 AND n.Name = c.Name;
GO
-- The menu entry (after Task Categories, SortOrder 30; everything from 31 on moves down by one, once).
IF NOT EXISTS (SELECT 1 FROM Event.ModuleFeature WHERE Id = 42)
BEGIN
    UPDATE Event.ModuleFeature SET SortOrder = SortOrder + 1 WHERE SortOrder >= 31;
    INSERT INTO Event.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive)
    VALUES (42, NULL, N'Budget Categories', 1, N'/budget-categories', N'Wallet', 31, 1);
END;
GO
