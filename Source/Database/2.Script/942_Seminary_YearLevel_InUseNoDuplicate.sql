-- Seminary Portal, Settings > Year Levels (QC defects TSL-Seminarians rows 27 and 29). Replaces Seminary.usp_Settings_Manage of script 628. Safe to run more than once.
-- Run against optionccom_parish with sqlcmd -C -I -b after 628.
--   Year level names may repeat: the unique index UX_YearLevel_Name is replaced by the plain index IX_YearLevel_Name, and save (ActionId 2) no longer returns -1.
--   Get (ActionId 1) result 1 adds IsInUse (1 when a seminarian, a seminarian year row or a stage record points to the year level), so the page disables Delete for it.
--   Every other action is unchanged from 628.

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.YearLevel') AND name = N'UX_YearLevel_Name')
    DROP INDEX UX_YearLevel_Name ON Seminary.YearLevel;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Seminary.YearLevel') AND name = N'IX_YearLevel_Name')
    CREATE NONCLUSTERED INDEX IX_YearLevel_Name ON Seminary.YearLevel (SeminaryId, Name);
GO
CREATE OR ALTER PROCEDURE Seminary.usp_Settings_Manage
    @ActionId                int,
    @UserId                  int            = NULL,
    @SeminaryId              int            = NULL,
    @Id                      int            = NULL,
    @Name                    nvarchar(150)  = NULL,
    @StageId                 tinyint        = NULL,
    @Step                    int            = NULL,
    @Grade                   nvarchar(10)   = NULL,
    @Description             nvarchar(100)  = NULL,
    @IsPassing               bit            = NULL,
    @MasterType              tinyint        = NULL,
    @CreditCategory          tinyint        = NULL,
    @IsRequired              bit            = NULL,
    @IsConfidential          bit            = NULL,
    @HasExpiry               bit            = NULL,
    @AppliesTo               nvarchar(20)   = NULL,
    @IsActive                bit            = NULL,
    @PhilosophyCreditMinimum decimal(5,1)   = NULL,
    @TheologyCreditMinimum   decimal(5,1)   = NULL,
    @RetentionYears          tinyint        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT y.Id, y.Name, y.StageId, y.SortOrder, y.IsActive,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Seminary.Seminarian AS s WHERE s.CurrentYearLevelId = y.Id)
                           OR EXISTS (SELECT 1 FROM Seminary.SeminarianYearLevel AS sy WHERE sy.YearLevelId = y.Id)
                           OR EXISTS (SELECT 1 FROM Seminary.StageRecord AS r WHERE r.YearLevelId = y.Id) THEN 1 ELSE 0 END AS bit) AS IsInUse
        FROM Seminary.YearLevel AS y WHERE y.SeminaryId = @SeminaryId ORDER BY y.SortOrder, y.Id;
        SELECT g.Id, g.SortOrder, g.Grade, g.Description, g.IsPassing, g.IsActive FROM Seminary.GradeScale AS g WHERE g.SeminaryId = @SeminaryId ORDER BY g.SortOrder, g.Id;
        SELECT m.Id, m.MasterType, m.Value, m.Code, m.SortOrder, m.CreditCategory, m.IsRequired, m.IsConfidential, m.HasExpiry, m.AppliesTo, m.IsActive
        FROM Seminary.MasterValue AS m WHERE m.SeminaryId = @SeminaryId ORDER BY m.MasterType, m.SortOrder, m.Id;
        SELECT ISNULL(s.PhilosophyCreditMinimum, 30) AS PhilosophyCreditMinimum, ISNULL(s.TheologyCreditMinimum, 12) AS TheologyCreditMinimum, ISNULL(s.RetentionYears, 2) AS RetentionYears
        FROM (SELECT 1 AS One) AS d LEFT JOIN Seminary.Setting AS s ON s.SeminaryId = @SeminaryId;
    END
    ELSE IF @ActionId = 2   -- save year level
    BEGIN
        IF ISNULL(@Id, 0) = 0

        BEGIN
            INSERT INTO Seminary.YearLevel (SeminaryId, Name, StageId, SortOrder, CreatedBy)
            SELECT @SeminaryId, @Name, @StageId, ISNULL(MAX(SortOrder), 0) + 1, @UserId FROM Seminary.YearLevel WHERE SeminaryId = @SeminaryId;
            DECLARE @NewYearLevel int = SCOPE_IDENTITY();
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 1, N'Year level added.');
            SELECT @NewYearLevel AS Result;
        END
        ELSE
        BEGIN
            UPDATE Seminary.YearLevel SET Name = @Name, StageId = @StageId, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND SeminaryId = @SeminaryId;
            IF @@ROWCOUNT = 0
                SELECT -6 AS Result;
            ELSE
            BEGIN
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 2, N'Year level changed.');
                SELECT @Id AS Result;
            END
        END
    END
    ELSE IF @ActionId = 3   -- delete year level
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.YearLevel WHERE Id = @Id AND SeminaryId = @SeminaryId)
            SELECT -6 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                DELETE FROM Seminary.YearLevel WHERE Id = @Id AND SeminaryId = @SeminaryId;
                ;WITH Ordered AS (SELECT SortOrder, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS Position FROM Seminary.YearLevel WHERE SeminaryId = @SeminaryId)
                UPDATE Ordered SET SortOrder = Position WHERE SortOrder <> Position;
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 3, N'Year level deleted.');
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() = 547 SELECT -7 AS Result; ELSE THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId = 4   -- move year level
    BEGIN
        DECLARE @Current int = (SELECT SortOrder FROM Seminary.YearLevel WHERE Id = @Id AND SeminaryId = @SeminaryId);
        DECLARE @OtherId int = (SELECT TOP (1) Id FROM Seminary.YearLevel WHERE SeminaryId = @SeminaryId AND SortOrder = @Current + @Step);
        IF @Current IS NULL
            SELECT -6 AS Result;
        ELSE IF @OtherId IS NULL
            SELECT -8 AS Result;
        ELSE
        BEGIN
            BEGIN TRANSACTION;
            UPDATE Seminary.YearLevel SET SortOrder = @Current, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @OtherId;
            UPDATE Seminary.YearLevel SET SortOrder = @Current + @Step, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 5   -- save grade
    BEGIN
        IF EXISTS (SELECT 1 FROM Seminary.GradeScale WHERE SeminaryId = @SeminaryId AND Grade = @Grade AND Id <> ISNULL(@Id, 0))
            SELECT -1 AS Result;
        ELSE IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Seminary.GradeScale (SeminaryId, SortOrder, Grade, Description, IsPassing, CreatedBy)
            SELECT @SeminaryId, ISNULL(MAX(SortOrder), 0) + 1, @Grade, @Description, @IsPassing, @UserId FROM Seminary.GradeScale WHERE SeminaryId = @SeminaryId;
            DECLARE @NewGrade int = SCOPE_IDENTITY();
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 1, N'Grade added.');
            SELECT @NewGrade AS Result;
        END
        ELSE
        BEGIN
            UPDATE Seminary.GradeScale SET Grade = @Grade, Description = @Description, IsPassing = @IsPassing, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND SeminaryId = @SeminaryId;
            IF @@ROWCOUNT = 0
                SELECT -6 AS Result;
            ELSE
            BEGIN
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 2, N'Grade changed.');
                SELECT @Id AS Result;
            END
        END
    END
    ELSE IF @ActionId = 6   -- delete grade
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.GradeScale WHERE Id = @Id AND SeminaryId = @SeminaryId)
            SELECT -6 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                DELETE FROM Seminary.GradeScale WHERE Id = @Id AND SeminaryId = @SeminaryId;
                ;WITH Ordered AS (SELECT SortOrder, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS Position FROM Seminary.GradeScale WHERE SeminaryId = @SeminaryId)
                UPDATE Ordered SET SortOrder = Position WHERE SortOrder <> Position;
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 3, N'Grade deleted.');
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() = 547 SELECT -7 AS Result; ELSE THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId = 7   -- save master value
    BEGIN
        IF EXISTS (SELECT 1 FROM Seminary.MasterValue WHERE SeminaryId = @SeminaryId AND MasterType = @MasterType AND Value = @Name AND Id <> ISNULL(@Id, 0))
            SELECT -1 AS Result;
        ELSE IF ISNULL(@Id, 0) = 0
        BEGIN
            INSERT INTO Seminary.MasterValue (SeminaryId, MasterType, Value, SortOrder, CreditCategory, IsRequired, IsConfidential, HasExpiry, AppliesTo, IsActive, CreatedBy)
            SELECT @SeminaryId, @MasterType, @Name, ISNULL(MAX(SortOrder), 0) + 1, CASE WHEN @MasterType = 1 THEN @CreditCategory END, ISNULL(@IsRequired, 0), ISNULL(@IsConfidential, 0),
                   ISNULL(@HasExpiry, 0), CASE WHEN @MasterType = 3 THEN @AppliesTo END, ISNULL(@IsActive, 1), @UserId
            FROM Seminary.MasterValue WHERE SeminaryId = @SeminaryId AND MasterType = @MasterType;
            DECLARE @NewValue int = SCOPE_IDENTITY();
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 1, N'List value added.');
            SELECT @NewValue AS Result;
        END
        ELSE
        BEGIN
            UPDATE Seminary.MasterValue
            SET Value = @Name, CreditCategory = CASE WHEN MasterType = 1 THEN @CreditCategory END, IsRequired = ISNULL(@IsRequired, 0), IsConfidential = ISNULL(@IsConfidential, 0),
                HasExpiry = ISNULL(@HasExpiry, 0), AppliesTo = CASE WHEN MasterType = 3 THEN @AppliesTo END, IsActive = ISNULL(@IsActive, IsActive), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND SeminaryId = @SeminaryId AND MasterType = @MasterType;
            IF @@ROWCOUNT = 0
                SELECT -6 AS Result;
            ELSE
            BEGIN
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 2, N'List value changed.');
                SELECT @Id AS Result;
            END
        END
    END
    ELSE IF @ActionId = 8   -- delete master value
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Seminary.MasterValue WHERE Id = @Id AND SeminaryId = @SeminaryId)
            SELECT -6 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM Seminary.MasterValue WHERE Id = @Id AND Code IS NOT NULL)
            SELECT -7 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                DELETE FROM Seminary.MasterValue WHERE Id = @Id AND SeminaryId = @SeminaryId;
                INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 3, N'List value deleted.');
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() = 547 SELECT -7 AS Result; ELSE THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId = 9   -- save settings
    BEGIN
        MERGE Seminary.Setting AS t
        USING (SELECT @SeminaryId AS SeminaryId) AS s ON t.SeminaryId = s.SeminaryId
        WHEN MATCHED THEN UPDATE SET PhilosophyCreditMinimum = @PhilosophyCreditMinimum, TheologyCreditMinimum = @TheologyCreditMinimum, RetentionYears = @RetentionYears,
                                     UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (SeminaryId, PhilosophyCreditMinimum, TheologyCreditMinimum, RetentionYears, UpdatedBy, UpdatedAt)
                              VALUES (@SeminaryId, @PhilosophyCreditMinimum, @TheologyCreditMinimum, @RetentionYears, @UserId, SYSUTCDATETIME());
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, Action, Detail) VALUES (@SeminaryId, @UserId, 1, N'Settings', 2, N'Prerequisites and retention saved.');
        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
