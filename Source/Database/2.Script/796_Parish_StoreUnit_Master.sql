-- Parish Store Master (owner request 2026-12-09): a Master tab on the Parish Store page with two sub-tabs, Category and Unit. The categories already belong to each parish; the units were a fixed list of
-- five rows shared by every parish. Now every parish owns its units: the five former system units (Box, Copy, Pair, Piece, Set) are copied to each parish, which edits, switches off and deletes them
-- like any unit it adds. This one script holds the whole change (units per parish, the copies, the item procedure, the menu and the store tax). Safe to run more than once, in any state it was left in.
-- Only for the Parish database (optionccom_parish). Depends on 485 (Parish.StoreUnit, Parish.StoreItem), 578 and 584 (the item index, the sales setting and the procedures). Run with sqlcmd -C -I -b.
--
-- Objects:
--   Parish.StoreUnit             Id widened from tinyint to int (the former system units keep 1 to 5 as the template for new parishes, a parish unit takes the next number of the sequence, from 100), Name
--                                nvarchar(30), ParishId (NULL = the template rows, never listed), IsActive (No hides the unit from the item form; Change Status works while items use the unit), audit columns.
--   Parish.StoreItem.UnitId      tinyint -> int (the foreign key and IX_StoreItem_List are dropped and created again with the same definition).
--   Parish.SeqStoreUnit          the ids of the parish units (START 100).
--   Parish.StoreUnitSeed         one row per parish that received its copies (made once: a unit a parish deletes does not come back).
--   Parish.usp_StoreUnit_EnsureDefaults  @ParishId: copies the template units to the parish once, moves the items of the parish to the copies (same name), writes the seed row; the existing parishes are done here.
--   Parish.usp_StoreUnit_Manage  @ActionId in ascending order with no gaps: 1 = insert (DefaultNumber.One), 2 = update (Two), 3 = delete (Three), 4 = get by id (Four), 5 = list (Five).
--       Result codes: insert answers the new id, 0 unknown parish, -99 the name is used by a unit of the parish; update answers 1 done, 0 not found in the parish, -5 a template row, -99 the name is used;
--       delete answers 1 done, 0 not found, -5 a template row, -4 items use the unit; get answers one row, list answers one page and then TotalCount. IsSystem is always 0.
--   Parish.usp_StoreItem_Manage  re-created from its live definition with text changes (the unit parameter is int; a unit must be an active unit of the parish, or the unit the item already has; the unit
--                                options run EnsureDefaults and list the active units of the parish by name), so the procedure of scripts 578 and 584 is not copied here.
--   Parish.ModuleFeature 309     the sidebar row "Master" is switched off (the Master is a tab of the Parish Store page; the row and its rights stay).
--   Parish.StoreSalesSetting.TaxRate  set to 0 (the Parish Store shows no tax and no discount; saved sales and orders keep what they were made with).
-- Indexes: PK_StoreUnit, UX_StoreUnit_System_Name (template names), UX_StoreUnit_Parish_Name (ParishId, Name), IX_StoreUnit_ParishId, PK_StoreUnitSeed. Plan check: every read seeks ParishId.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- 1. StoreUnit.Id and StoreItem.UnitId to int.
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'Parish.StoreUnit') AND name = N'Id' AND system_type_id = 48)
BEGIN
    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StoreItem_StoreUnit')
        ALTER TABLE Parish.StoreItem DROP CONSTRAINT FK_StoreItem_StoreUnit;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StoreItem_List' AND object_id = OBJECT_ID(N'Parish.StoreItem'))
        DROP INDEX IX_StoreItem_List ON Parish.StoreItem;

    ALTER TABLE Parish.StoreItem ALTER COLUMN UnitId int NULL;

    CREATE NONCLUSTERED INDEX IX_StoreItem_List ON Parish.StoreItem (ParishId, PublishStatus, Name, Id)
        INCLUDE (CategoryId, Code, ShortDescription, Quantity, UnitId, LowStockLevel, Price, IsFeatured, NewUntil, QuantityUpdatedAt)
        WHERE IsDeleted = 0;

    ALTER TABLE Parish.StoreUnit DROP CONSTRAINT PK_StoreUnit;
    ALTER TABLE Parish.StoreUnit ALTER COLUMN Id int NOT NULL;
    ALTER TABLE Parish.StoreUnit ADD CONSTRAINT PK_StoreUnit PRIMARY KEY CLUSTERED (Id);

    COMMIT TRANSACTION;
END
GO

