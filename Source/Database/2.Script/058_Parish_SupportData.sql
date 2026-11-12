-- The Data Acquisition lists of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md row 1.3, phase 1): six lookup tables of the parish and the
-- parish roles of dbo.Role, managed by Parish.usp_SupportData_Manage. Replaces the legacy [Parish].[GetSupportData], [GetSupportDataById],
-- [SaveandUpdateSupportData] and [DeleteSupportData], which built their SQL by string concatenation (EXEC of a VARCHAR(3000)), compared a trimmed
-- name with an untrimmed insert, deleted by id without the parish filter, and never marked a custom role as in use.
-- Tables (one row per parish and name; a name is unique per parish, UX_{Table}_ParishId_Name; the lists of a parish are read through the same index):
--   Parish.SongCategory  node 1 Song Category (the Song Library of phase 8 refers to it)
--   Parish.StudyLevel    node 3 Study Level  (a Program refers to it; the member education of phase 3 refers to it)
--   Parish.Program       node 4 Program      (StudyLevelId -> Parish.StudyLevel; the member education of phase 3 refers to it)
--   Parish.Occupation    node 5 Occupation   (the member of phase 3 refers to it)
--   Parish.PostCategory  node 6 Blogs & Forums Category (the posts of phase 9 refer to it)
--   Parish.PostTag       node 7 Blogs & Forums Tag (the posts of phase 9 refer to it)
--   node 2 User Role: dbo.Role (RoleType 2, ParishId = the parish, script 056); the global roles (RoleType 0) are shown read only (IsSystem).
-- A lookup row is deleted for real (a later foreign key answers error 547, reported as "in use"); a role is soft deleted (IsDeleted) as everywhere.
-- Parish.usp_SupportData_Manage: @SupportDataId = the node (1 to 7, the legacy tree ids); @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)      one row: Result = the new id, -1 the name exists in the parish list, -5 the study level is not of the parish
--   2 = update (Two)                    one row: Result 1 done, 0 not found in the parish, -1 name exists, -2 a system (global) role, -5 study level invalid
--   3 = delete (Three)                  one row: Result 1 done, 0 not found, -2 a system role, -4 in use (a user, a right, a program, or a foreign key)
--   4 = get by id (Four)                the row: Id, Name, StudyLevelId, StudyLevelName, IsSystem, InUse
--   5 = get list (Five)                 one page (sort name, or studyLevel for the Program node; prefix search; optional @StudyLevelId filter) then the total count
--   6 = study level options (Six)       Id, Name of the parish's study levels, for the Program form (bounded, returned whole)
-- The parish is always @ParishId (the signed-in user's, from the token). A new parish role gets no right (decision P5): the administrator grants them.
-- Depends on: 013_dbo_Parish.sql, 054_Parish_ModuleFeature.sql, 056_dbo_Role_ParishId.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_{Table}_ParishId_Name (list, search and the duplicate check), IX_Program_StudyLevelId (the in-use test of a study level),
-- UX_Role_ParishId_Name and IX_Role_ParishId (the parish roles), IX_UserDetails_PrimaryRoleId, IX_UserRole_RoleId, IX_ParishModuleRight_RoleId (in use).
-- Plan check: see .claude/phases/Parish/phase-1-administration/TEST.md.

IF OBJECT_ID(N'Parish.SongCategory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SongCategory
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_SongCategory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_SongCategory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SongCategory_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_SongCategory_ParishId_Name ON Parish.SongCategory (ParishId, Name);
END
GO

IF OBJECT_ID(N'Parish.StudyLevel', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.StudyLevel
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_StudyLevel_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_StudyLevel PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_StudyLevel_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_StudyLevel_ParishId_Name ON Parish.StudyLevel (ParishId, Name);
END
GO

IF OBJECT_ID(N'Parish.Program', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Program
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        ParishId     int           NOT NULL,
        StudyLevelId int           NOT NULL,
        Name         nvarchar(100) NOT NULL,
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_Program_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_Program PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Program_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Program_StudyLevel FOREIGN KEY (StudyLevelId) REFERENCES Parish.StudyLevel (Id)
    );
    CREATE UNIQUE INDEX UX_Program_ParishId_Name ON Parish.Program (ParishId, Name) INCLUDE (StudyLevelId);
    CREATE INDEX IX_Program_StudyLevelId ON Parish.Program (StudyLevelId);
END
GO

IF OBJECT_ID(N'Parish.Occupation', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Occupation
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_Occupation_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_Occupation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Occupation_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_Occupation_ParishId_Name ON Parish.Occupation (ParishId, Name);
END
GO

IF OBJECT_ID(N'Parish.PostCategory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PostCategory
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_PostCategory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_PostCategory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PostCategory_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_PostCategory_ParishId_Name ON Parish.PostCategory (ParishId, Name);
END
GO

IF OBJECT_ID(N'Parish.PostTag', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PostTag
    (
        Id        int           IDENTITY (1, 1) NOT NULL,
        ParishId  int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        CreatedBy int           NULL,
        CreatedAt datetime2(3)  NOT NULL CONSTRAINT DF_PostTag_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int           NULL,
        UpdatedAt datetime2(3)  NULL,
        CONSTRAINT PK_PostTag PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PostTag_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id)
    );
    CREATE UNIQUE INDEX UX_PostTag_ParishId_Name ON Parish.PostTag (ParishId, Name);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_SupportData_Manage
    @ActionId       int,
    @ParishId       int,
    @SupportDataId  int           = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @StudyLevelId   int           = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ParishRoleType tinyint = 2, @NewId int, @CurrentIsSystem bit;
    SET @Name = LTRIM(RTRIM(@Name));

    IF @ActionId <> 6 AND (@SupportDataId IS NULL OR @SupportDataId NOT IN (1, 2, 3, 4, 5, 6, 7))
        THROW 50002, 'Unknown SupportDataId.', 1;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SupportDataId = 4 AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WHERE Id = @StudyLevelId AND ParishId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF (@SupportDataId = 1 AND EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 2 AND EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0 AND ((RoleType = 0 AND DioceseId IS NULL AND ParishId IS NULL) OR ParishId = @ParishId)))
               OR (@SupportDataId = 3 AND EXISTS (SELECT 1 FROM Parish.StudyLevel WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 4 AND EXISTS (SELECT 1 FROM Parish.Program WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 5 AND EXISTS (SELECT 1 FROM Parish.Occupation WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 6 AND EXISTS (SELECT 1 FROM Parish.PostCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
               OR (@SupportDataId = 7 AND EXISTS (SELECT 1 FROM Parish.PostTag WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @SupportDataId = 1
                INSERT INTO Parish.SongCategory (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
            ELSE IF @SupportDataId = 2
                INSERT INTO dbo.Role (Name, RoleType, ParishId, IsSystem, CreatedBy) VALUES (@Name, @ParishRoleType, @ParishId, 0, @CreatedBy);
            ELSE IF @SupportDataId = 3
                INSERT INTO Parish.StudyLevel (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
            ELSE IF @SupportDataId = 4
                INSERT INTO Parish.Program (ParishId, StudyLevelId, Name, CreatedBy) VALUES (@ParishId, @StudyLevelId, @Name, @CreatedBy);
            ELSE IF @SupportDataId = 5
                INSERT INTO Parish.Occupation (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
            ELSE IF @SupportDataId = 6
                INSERT INTO Parish.PostCategory (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);
            ELSE
                INSERT INTO Parish.PostTag (ParishId, Name, CreatedBy) VALUES (@ParishId, @Name, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SupportDataId = 2
            BEGIN
                SELECT @CurrentIsSystem = CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END
                FROM dbo.Role AS r WITH (UPDLOCK)
                WHERE r.Id = @Id AND r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END
            END
            ELSE IF NOT EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK) WHERE @SupportDataId = 1 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WITH (UPDLOCK) WHERE @SupportDataId = 3 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.Program WITH (UPDLOCK) WHERE @SupportDataId = 4 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.Occupation WITH (UPDLOCK) WHERE @SupportDataId = 5 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.PostCategory WITH (UPDLOCK) WHERE @SupportDataId = 6 AND Id = @Id AND ParishId = @ParishId)
                AND NOT EXISTS (SELECT 1 FROM Parish.PostTag WITH (UPDLOCK) WHERE @SupportDataId = 7 AND Id = @Id AND ParishId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @SupportDataId = 4 AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WHERE Id = @StudyLevelId AND ParishId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF (@SupportDataId = 1 AND EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 2 AND EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND ((RoleType = 0 AND DioceseId IS NULL AND ParishId IS NULL) OR ParishId = @ParishId)))
               OR (@SupportDataId = 3 AND EXISTS (SELECT 1 FROM Parish.StudyLevel WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 4 AND EXISTS (SELECT 1 FROM Parish.Program WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 5 AND EXISTS (SELECT 1 FROM Parish.Occupation WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 6 AND EXISTS (SELECT 1 FROM Parish.PostCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
               OR (@SupportDataId = 7 AND EXISTS (SELECT 1 FROM Parish.PostTag WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @SupportDataId = 1
                UPDATE Parish.SongCategory SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 2
                UPDATE dbo.Role SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 3
                UPDATE Parish.StudyLevel SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 4
                UPDATE Parish.Program SET Name = @Name, StudyLevelId = @StudyLevelId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 5
                UPDATE Parish.Occupation SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE IF @SupportDataId = 6
                UPDATE Parish.PostCategory SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            ELSE
                UPDATE Parish.PostTag SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SupportDataId = 2
            BEGIN
                SELECT @CurrentIsSystem = CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END
                FROM dbo.Role AS r WITH (UPDLOCK)
                WHERE r.Id = @Id AND r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE PrimaryRoleId = @Id) OR EXISTS (SELECT 1 FROM dbo.UserRole WHERE RoleId = @Id)
                   OR EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE RoleId = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -4 AS Result;
                    RETURN;
                END

                UPDATE dbo.Role SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
            END
            ELSE
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Parish.SongCategory WITH (UPDLOCK) WHERE @SupportDataId = 1 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WITH (UPDLOCK) WHERE @SupportDataId = 3 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.Program WITH (UPDLOCK) WHERE @SupportDataId = 4 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.Occupation WITH (UPDLOCK) WHERE @SupportDataId = 5 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.PostCategory WITH (UPDLOCK) WHERE @SupportDataId = 6 AND Id = @Id AND ParishId = @ParishId)
                   AND NOT EXISTS (SELECT 1 FROM Parish.PostTag WITH (UPDLOCK) WHERE @SupportDataId = 7 AND Id = @Id AND ParishId = @ParishId)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @SupportDataId = 3 AND EXISTS (SELECT 1 FROM Parish.Program WHERE StudyLevelId = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -4 AS Result;
                    RETURN;
                END

                IF @SupportDataId = 1
                    DELETE FROM Parish.SongCategory WHERE Id = @Id AND ParishId = @ParishId;
                ELSE IF @SupportDataId = 3
                    DELETE FROM Parish.StudyLevel WHERE Id = @Id AND ParishId = @ParishId;
                ELSE IF @SupportDataId = 4
                    DELETE FROM Parish.Program WHERE Id = @Id AND ParishId = @ParishId;
                ELSE IF @SupportDataId = 5
                    DELETE FROM Parish.Occupation WHERE Id = @Id AND ParishId = @ParishId;
                ELSE IF @SupportDataId = 6
                    DELETE FROM Parish.PostCategory WHERE Id = @Id AND ParishId = @ParishId;
                ELSE
                    DELETE FROM Parish.PostTag WHERE Id = @Id AND ParishId = @ParishId;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A foreign key added by a later phase (a song, a member, a post) answers 547: the row is in use.
            IF ERROR_NUMBER() = 547
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        IF @SupportDataId = 2
            SELECT r.Id, r.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName,
                   CAST(CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.Role AS r
            WHERE r.Id = @Id AND r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));
        ELSE IF @SupportDataId = 4
            SELECT p.Id, p.Name, p.StudyLevelId, sl.Name AS StudyLevelName, CAST(0 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM Parish.Program AS p
            INNER JOIN Parish.StudyLevel AS sl ON sl.Id = p.StudyLevelId
            WHERE p.Id = @Id AND p.ParishId = @ParishId;
        ELSE
            SELECT x.Id, x.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName, CAST(0 AS bit) AS IsSystem, x.InUse
            FROM (SELECT Id, Name, CAST(0 AS bit) AS InUse FROM Parish.SongCategory WHERE @SupportDataId = 1 AND Id = @Id AND ParishId = @ParishId
                  UNION ALL
                  SELECT sl.Id, sl.Name, CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.Program AS p WHERE p.StudyLevelId = sl.Id) THEN 1 ELSE 0 END AS bit)
                  FROM Parish.StudyLevel AS sl WHERE @SupportDataId = 3 AND sl.Id = @Id AND sl.ParishId = @ParishId
                  UNION ALL
                  SELECT Id, Name, CAST(0 AS bit) FROM Parish.Occupation WHERE @SupportDataId = 5 AND Id = @Id AND ParishId = @ParishId
                  UNION ALL
                  SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostCategory WHERE @SupportDataId = 6 AND Id = @Id AND ParishId = @ParishId
                  UNION ALL
                  SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostTag WHERE @SupportDataId = 7 AND Id = @Id AND ParishId = @ParishId) AS x;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- Every list of a parish is read through its (ParishId, Name) index; the Program list can be filtered by study level and sorted by it.
        IF @SupportDataId = 2
        BEGIN
            SELECT r.Id, r.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName,
                   CAST(CASE WHEN r.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.Role AS r
            WHERE r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId))
              AND (@Search IS NULL OR r.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN r.Id END ASC, CASE WHEN @SortDescending = 1 THEN r.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM dbo.Role AS r
            WHERE r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId))
              AND (@Search IS NULL OR r.Name LIKE @Search + N'%')
            OPTION (RECOMPILE);
        END
        ELSE IF @SupportDataId = 4
        BEGIN
            SELECT p.Id, p.Name, p.StudyLevelId, sl.Name AS StudyLevelName, CAST(0 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM Parish.Program AS p
            INNER JOIN Parish.StudyLevel AS sl ON sl.Id = p.StudyLevelId
            WHERE p.ParishId = @ParishId AND (@StudyLevelId IS NULL OR p.StudyLevelId = @StudyLevelId) AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'studyLevel' AND @SortDescending = 0 THEN sl.Name END ASC, CASE WHEN @SortBy = N'studyLevel' AND @SortDescending = 1 THEN sl.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Name END ASC, CASE WHEN @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM Parish.Program AS p
            WHERE p.ParishId = @ParishId AND (@StudyLevelId IS NULL OR p.StudyLevelId = @StudyLevelId) AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
            OPTION (RECOMPILE);
        END
        ELSE
        BEGIN
            WITH Rows AS
            (
                SELECT Id, Name, CAST(0 AS bit) AS InUse FROM Parish.SongCategory WHERE @SupportDataId = 1 AND ParishId = @ParishId AND (@Search IS NULL OR Name LIKE @Search + N'%')
                UNION ALL
                SELECT sl.Id, sl.Name, CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.Program AS p WHERE p.StudyLevelId = sl.Id) THEN 1 ELSE 0 END AS bit)
                FROM Parish.StudyLevel AS sl WHERE @SupportDataId = 3 AND sl.ParishId = @ParishId AND (@Search IS NULL OR sl.Name LIKE @Search + N'%')
                UNION ALL
                SELECT Id, Name, CAST(0 AS bit) FROM Parish.Occupation WHERE @SupportDataId = 5 AND ParishId = @ParishId AND (@Search IS NULL OR Name LIKE @Search + N'%')
                UNION ALL
                SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostCategory WHERE @SupportDataId = 6 AND ParishId = @ParishId AND (@Search IS NULL OR Name LIKE @Search + N'%')
                UNION ALL
                SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostTag WHERE @SupportDataId = 7 AND ParishId = @ParishId AND (@Search IS NULL OR Name LIKE @Search + N'%')
            )
            SELECT x.Id, x.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName, CAST(0 AS bit) AS IsSystem, x.InUse
            FROM Rows AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN x.Id END ASC, CASE WHEN @SortDescending = 1 THEN x.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT (SELECT COUNT(1) FROM Parish.SongCategory WHERE @SupportDataId = 1 AND ParishId = @ParishId AND (@Search IS NULL OR Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM Parish.StudyLevel WHERE @SupportDataId = 3 AND ParishId = @ParishId AND (@Search IS NULL OR Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM Parish.Occupation WHERE @SupportDataId = 5 AND ParishId = @ParishId AND (@Search IS NULL OR Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM Parish.PostCategory WHERE @SupportDataId = 6 AND ParishId = @ParishId AND (@Search IS NULL OR Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM Parish.PostTag WHERE @SupportDataId = 7 AND ParishId = @ParishId AND (@Search IS NULL OR Name LIKE @Search + N'%')) AS TotalCount
            OPTION (RECOMPILE);
        END
    END
    ELSE IF @ActionId = 6   -- study level options of the parish for the Program form (bounded list, returned whole)
    BEGIN
        SELECT sl.Id, sl.Name
        FROM Parish.StudyLevel AS sl
        WHERE sl.ParishId = @ParishId
        ORDER BY sl.Name, sl.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