-- 2. The columns, the sequence, the indexes and the foreign key.
IF OBJECT_ID(N'Parish.SeqStoreUnit', N'SO') IS NULL
    CREATE SEQUENCE Parish.SeqStoreUnit AS int START WITH 100 INCREMENT BY 1;
GO
IF COL_LENGTH(N'Parish.StoreUnit', N'ParishId') IS NULL
BEGIN
    ALTER TABLE Parish.StoreUnit ALTER COLUMN Name nvarchar(30) NOT NULL;
    ALTER TABLE Parish.StoreUnit ADD ParishId int NULL;
    ALTER TABLE Parish.StoreUnit ADD IsActive bit NOT NULL CONSTRAINT DF_StoreUnit_IsActive DEFAULT (1);
    ALTER TABLE Parish.StoreUnit ADD CreatedBy int NULL;
    ALTER TABLE Parish.StoreUnit ADD CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_StoreUnit_CreatedAt DEFAULT (SYSUTCDATETIME());
    ALTER TABLE Parish.StoreUnit ADD UpdatedBy int NULL;
    ALTER TABLE Parish.StoreUnit ADD UpdatedAt datetime2(3) NULL;
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_StoreUnit_Id')
    ALTER TABLE Parish.StoreUnit ADD CONSTRAINT DF_StoreUnit_Id DEFAULT (NEXT VALUE FOR Parish.SeqStoreUnit) FOR Id;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_StoreUnit_System_Name' AND object_id = OBJECT_ID(N'Parish.StoreUnit'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreUnit_System_Name ON Parish.StoreUnit (Name) WHERE ParishId IS NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_StoreUnit_Parish_Name' AND object_id = OBJECT_ID(N'Parish.StoreUnit'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_StoreUnit_Parish_Name ON Parish.StoreUnit (ParishId, Name) WHERE ParishId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StoreUnit_ParishId' AND object_id = OBJECT_ID(N'Parish.StoreUnit'))
    CREATE NONCLUSTERED INDEX IX_StoreUnit_ParishId ON Parish.StoreUnit (ParishId) INCLUDE (Name, IsActive);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StoreItem_StoreUnit')
    ALTER TABLE Parish.StoreItem ADD CONSTRAINT FK_StoreItem_StoreUnit FOREIGN KEY (UnitId) REFERENCES Parish.StoreUnit (Id);
GO

-- 3. The seed table, Parish.usp_StoreUnit_EnsureDefaults and the copies for every parish that exists now.
IF OBJECT_ID(N'Parish.StoreUnitSeed', N'U') IS NULL
    CREATE TABLE Parish.StoreUnitSeed
    (
        ParishId int          NOT NULL CONSTRAINT PK_StoreUnitSeed PRIMARY KEY,
        SeededAt datetime2(3) NOT NULL CONSTRAINT DF_StoreUnitSeed_SeededAt DEFAULT (SYSUTCDATETIME())
    );
GO

-- 3a. Parish.usp_StoreUnit_EnsureDefaults.
CREATE OR ALTER PROCEDURE Parish.usp_StoreUnit_EnsureDefaults
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF EXISTS (SELECT 1 FROM Parish.StoreUnitSeed WHERE ParishId = @ParishId)
        RETURN;

    IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        RETURN;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Another request may have done it while this one waited.
        IF NOT EXISTS (SELECT 1 FROM Parish.StoreUnitSeed WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId)
        BEGIN
            INSERT INTO Parish.StoreUnit (ParishId, Name, IsActive)
            SELECT @ParishId, s.Name, s.IsActive
            FROM Parish.StoreUnit AS s
            WHERE s.ParishId IS NULL
              AND NOT EXISTS (SELECT 1 FROM Parish.StoreUnit AS c WHERE c.ParishId = @ParishId AND c.Name = s.Name);

            UPDATE i
            SET i.UnitId = c.Id
            FROM Parish.StoreItem AS i
            INNER JOIN Parish.StoreUnit AS s ON s.Id = i.UnitId AND s.ParishId IS NULL
            INNER JOIN Parish.StoreUnit AS c ON c.ParishId = @ParishId AND c.Name = s.Name
            WHERE i.ParishId = @ParishId;

            INSERT INTO Parish.StoreUnitSeed (ParishId) VALUES (@ParishId);
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

-- 3b. The copies for every parish that exists now (set based, one pass).
IF EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM Parish.StoreUnitSeed AS d WHERE d.ParishId = p.Id))
BEGIN
    BEGIN TRANSACTION;

    DECLARE @todo TABLE (ParishId int PRIMARY KEY);
    INSERT INTO @todo (ParishId)
    SELECT p.Id FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND NOT EXISTS (SELECT 1 FROM Parish.StoreUnitSeed AS d WHERE d.ParishId = p.Id);

    INSERT INTO Parish.StoreUnit (ParishId, Name, IsActive)
    SELECT t.ParishId, s.Name, s.IsActive
    FROM @todo AS t
    CROSS JOIN Parish.StoreUnit AS s
    WHERE s.ParishId IS NULL
      AND NOT EXISTS (SELECT 1 FROM Parish.StoreUnit AS c WHERE c.ParishId = t.ParishId AND c.Name = s.Name);

    UPDATE i
    SET i.UnitId = c.Id
    FROM Parish.StoreItem AS i
    INNER JOIN @todo AS t ON t.ParishId = i.ParishId
    INNER JOIN Parish.StoreUnit AS s ON s.Id = i.UnitId AND s.ParishId IS NULL
    INNER JOIN Parish.StoreUnit AS c ON c.ParishId = i.ParishId AND c.Name = s.Name;

    INSERT INTO Parish.StoreUnitSeed (ParishId) SELECT ParishId FROM @todo;

    COMMIT TRANSACTION;
END
GO

-- 4. Parish.usp_StoreUnit_Manage: the units of the parish only; Change Status works while items use the unit.
CREATE OR ALTER PROCEDURE Parish.usp_StoreUnit_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int          = NULL,
    @Id             int          = NULL,
    @Name           nvarchar(30) = NULL,
    @IsActive       bit          = NULL,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         nvarchar(30) = NULL,
    @SortBy         nvarchar(50) = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The name without the spaces around it and with one space between words.
    SET @Name = REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Name)), N' ', NCHAR(1) + NCHAR(2)), NCHAR(2) + NCHAR(1), N''), NCHAR(1) + NCHAR(2), N' ');

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        EXEC Parish.usp_StoreUnit_EnsureDefaults @ParishId = @ParishId;

        IF EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Name = @Name AND ParishId = @ParishId)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        BEGIN TRY
            DECLARE @NewId TABLE (Id int);
            INSERT INTO Parish.StoreUnit (ParishId, Name, IsActive, CreatedBy)
            OUTPUT inserted.Id INTO @NewId (Id)
            VALUES (@ParishId, @Name, ISNULL(@IsActive, 1), @UserId);
            SELECT Id AS Result FROM @NewId;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreUnit%'
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @Id AND ParishId IS NULL)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END;

        IF NOT EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @Id AND ParishId = @ParishId)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        IF EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Name = @Name AND ParishId = @ParishId AND Id <> @Id)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        BEGIN TRY
            -- UpdatedBy and UpdatedAt change only when a value really changes.
            UPDATE Parish.StoreUnit
            SET Name = @Name, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId
              AND EXISTS (SELECT @Name, ISNULL(@IsActive, IsActive) EXCEPT SELECT Name, IsActive);
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_StoreUnit%'
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @Id AND ParishId IS NULL)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END;

        IF NOT EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @Id AND ParishId = @ParishId)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END;

        -- Any item row of the parish, a deleted one too: the foreign key keeps the unit.
        IF EXISTS (SELECT 1 FROM Parish.StoreItem WHERE ParishId = @ParishId AND UnitId = @Id)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END;

        DELETE FROM Parish.StoreUnit WHERE Id = @Id AND ParishId = @ParishId;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id (a unit of the parish)
    BEGIN
        EXEC Parish.usp_StoreUnit_EnsureDefaults @ParishId = @ParishId;

        SELECT u.Id, u.Name, u.IsActive, CAST(0 AS bit) AS IsSystem, ISNULL(n.ItemCount, 0) AS ItemCount
        FROM Parish.StoreUnit AS u
        OUTER APPLY (SELECT COUNT(1) AS ItemCount FROM Parish.StoreItem AS i WHERE i.ParishId = @ParishId AND i.UnitId = u.Id AND i.IsDeleted = 0) AS n
        WHERE u.Id = @Id AND u.ParishId = @ParishId;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count (the units of the parish)
    BEGIN
        EXEC Parish.usp_StoreUnit_EnsureDefaults @ParishId = @ParishId;

        SELECT u.Id, u.Name, u.IsActive, CAST(0 AS bit) AS IsSystem, ISNULL(n.ItemCount, 0) AS ItemCount
        FROM Parish.StoreUnit AS u
        OUTER APPLY (SELECT COUNT(1) AS ItemCount FROM Parish.StoreItem AS i WHERE i.ParishId = @ParishId AND i.UnitId = u.Id AND i.IsDeleted = 0) AS n
        WHERE u.ParishId = @ParishId AND (@Search IS NULL OR u.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'items' AND @SortDescending = 1 THEN n.ItemCount END DESC,
                 CASE WHEN @SortBy = N'items' AND @SortDescending = 0 THEN n.ItemCount END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN u.IsActive END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN u.IsActive END ASC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 1 THEN u.Name END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') = N'name' AND @SortDescending = 0 THEN u.Name END ASC,
                 u.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.StoreUnit AS u
        WHERE u.ParishId = @ParishId AND (@Search IS NULL OR u.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- 5. Parish.usp_StoreItem_Manage: text changes on the live definition, from any earlier form (the original, or one left by an earlier version of this script) to the final one. Stops when it is not in a known form.
DECLARE @old nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_StoreItem_Manage'));
DECLARE @new nvarchar(max) = @old;
DECLARE @finalCheck nvarchar(400) = N'NOT EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @UnitId AND ParishId = @ParishId AND (IsActive = 1 OR Id = (SELECT i.UnitId FROM Parish.StoreItem AS i WHERE i.Id = @Id AND i.ParishId = @ParishId)))';
DECLARE @finalOptions nvarchar(400) = N'EXEC Parish.usp_StoreUnit_EnsureDefaults @ParishId = @ParishId; SELECT CAST(u.Id AS int) AS Id, u.Name FROM Parish.StoreUnit AS u WHERE u.IsActive = 1 AND u.ParishId = @ParishId ORDER BY u.Name, u.Id;';

IF @old IS NULL
    THROW 50006, 'Parish.usp_StoreItem_Manage does not exist: run 485 and the later store scripts first.', 1;

IF CHARINDEX(@finalCheck, @old) = 0 OR CHARINDEX(@finalOptions, @old) = 0 OR CHARINDEX(N'@UnitId           tinyint', @old) > 0
BEGIN
    SET @new = REPLACE(@new, N'NOT EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @UnitId)', @finalCheck);
    SET @new = REPLACE(@new, N'NOT EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @UnitId AND IsActive = 1 AND (ParishId IS NULL OR ParishId = @ParishId))', @finalCheck);
    SET @new = REPLACE(@new, N'NOT EXISTS (SELECT 1 FROM Parish.StoreUnit WHERE Id = @UnitId AND IsActive = 1 AND ParishId = @ParishId)', @finalCheck);
    SET @new = REPLACE(@new, N'SELECT CAST(u.Id AS int) AS Id, u.Name FROM Parish.StoreUnit AS u ORDER BY u.Id;', @finalOptions);
    SET @new = REPLACE(@new, N'SELECT CAST(u.Id AS int) AS Id, u.Name FROM Parish.StoreUnit AS u WHERE u.IsActive = 1 AND (u.ParishId IS NULL OR u.ParishId = @ParishId) ORDER BY u.Id;', @finalOptions);
    SET @new = REPLACE(@new, N'@UnitId           tinyint', N'@UnitId           int    ');

    IF CHARINDEX(@finalCheck, @new) = 0 OR CHARINDEX(@finalOptions, @new) = 0 OR CHARINDEX(N'@UnitId           tinyint', @new) > 0
        THROW 50007, 'Parish.usp_StoreItem_Manage is not in the form this script expects.', 1;

    -- CREATE becomes ALTER: the last CREATE before the procedure name.
    DECLARE @position int = CHARINDEX(N'PROCEDURE Parish.usp_StoreItem_Manage', @new);
    DECLARE @left nvarchar(max) = LEFT(@new, @position - 1);
    DECLARE @create int = DATALENGTH(@left) / 2 - CHARINDEX(N'ETAERC', REVERSE(@left)) - 4;
    SET @new = STUFF(@new, @create, 6, N'ALTER ');
    EXEC sys.sp_executesql @new;
END
GO

-- 6. The sidebar row Master is switched off: the Master is a tab of the Parish Store page.
UPDATE Parish.ModuleFeature SET IsActive = 0 WHERE Id = 309 AND RoutePath = N'/store-master' AND IsActive = 1;
GO

-- 7. The Parish Store has no tax: the stored rate is 0.
UPDATE Parish.StoreSalesSetting SET TaxRate = 0 WHERE TaxRate <> 0;
GO
