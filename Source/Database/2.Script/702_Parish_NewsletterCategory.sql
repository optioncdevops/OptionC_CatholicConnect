-- Newsletter Category of the Parish portal (owner request 2026-12-10): a parish creates its own newsletter categories on Data Acquisition and adds a newsletter
-- under one of them. A category is a row of dbo.NewsletterPublication (the "Publication" of the newsletter form):
--   ParishId NULL, DioceseId NULL   a system publication (Magazine, Weekly Bulletin, Parish Newsletter, Guide, Other), read only
--   ParishId NULL, DioceseId set    a publication of the diocese (Diocese portal, Data Acquisition node 8), read only in a parish
--   ParishId set                    a category of that parish (Parish portal, Data Acquisition node 8 "Newsletter Category"), seen only by that parish
-- Changes:
--   dbo.NewsletterPublication.ParishId int NULL (FK dbo.Parish); the unique name index becomes (DioceseId, ParishId, Name) WHERE IsDeleted = 0.
--   Parish.usp_SupportData_Manage   node 8: 1 insert (-1 name used by any publication the parish sees), 2 update / 3 delete (own rows only; -2 a system or
--                                   diocese publication, 0 not found, -4 a live newsletter uses it; soft delete), 4 get, 5 list (system and diocese rows IsSystem 1).
--   Diocese.usp_SupportData_Manage  node 8 works on the diocese's own rows only (ParishId NULL).
--   dbo.usp_Newsletter_Manage       the Publication options (6) and the save check also take the parish's own categories in the parish portal.
--   Parish.usp_NewsletterSubscription_Manage  the Communication Center Newsletters tab also lists the parish's own categories.
-- The procedures are the definitions live on Development on 2026-12-10 (scripts 518, 166, 552, 698) with only these changes. Safe to run more than once.
-- Run with sqlcmd -I -b.

IF COL_LENGTH(N'dbo.NewsletterPublication', N'ParishId') IS NULL
    ALTER TABLE dbo.NewsletterPublication ADD ParishId int NULL CONSTRAINT FK_NewsletterPublication_Parish FOREIGN KEY REFERENCES dbo.Parish (Id);
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NewsletterPublication_DioceseId_Name' AND object_id = OBJECT_ID(N'dbo.NewsletterPublication'))
    DROP INDEX UX_NewsletterPublication_DioceseId_Name ON dbo.NewsletterPublication;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_NewsletterPublication_DioceseId_ParishId_Name' AND object_id = OBJECT_ID(N'dbo.NewsletterPublication'))
    CREATE UNIQUE INDEX UX_NewsletterPublication_DioceseId_ParishId_Name ON dbo.NewsletterPublication (DioceseId, ParishId, Name) WHERE IsDeleted = 0;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_NewsletterPublication_System' AND definition NOT LIKE N'%ParishId%')
    ALTER TABLE dbo.NewsletterPublication DROP CONSTRAINT CK_NewsletterPublication_System;
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_NewsletterPublication_System')
    ALTER TABLE dbo.NewsletterPublication ADD CONSTRAINT CK_NewsletterPublication_System
        CHECK ((IsSystem = 1 AND DioceseId IS NULL AND ParishId IS NULL) OR (IsSystem = 0 AND DioceseId IS NOT NULL));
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @ParishRoleType tinyint = 2, @NewId int, @CurrentIsSystem bit;
    SET @Name = LTRIM(RTRIM(@Name));

    IF @ActionId <> 6 AND (@SupportDataId IS NULL OR @SupportDataId NOT IN (1, 2, 3, 4, 5, 6, 7, 8))
        THROW 50002, 'Unknown SupportDataId.', 1;

    -- Node 8 (script 702): Newsletter Category. The parish's own rows of dbo.NewsletterPublication (ParishId = the parish), listed with the system and the
    -- diocese publications, which are read only here (IsSystem 1). A name may not repeat any publication the parish can see. Soft delete; in use = a live newsletter.
    IF @SupportDataId = 8
    BEGIN
        DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId);
        DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL, IsOwn bit NOT NULL);
        IF @ActionId IN (4, 5)
            INSERT INTO @Visible (Id, Name, IsOwn)
            SELECT c.Id, c.Name, CAST(CASE WHEN c.ParishId = @ParishId THEN 1 ELSE 0 END AS bit)
            FROM dbo.NewsletterPublication AS c
            WHERE c.IsDeleted = 0 AND (c.DioceseId IS NULL OR (c.DioceseId = @DioceseId AND (c.ParishId IS NULL OR c.ParishId = @ParishId)));

        IF @ActionId = 1
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;
                IF EXISTS (SELECT 1 FROM dbo.NewsletterPublication WITH (UPDLOCK, HOLDLOCK)
                           WHERE Name = @Name AND IsDeleted = 0 AND (DioceseId IS NULL OR (DioceseId = @DioceseId AND (ParishId IS NULL OR ParishId = @ParishId))))
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END
                INSERT INTO dbo.NewsletterPublication (DioceseId, ParishId, Name, IsSystem, CreatedBy) VALUES (@DioceseId, @ParishId, @Name, 0, @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
                COMMIT TRANSACTION;
                SELECT @NewId AS Result;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                IF ERROR_NUMBER() IN (2601, 2627) BEGIN SELECT -1 AS Result; RETURN; END;
                THROW;
            END CATCH
            RETURN;
        END

        IF @ActionId IN (2, 3)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;
                IF NOT EXISTS (SELECT 1 FROM dbo.NewsletterPublication WITH (UPDLOCK) WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
                BEGIN
                    ROLLBACK TRANSACTION;
                    -- A system or diocese publication the parish can see is read only (-2); anything else is not found (0).
                    SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.NewsletterPublication WHERE Id = @Id AND IsDeleted = 0 AND ParishId IS NULL AND (DioceseId IS NULL OR DioceseId = @DioceseId)) THEN -2 ELSE 0 END AS Result;
                    RETURN;
                END

                IF @ActionId = 2
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.NewsletterPublication WITH (UPDLOCK, HOLDLOCK)
                               WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND (DioceseId IS NULL OR (DioceseId = @DioceseId AND (ParishId IS NULL OR ParishId = @ParishId))))
                    BEGIN
                        ROLLBACK TRANSACTION;
                        SELECT -1 AS Result;
                        RETURN;
                    END
                    UPDATE dbo.NewsletterPublication SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
                END
                ELSE
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.Newsletter AS n WHERE n.PublicationId = @Id AND n.IsDeleted = 0)
                    BEGIN
                        ROLLBACK TRANSACTION;
                        SELECT -4 AS Result;
                        RETURN;
                    END
                    UPDATE dbo.NewsletterPublication SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND ParishId = @ParishId;
                END

                COMMIT TRANSACTION;
                SELECT 1 AS Result;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                IF ERROR_NUMBER() IN (2601, 2627) BEGIN SELECT -1 AS Result; RETURN; END;
                THROW;
            END CATCH
            RETURN;
        END

        IF @ActionId = 4
        BEGIN
            SELECT v.Id, v.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName, CAST(1 - v.IsOwn AS bit) AS IsSystem,
                   CAST(CASE WHEN v.IsOwn = 1 AND EXISTS (SELECT 1 FROM dbo.Newsletter AS n WHERE n.PublicationId = v.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @Visible AS v
            WHERE v.Id = @Id;
            RETURN;
        END

        IF @ActionId = 5
        BEGIN
            SELECT v.Id, v.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName, CAST(1 - v.IsOwn AS bit) AS IsSystem,
                   CAST(CASE WHEN v.IsOwn = 1 AND EXISTS (SELECT 1 FROM dbo.Newsletter AS n WHERE n.PublicationId = v.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @Visible AS v
            WHERE @SearchPattern IS NULL OR v.Name LIKE @SearchPattern OR (v.IsOwn = 0 AND N'System' LIKE @SearchPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.Name END ASC, CASE WHEN @SortDescending = 1 THEN v.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN v.Id END ASC, CASE WHEN @SortDescending = 1 THEN v.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT COUNT(1) AS TotalCount FROM @Visible AS v
            WHERE @SearchPattern IS NULL OR v.Name LIKE @SearchPattern OR (v.IsOwn = 0 AND N'System' LIKE @SearchPattern);
            RETURN;
        END
    END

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
              AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR (r.ParishId IS NULL AND N'System' LIKE @SearchPattern) OR (N'In Use' LIKE @SearchPattern AND (EXISTS (SELECT 1 FROM dbo.UserDetails AS su WHERE su.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS sur WHERE sur.RoleId = r.Id) OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS smr WHERE smr.RoleId = r.Id))))
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN r.Id END ASC, CASE WHEN @SortDescending = 1 THEN r.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM dbo.Role AS r
            WHERE r.IsDeleted = 0 AND ((r.RoleType = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @ParishRoleType AND r.ParishId = @ParishId))
              AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR (r.ParishId IS NULL AND N'System' LIKE @SearchPattern) OR (N'In Use' LIKE @SearchPattern AND (EXISTS (SELECT 1 FROM dbo.UserDetails AS su WHERE su.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS sur WHERE sur.RoleId = r.Id) OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS smr WHERE smr.RoleId = r.Id))))
            OPTION (RECOMPILE);
        END
        ELSE IF @SupportDataId = 4
        BEGIN
            SELECT p.Id, p.Name, p.StudyLevelId, sl.Name AS StudyLevelName, CAST(0 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM Parish.Program AS p
            INNER JOIN Parish.StudyLevel AS sl ON sl.Id = p.StudyLevelId
            WHERE p.ParishId = @ParishId AND (@StudyLevelId IS NULL OR p.StudyLevelId = @StudyLevelId) AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.StudyLevel AS ssl WHERE ssl.Id = p.StudyLevelId AND ssl.Name LIKE @SearchPattern))
            ORDER BY CASE WHEN @SortBy = N'studyLevel' AND @SortDescending = 0 THEN sl.Name END ASC, CASE WHEN @SortBy = N'studyLevel' AND @SortDescending = 1 THEN sl.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Name END ASC, CASE WHEN @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount
            FROM Parish.Program AS p
            WHERE p.ParishId = @ParishId AND (@StudyLevelId IS NULL OR p.StudyLevelId = @StudyLevelId) AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR EXISTS (SELECT 1 FROM Parish.StudyLevel AS ssl WHERE ssl.Id = p.StudyLevelId AND ssl.Name LIKE @SearchPattern))
            OPTION (RECOMPILE);
        END
        ELSE
        BEGIN
            WITH Rows AS
            (
                SELECT Id, Name, CAST(0 AS bit) AS InUse FROM Parish.SongCategory WHERE @SupportDataId = 1 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)
                UNION ALL
                SELECT sl.Id, sl.Name, CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.Program AS p WHERE p.StudyLevelId = sl.Id) THEN 1 ELSE 0 END AS bit)
                FROM Parish.StudyLevel AS sl WHERE @SupportDataId = 3 AND sl.ParishId = @ParishId AND (@SearchPattern IS NULL OR sl.Name LIKE @SearchPattern OR (N'In Use' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM Parish.Program AS sp WHERE sp.StudyLevelId = sl.Id)))
                UNION ALL
                SELECT Id, Name, CAST(0 AS bit) FROM Parish.Occupation WHERE @SupportDataId = 5 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)
                UNION ALL
                SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostCategory WHERE @SupportDataId = 6 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)
                UNION ALL
                SELECT Id, Name, CAST(0 AS bit) FROM Parish.PostTag WHERE @SupportDataId = 7 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)
            )
            SELECT x.Id, x.Name, CAST(NULL AS int) AS StudyLevelId, CAST(NULL AS nvarchar(100)) AS StudyLevelName, CAST(0 AS bit) AS IsSystem, x.InUse
            FROM Rows AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN x.Id END ASC, CASE WHEN @SortDescending = 1 THEN x.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT (SELECT COUNT(1) FROM Parish.SongCategory WHERE @SupportDataId = 1 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern))
                 + (SELECT COUNT(1) FROM Parish.StudyLevel AS sl WHERE @SupportDataId = 3 AND sl.ParishId = @ParishId AND (@SearchPattern IS NULL OR sl.Name LIKE @SearchPattern OR (N'In Use' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM Parish.Program AS sp WHERE sp.StudyLevelId = sl.Id))))
                 + (SELECT COUNT(1) FROM Parish.Occupation WHERE @SupportDataId = 5 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern))
                 + (SELECT COUNT(1) FROM Parish.PostCategory WHERE @SupportDataId = 6 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern))
                 + (SELECT COUNT(1) FROM Parish.PostTag WHERE @SupportDataId = 7 AND ParishId = @ParishId AND (@SearchPattern IS NULL OR Name LIKE @SearchPattern)) AS TotalCount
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

-- Diocese.usp_SupportData_Manage version 7 (Diocese phase 11, Circulars step D; .claude/phases/Diocese/phase-11-communication-content/API-CONTRACT-CIRCULARS.md section 1,
-- IssuedById and CategoryId): the Data Acquisition page (feature 36) gets two more lists, node 9 "Circular Issuer" over dbo.CircularIssuer and node 10 "Circular Category"
-- over dbo.CircularCategory (script 165). They work exactly as nodes 6 "News Category" (script 159), 7 "Event Category" (script 162) and 8 "Newsletter Publication" (script
-- 164): the diocese adds, renames and deletes its own rows; the system rows (DioceseId NULL, IsSystem 1) are shown read only.
-- Nodes 9 and 10, by action (the codes are those of nodes 1, 6, 7 and 8, so the service maps them the same way):
--   1 insert   @Name (at most 100, trimmed); Result the new Id, or -1 a live row of the diocese or a live system row has the name
--   2 update   @Id, @Name; Result 1, 0 not a live row of the diocese or the system, -2 a system row, -1 the name is used
--   3 delete   @Id; soft delete; Result 1, 0, -2 a system row, -4 a live circular (dbo.Circular.IssuedById, or CategoryId for node 10) uses the row
--   4 get      the row (Id, Name, EducationLevelId NULL, EducationLevelName NULL, IsSystem, InUse)
--   5 list     the system rows and the diocese's rows by name (page-first), then TotalCount; InUse only for the page rows of the diocese
-- Nodes 9 and 10 are copies of the node 8 block over the circular tables (no dynamic SQL); everything else is the text of script 164 (version 6), which stays as applied.
-- Depends on: 164_Diocese_SupportData_NewsletterPublication.sql, 165_dbo_Circular.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: UX_CircularIssuer_DioceseId_Name and UX_CircularCategory_DioceseId_Name (DioceseId, Name) WHERE IsDeleted = 0, the primary keys, IX_Circular_IssuedById
-- and IX_Circular_CategoryId (the in-use tests), and those of scripts 099, 159, 162 and 164 for the other nodes.
-- Checked 2026-11-24 (check_165.sql, rolled back): nodes 9 and 10 insert, duplicate of a system name (-1), rename of a system row (-2), rename from another diocese (0),
-- rename, delete of a system row (-2), delete in use (-4), delete all PASS; node 8 unchanged; an unknown node THROWs 50002. Applied twice.
CREATE OR ALTER PROCEDURE Diocese.usp_SupportData_Manage
    @ActionId       int,
    @DioceseId      int,
    @SupportDataId  int,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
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

    DECLARE @DioceseRoleType tinyint = 1, @NewsCategoryNode int = 6, @EventCategoryNode int = 7, @NewsletterPublicationNode int = 8, @CircularIssuerNode int = 9, @CircularCategoryNode int = 10;
    DECLARE @NewId int, @CurrentIsSystem bit;
    SET @Name = LTRIM(RTRIM(@Name));

    IF @SupportDataId IS NULL OR @SupportDataId NOT IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10)
        THROW 50002, 'Unknown SupportDataId.', 1;

    IF @ActionId IN (1, 2, 3) AND @SupportDataId NOT IN (1, @NewsCategoryNode, @EventCategoryNode, @NewsletterPublicationNode, @CircularIssuerNode, @CircularCategoryNode)
    BEGIN
        SELECT -6 AS Result;
        RETURN;
    END

    -- Node 6: the news categories.
    IF @SupportDataId = @NewsCategoryNode
    BEGIN
        IF @ActionId = 1
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF EXISTS (SELECT 1 FROM dbo.NewsCategory WITH (UPDLOCK, HOLDLOCK)
                           WHERE Name = @Name AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                INSERT INTO dbo.NewsCategory (DioceseId, Name, IsSystem, CreatedBy) VALUES (@DioceseId, @Name, 0, @CreatedBy);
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
        ELSE IF @ActionId IN (2, 3)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                SELECT @CurrentIsSystem = c.IsSystem
                FROM dbo.NewsCategory AS c WITH (UPDLOCK)
                WHERE c.Id = @Id AND c.IsDeleted = 0 AND (c.DioceseId = @DioceseId OR c.DioceseId IS NULL);

                IF @@ROWCOUNT = 0
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END

                IF @ActionId = 2
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.NewsCategory WITH (UPDLOCK, HOLDLOCK)
                               WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -1 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.NewsCategory SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END
                ELSE
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.News AS n WHERE n.CategoryId = @Id AND n.IsDeleted = 0)
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -4 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.NewsCategory SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END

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
        ELSE IF @ActionId = 4
            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.News AS n WHERE n.CategoryId = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.NewsCategory AS c
            WHERE c.Id = @Id AND c.IsDeleted = 0 AND (c.DioceseId = @DioceseId OR c.DioceseId IS NULL);
        ELSE IF @ActionId = 5
        BEGIN
            DECLARE @CategoryPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

            INSERT INTO @CategoryPage (Id)
            SELECT x.Id
            FROM (SELECT c.Id, c.Name FROM dbo.NewsCategory AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
                  UNION ALL
                  SELECT c.Id, c.Name FROM dbo.NewsCategory AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.News AS n WHERE n.CategoryId = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @CategoryPage AS pg
            INNER JOIN dbo.NewsCategory AS c ON c.Id = pg.Id
            ORDER BY pg.RowNo;

            SELECT (SELECT COUNT(1) FROM dbo.NewsCategory AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM dbo.NewsCategory AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS TotalCount
            OPTION (RECOMPILE);
        END
        ELSE
            THROW 50001, 'Unknown ActionId.', 1;

        RETURN;
    END

    -- Node 7: the event categories (a copy of node 6 over dbo.ChurchEventCategory and dbo.ChurchEvent).
    IF @SupportDataId = @EventCategoryNode
    BEGIN
        IF @ActionId = 1
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF EXISTS (SELECT 1 FROM dbo.ChurchEventCategory WITH (UPDLOCK, HOLDLOCK)
                           WHERE Name = @Name AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                INSERT INTO dbo.ChurchEventCategory (DioceseId, Name, IsSystem, CreatedBy) VALUES (@DioceseId, @Name, 0, @CreatedBy);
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
        ELSE IF @ActionId IN (2, 3)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                SELECT @CurrentIsSystem = c.IsSystem
                FROM dbo.ChurchEventCategory AS c WITH (UPDLOCK)
                WHERE c.Id = @Id AND c.IsDeleted = 0 AND (c.DioceseId = @DioceseId OR c.DioceseId IS NULL);

                IF @@ROWCOUNT = 0
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END

                IF @ActionId = 2
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.ChurchEventCategory WITH (UPDLOCK, HOLDLOCK)
                               WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -1 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.ChurchEventCategory SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END
                ELSE
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.ChurchEvent AS n WHERE n.CategoryId = @Id AND n.IsDeleted = 0)
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -4 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.ChurchEventCategory SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END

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
        ELSE IF @ActionId = 4
            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.ChurchEvent AS n WHERE n.CategoryId = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.ChurchEventCategory AS c
            WHERE c.Id = @Id AND c.IsDeleted = 0 AND (c.DioceseId = @DioceseId OR c.DioceseId IS NULL);
        ELSE IF @ActionId = 5
        BEGIN
            DECLARE @EventCategoryPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

            INSERT INTO @EventCategoryPage (Id)
            SELECT x.Id
            FROM (SELECT c.Id, c.Name FROM dbo.ChurchEventCategory AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
                  UNION ALL
                  SELECT c.Id, c.Name FROM dbo.ChurchEventCategory AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.ChurchEvent AS n WHERE n.CategoryId = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @EventCategoryPage AS pg
            INNER JOIN dbo.ChurchEventCategory AS c ON c.Id = pg.Id
            ORDER BY pg.RowNo;

            SELECT (SELECT COUNT(1) FROM dbo.ChurchEventCategory AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM dbo.ChurchEventCategory AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS TotalCount
            OPTION (RECOMPILE);
        END
        ELSE
            THROW 50001, 'Unknown ActionId.', 1;

        RETURN;
    END

    -- Node 8: the newsletter publications (a copy of node 7 over dbo.NewsletterPublication and dbo.Newsletter).
    IF @SupportDataId = @NewsletterPublicationNode
    BEGIN
        IF @ActionId = 1
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF EXISTS (SELECT 1 FROM dbo.NewsletterPublication WITH (UPDLOCK, HOLDLOCK)
                           WHERE Name = @Name AND IsDeleted = 0 AND ((DioceseId = @DioceseId AND ParishId IS NULL) OR DioceseId IS NULL))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                INSERT INTO dbo.NewsletterPublication (DioceseId, Name, IsSystem, CreatedBy) VALUES (@DioceseId, @Name, 0, @CreatedBy);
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
        ELSE IF @ActionId IN (2, 3)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                SELECT @CurrentIsSystem = c.IsSystem
                FROM dbo.NewsletterPublication AS c WITH (UPDLOCK)
                WHERE c.Id = @Id AND c.IsDeleted = 0 AND ((c.DioceseId = @DioceseId AND c.ParishId IS NULL) OR c.DioceseId IS NULL);

                IF @@ROWCOUNT = 0
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END

                IF @ActionId = 2
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.NewsletterPublication WITH (UPDLOCK, HOLDLOCK)
                               WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND ((DioceseId = @DioceseId AND ParishId IS NULL) OR DioceseId IS NULL))
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -1 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.NewsletterPublication SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END
                ELSE
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.Newsletter AS n WHERE n.PublicationId = @Id AND n.IsDeleted = 0)
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -4 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.NewsletterPublication SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END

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
        ELSE IF @ActionId = 4
            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.Newsletter AS n WHERE n.PublicationId = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.NewsletterPublication AS c
            WHERE c.Id = @Id AND c.IsDeleted = 0 AND ((c.DioceseId = @DioceseId AND c.ParishId IS NULL) OR c.DioceseId IS NULL);
        ELSE IF @ActionId = 5
        BEGIN
            DECLARE @PublicationPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

            INSERT INTO @PublicationPage (Id)
            SELECT x.Id
            FROM (SELECT c.Id, c.Name FROM dbo.NewsletterPublication AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
                  UNION ALL
                  SELECT c.Id, c.Name FROM dbo.NewsletterPublication AS c WHERE c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.Newsletter AS n WHERE n.PublicationId = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @PublicationPage AS pg
            INNER JOIN dbo.NewsletterPublication AS c ON c.Id = pg.Id
            ORDER BY pg.RowNo;

            SELECT (SELECT COUNT(1) FROM dbo.NewsletterPublication AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM dbo.NewsletterPublication AS c WHERE c.DioceseId = @DioceseId AND c.ParishId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS TotalCount
            OPTION (RECOMPILE);
        END
        ELSE
            THROW 50001, 'Unknown ActionId.', 1;

        RETURN;
    END

    -- Node 9: the circular issuers (a copy of node 8 over dbo.CircularIssuer and dbo.Circular.IssuedById).
    IF @SupportDataId = @CircularIssuerNode
    BEGIN
        IF @ActionId = 1
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF EXISTS (SELECT 1 FROM dbo.CircularIssuer WITH (UPDLOCK, HOLDLOCK)
                           WHERE Name = @Name AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                INSERT INTO dbo.CircularIssuer (DioceseId, Name, IsSystem, CreatedBy) VALUES (@DioceseId, @Name, 0, @CreatedBy);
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
        ELSE IF @ActionId IN (2, 3)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                SELECT @CurrentIsSystem = c.IsSystem
                FROM dbo.CircularIssuer AS c WITH (UPDLOCK)
                WHERE c.Id = @Id AND c.IsDeleted = 0 AND (c.DioceseId = @DioceseId OR c.DioceseId IS NULL);

                IF @@ROWCOUNT = 0
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END

                IF @ActionId = 2
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.CircularIssuer WITH (UPDLOCK, HOLDLOCK)
                               WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -1 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.CircularIssuer SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END
                ELSE
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.Circular AS n WHERE n.IssuedById = @Id AND n.IsDeleted = 0)
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -4 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.CircularIssuer SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END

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
        ELSE IF @ActionId = 4
            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.Circular AS n WHERE n.IssuedById = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.CircularIssuer AS c
            WHERE c.Id = @Id AND c.IsDeleted = 0 AND (c.DioceseId = @DioceseId OR c.DioceseId IS NULL);
        ELSE IF @ActionId = 5
        BEGIN
            DECLARE @IssuerPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

            INSERT INTO @IssuerPage (Id)
            SELECT x.Id
            FROM (SELECT c.Id, c.Name FROM dbo.CircularIssuer AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
                  UNION ALL
                  SELECT c.Id, c.Name FROM dbo.CircularIssuer AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.Circular AS n WHERE n.IssuedById = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @IssuerPage AS pg
            INNER JOIN dbo.CircularIssuer AS c ON c.Id = pg.Id
            ORDER BY pg.RowNo;

            SELECT (SELECT COUNT(1) FROM dbo.CircularIssuer AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM dbo.CircularIssuer AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS TotalCount
            OPTION (RECOMPILE);
        END
        ELSE
            THROW 50001, 'Unknown ActionId.', 1;

        RETURN;
    END

    -- Node 10: the circular categories (a copy of node 8 over dbo.CircularCategory and dbo.Circular.CategoryId).
    IF @SupportDataId = @CircularCategoryNode
    BEGIN
        IF @ActionId = 1
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF EXISTS (SELECT 1 FROM dbo.CircularCategory WITH (UPDLOCK, HOLDLOCK)
                           WHERE Name = @Name AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                INSERT INTO dbo.CircularCategory (DioceseId, Name, IsSystem, CreatedBy) VALUES (@DioceseId, @Name, 0, @CreatedBy);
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
        ELSE IF @ActionId IN (2, 3)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                SELECT @CurrentIsSystem = c.IsSystem
                FROM dbo.CircularCategory AS c WITH (UPDLOCK)
                WHERE c.Id = @Id AND c.IsDeleted = 0 AND (c.DioceseId = @DioceseId OR c.DioceseId IS NULL);

                IF @@ROWCOUNT = 0
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END

                IF @ActionId = 2
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.CircularCategory WITH (UPDLOCK, HOLDLOCK)
                               WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -1 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.CircularCategory SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END
                ELSE
                BEGIN
                    IF EXISTS (SELECT 1 FROM dbo.Circular AS n WHERE n.CategoryId = @Id AND n.IsDeleted = 0)
                    BEGIN
                        COMMIT TRANSACTION;
                        SELECT -4 AS Result;
                        RETURN;
                    END

                    UPDATE dbo.CircularCategory SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;
                END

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
        ELSE IF @ActionId = 4
            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.Circular AS n WHERE n.CategoryId = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.CircularCategory AS c
            WHERE c.Id = @Id AND c.IsDeleted = 0 AND (c.DioceseId = @DioceseId OR c.DioceseId IS NULL);
        ELSE IF @ActionId = 5
        BEGIN
            DECLARE @CircularCategoryPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

            INSERT INTO @CircularCategoryPage (Id)
            SELECT x.Id
            FROM (SELECT c.Id, c.Name FROM dbo.CircularCategory AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
                  UNION ALL
                  SELECT c.Id, c.Name FROM dbo.CircularCategory AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.Circular AS n WHERE n.CategoryId = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @CircularCategoryPage AS pg
            INNER JOIN dbo.CircularCategory AS c ON c.Id = pg.Id
            ORDER BY pg.RowNo;

            SELECT (SELECT COUNT(1) FROM dbo.CircularCategory AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM dbo.CircularCategory AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS TotalCount
            OPTION (RECOMPILE);
        END
        ELSE
            THROW 50001, 'Unknown ActionId.', 1;

        RETURN;
    END

    IF @ActionId = 1        -- insert a role of the diocese
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK)
                       WHERE Name = @Name AND IsDeleted = 0 AND ((DioceseId = @DioceseId) OR (RoleType IN (0, 1) AND DioceseId IS NULL AND ParishId IS NULL)))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Role (Name, RoleType, DioceseId, IsSystem, CreatedBy) VALUES (@Name, @DioceseRoleType, @DioceseId, 0, @CreatedBy);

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
    ELSE IF @ActionId = 2   -- rename a role of the diocese
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentIsSystem = CASE WHEN r.DioceseId IS NULL THEN 1 ELSE 0 END
            FROM dbo.Role AS r WITH (UPDLOCK)
            WHERE r.Id = @Id AND r.IsDeleted = 0
              AND ((r.RoleType IN (0, 1) AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @DioceseRoleType AND r.DioceseId = @DioceseId));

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

            IF EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK)
                       WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND ((DioceseId = @DioceseId) OR (RoleType IN (0, 1) AND DioceseId IS NULL AND ParishId IS NULL)))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE dbo.Role SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;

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
    ELSE IF @ActionId = 3   -- delete a role of the diocese
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentIsSystem = CASE WHEN r.DioceseId IS NULL THEN 1 ELSE 0 END
            FROM dbo.Role AS r WITH (UPDLOCK)
            WHERE r.Id = @Id AND r.IsDeleted = 0
              AND ((r.RoleType IN (0, 1) AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @DioceseRoleType AND r.DioceseId = @DioceseId));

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

            IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u WITH (INDEX (IX_UserDetails_DioceseId_PrimaryRoleId)) WHERE u.DioceseId = @DioceseId AND u.PrimaryRoleId = @Id AND u.IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId AND u.IsDeleted = 0 WHERE ur.RoleId = @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result;
                RETURN;
            END

            DELETE FROM Diocese.ModuleRight WHERE RoleId = @Id AND DioceseId = @DioceseId;

            UPDATE dbo.Role SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        IF @SupportDataId = 1
            SELECT r.Id, r.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName,
                   CAST(CASE WHEN r.DioceseId IS NULL THEN 1 ELSE 0 END AS bit) AS IsSystem,
                   CAST(CASE WHEN r.DioceseId IS NULL THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WITH (INDEX (IX_UserDetails_DioceseId_PrimaryRoleId)) WHERE u.DioceseId = @DioceseId AND u.PrimaryRoleId = r.Id AND u.IsDeleted = 0)
                               OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId AND u.IsDeleted = 0 WHERE ur.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.Role AS r
            WHERE r.Id = @Id AND r.IsDeleted = 0
              AND ((r.RoleType IN (0, 1) AND r.DioceseId IS NULL AND r.ParishId IS NULL) OR (r.RoleType = @DioceseRoleType AND r.DioceseId = @DioceseId));
        ELSE IF @SupportDataId = 2
            SELECT d.Id, d.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, CAST(1 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM dbo.Designation AS d
            WHERE d.Id = @Id AND d.IsActive = 1;
        ELSE IF @SupportDataId = 3
            SELECT e.Id, e.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, CAST(1 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM dbo.EducationLevel AS e
            WHERE e.Id = @Id AND e.IsActive = 1;
        ELSE IF @SupportDataId = 4
            SELECT p.Id, p.Name, p.EducationLevelId, e.Name AS EducationLevelName, CAST(1 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM dbo.EducationProgram AS p
            INNER JOIN dbo.EducationLevel AS e ON e.Id = p.EducationLevelId
            WHERE p.Id = @Id AND p.IsActive = 1;
        ELSE
            SELECT m.Id, m.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, CAST(1 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM dbo.ManagementRole AS m
            WHERE m.Id = @Id AND m.IsActive = 1;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        IF @SupportDataId = 1
        BEGIN
            -- The page of ids is chosen first from the two name-ordered ranges (the global roles by IX_Role_Name, the diocese's roles by UX_Role_DioceseId_Name, merged), then only the rows of the
            -- page get their InUse flag: the flag is never computed for the rows that are skipped or not shown.
            DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

            INSERT INTO @Page (Id)
            SELECT x.Id
            FROM (SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE r.IsDeleted = 0 AND r.RoleType IN (0, 1) AND r.DioceseId IS NULL AND r.ParishId IS NULL AND (@Search IS NULL OR r.Name LIKE @Search + N'%')
                  UNION ALL
                  SELECT r.Id, r.Name
                  FROM dbo.Role AS r
                  WHERE r.IsDeleted = 0 AND r.RoleType = @DioceseRoleType AND r.DioceseId = @DioceseId AND (@Search IS NULL OR r.Name LIKE @Search + N'%')) AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT r.Id, r.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName,
                   CAST(CASE WHEN r.DioceseId IS NULL THEN 1 ELSE 0 END AS bit) AS IsSystem,
                   CAST(CASE WHEN r.DioceseId IS NULL THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WITH (INDEX (IX_UserDetails_DioceseId_PrimaryRoleId)) WHERE u.DioceseId = @DioceseId AND u.PrimaryRoleId = r.Id AND u.IsDeleted = 0)
                               OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId AND u.IsDeleted = 0 WHERE ur.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @Page AS pg
            INNER JOIN dbo.Role AS r ON r.Id = pg.Id
            ORDER BY pg.RowNo;

            SELECT (SELECT COUNT(1) FROM dbo.Role AS r WHERE r.IsDeleted = 0 AND r.RoleType IN (0, 1) AND r.DioceseId IS NULL AND r.ParishId IS NULL AND (@Search IS NULL OR r.Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM dbo.Role AS r WHERE r.IsDeleted = 0 AND r.RoleType = @DioceseRoleType AND r.DioceseId = @DioceseId AND (@Search IS NULL OR r.Name LIKE @Search + N'%')) AS TotalCount
            OPTION (RECOMPILE);
        END
        ELSE IF @SupportDataId = 2
        BEGIN
            SELECT d.Id, d.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, CAST(1 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM dbo.Designation AS d
            WHERE d.IsActive = 1 AND (@Search IS NULL OR d.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Name END ASC, CASE WHEN @SortDescending = 1 THEN d.Name END DESC, d.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount FROM dbo.Designation AS d WHERE d.IsActive = 1 AND (@Search IS NULL OR d.Name LIKE @Search + N'%') OPTION (RECOMPILE);
        END
        ELSE IF @SupportDataId = 3
        BEGIN
            SELECT e.Id, e.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, CAST(1 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM dbo.EducationLevel AS e
            WHERE e.IsActive = 1 AND (@Search IS NULL OR e.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN e.Name END ASC, CASE WHEN @SortDescending = 1 THEN e.Name END DESC, e.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount FROM dbo.EducationLevel AS e WHERE e.IsActive = 1 AND (@Search IS NULL OR e.Name LIKE @Search + N'%') OPTION (RECOMPILE);
        END
        ELSE IF @SupportDataId = 4
        BEGIN
            SELECT p.Id, p.Name, p.EducationLevelId, e.Name AS EducationLevelName, CAST(1 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM dbo.EducationProgram AS p
            INNER JOIN dbo.EducationLevel AS e ON e.Id = p.EducationLevelId
            WHERE p.IsActive = 1 AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'educationLevel' AND @SortDescending = 0 THEN e.Name END ASC, CASE WHEN @SortBy = N'educationLevel' AND @SortDescending = 1 THEN e.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Name END ASC, CASE WHEN @SortDescending = 1 THEN p.Name END DESC, p.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount FROM dbo.EducationProgram AS p WHERE p.IsActive = 1 AND (@Search IS NULL OR p.Name LIKE @Search + N'%') OPTION (RECOMPILE);
        END
        ELSE
        BEGIN
            SELECT m.Id, m.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, CAST(1 AS bit) AS IsSystem, CAST(0 AS bit) AS InUse
            FROM dbo.ManagementRole AS m
            WHERE m.IsActive = 1 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN m.Name END ASC, CASE WHEN @SortDescending = 1 THEN m.Name END DESC, m.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT COUNT(1) AS TotalCount FROM dbo.ManagementRole AS m WHERE m.IsActive = 1 AND (@Search IS NULL OR m.Name LIKE @Search + N'%') OPTION (RECOMPILE);
        END
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Newsletter_Manage
    @ActionId         int,
    @DioceseId        int,
    @ParishId         int                = NULL,
    @CallerId         int,
    @CanManage        bit                = 0,
    @Id               int                = NULL,
    @PublicationId    int                = NULL,
    @Title            nvarchar(200)      = NULL,
    @IssuePeriod      nvarchar(100)      = NULL,
    @IssueDate        date               = NULL,
    @ShortDescription nvarchar(500)      = NULL,
    @SourceType       tinyint            = NULL,
    @ExternalUrl      nvarchar(500)      = NULL,
    @IsCurrent        bit                = NULL,
    @Status           tinyint            = NULL,
    @PublishAt        datetime2(0)       = NULL,
    @ExpiresAt        datetime2(0)       = NULL,
    @IsFeatured       bit                = NULL,
    @AllParishes      bit                = NULL,
    @ParishIds        dbo.NewsIdListType READONLY,
    @RoleIds          dbo.NewsIdListType READONLY,
    @NewsletterId     int                = NULL,
    @Kind             tinyint            = NULL,
    @OriginalName     nvarchar(255)      = NULL,
    @StoredName       nvarchar(100)      = NULL,
    @ContentType      nvarchar(100)      = NULL,
    @SizeBytes        int                = NULL,
    @Source           tinyint            = NULL,
    @Year             int                = NULL,
    @PageNumber       int                = 1,
    @PageSize         int                = 10,
    @Search           nvarchar(100)      = NULL,
    @SortBy           nvarchar(50)       = NULL,
    @SortDescending   bit                = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 11
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Published tinyint = 2, @GlobalRoleType tinyint = 0, @ParishRoleType tinyint = 2, @IssueFileKind tinyint = 2, @FileSource tinyint = 1;
    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @IsDiocesePortal bit = CASE WHEN @ParishId IS NULL THEN 1 ELSE 0 END;

    -- The roles the portal offers (actions 1, 2 and 6).
    DECLARE @OfferedRoles TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL);
    IF @ActionId IN (1, 2, 6)
        INSERT INTO @OfferedRoles (Id, Name)
        SELECT r.Id, r.Name
        FROM dbo.Role AS r
        WHERE r.IsDeleted = 0
          AND ((r.RoleType = @GlobalRoleType AND r.DioceseId IS NULL AND r.ParishId IS NULL)
               OR (@IsDiocesePortal = 0 AND r.RoleType = @ParishRoleType AND r.ParishId = @ParishId));

    -- Options (6).
    IF @ActionId = 6
    BEGIN
        SELECT p.Id, p.Name, p.IsSystem
        FROM dbo.NewsletterPublication AS p
        WHERE p.IsDeleted = 0 AND (p.DioceseId IS NULL OR (p.DioceseId = @DioceseId AND (p.ParishId IS NULL OR p.ParishId = @ParishId)))
        ORDER BY p.Name, p.Id;

        SELECT o.Id, o.Name FROM @OfferedRoles AS o ORDER BY o.Name, o.Id;

        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE @IsDiocesePortal = 1 AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    -- The roles the caller holds (the role match of actions 4, 5 and 9).
    DECLARE @Held TABLE (RoleId int NOT NULL PRIMARY KEY);
    IF @ActionId IN (4, 5, 9)
        INSERT INTO @Held (RoleId)
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IS NOT NULL
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @CallerId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0;

    -- Get by id (4) and file info (9): the one newsletter, when the caller may see it.
    IF @ActionId IN (4, 9)
    BEGIN
        DECLARE @VisibleId int = NULL, @Editable bit = 0;
        DECLARE @Target int = CASE WHEN @ActionId = 4 THEN @Id ELSE @NewsletterId END;

        SELECT @VisibleId = n.Id,
               @Editable = CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END
        FROM dbo.Newsletter AS n
        WHERE n.Id = @Target AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
          AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL
                AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now))))
               OR (@IsDiocesePortal = 0 AND n.ParishId = @ParishId
                   AND (@CanManage = 1
                        OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                            AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                                 OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id)))))
               OR (@IsDiocesePortal = 0 AND n.ParishId IS NULL
                   AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                   AND (n.AllParishes = 1 OR EXISTS (SELECT 1 FROM dbo.NewsletterParish AS np WHERE np.NewsletterId = n.Id AND np.ParishId = @ParishId))
                   AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                        OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))));

        IF @ActionId = 9
        BEGIN
            IF @Kind IS NULL
                SELECT n.CoverStoredName AS StoredName, n.CoverOriginalName AS OriginalName,
                       CASE WHEN n.CoverStoredName LIKE N'%.png' THEN N'image/png' ELSE N'image/jpeg' END AS ContentType
                FROM dbo.Newsletter AS n
                WHERE n.Id = @VisibleId AND n.CoverStoredName IS NOT NULL;
            ELSE
                SELECT f.StoredName, f.OriginalName, f.ContentType
                FROM dbo.NewsletterFile AS f
                WHERE f.NewsletterId = @VisibleId AND f.Kind = @Kind;
            RETURN;
        END

        SELECT n.Id, n.ParishId, n.PublicationId, p.Name AS PublicationName, n.Title, n.IssuePeriod, CONVERT(char(10), n.IssueDate, 23) AS IssueDate, n.ShortDescription,
               n.SourceType, n.ExternalUrl, n.CoverOriginalName, n.IsCurrent, n.Status, CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt,
               CONVERT(nvarchar(19), n.ExpiresAt, 126) + N'Z' AS ExpiresAt, n.IsFeatured, n.AllParishes, CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               @Editable AS IsEditable, CAST(CASE WHEN n.CoverStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.NewsletterFile AS f WHERE f.NewsletterId = n.Id) THEN 1 ELSE 0 END AS bit) AS HasFile
        FROM dbo.Newsletter AS n
        INNER JOIN dbo.NewsletterPublication AS p ON p.Id = n.PublicationId
        WHERE n.Id = @VisibleId;

        SELECT p.Id, p.Name
        FROM dbo.NewsletterParish AS np
        INNER JOIN dbo.Parish AS p ON p.Id = np.ParishId
        WHERE np.NewsletterId = @VisibleId AND @IsDiocesePortal = 1
        ORDER BY p.Name, p.Id;

        SELECT r.Id, r.Name
        FROM dbo.NewsletterRole AS nr
        INNER JOIN dbo.Role AS r ON r.Id = nr.RoleId
        WHERE nr.NewsletterId = @VisibleId
        ORDER BY r.Name, r.Id;

        SELECT f.Id, f.Kind, f.OriginalName, f.ContentType, f.SizeBytes
        FROM dbo.NewsletterFile AS f
        WHERE f.NewsletterId = @VisibleId
        ORDER BY f.Kind, f.Id;
        RETURN;
    END

    -- List (5): the visible set as four branches (each a seek on its own index; the branches the caller's portal and @Source do not need are pruned by RECOMPILE), the page
    -- of ids first, then the columns of the page rows, then the count.
    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @Pattern nvarchar(302) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @SortKey nvarchar(20) = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'issueDate') THEN @SortBy ELSE N'issueDate' END;
        DECLARE @Descending bit = CASE WHEN @SortBy IN (N'title', N'status', N'publishAt', N'issueDate') THEN @SortDescending ELSE 1 END;
        DECLARE @YearFrom date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEFROMPARTS(@Year, 1, 1) END;
        DECLARE @YearTo date = CASE WHEN @Year IS NULL THEN NULL ELSE DATEADD(YEAR, 1, DATEFROMPARTS(@Year, 1, 1)) END;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.PublishAt, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.NewsletterParish AS np
            INNER JOIN dbo.Newsletter AS n ON n.Id = np.NewsletterId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
        )
        INSERT INTO @Page (Id)
        SELECT v.Id
        FROM Visible AS v
        WHERE (@Pattern IS NULL
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.NewsletterPublication AS sp WHERE sp.Id = v.PublicationId AND sp.Name LIKE @Pattern)
               OR v.IssuePeriod LIKE @Pattern
               OR CONVERT(varchar(10), v.IssueDate, 101) LIKE @Pattern
               OR CASE WHEN v.IsCurrent = 1 THEN N'Current' END LIKE @Pattern
               OR CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Archived' END LIKE @Pattern
               OR CASE WHEN v.IsFeatured = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
          AND (@PublicationId IS NULL OR v.PublicationId = @PublicationId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@IsCurrent IS NULL OR v.IsCurrent = @IsCurrent)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        ORDER BY CASE WHEN @SortKey = N'title' AND @Descending = 0 THEN v.Title END ASC,
                 CASE WHEN @SortKey = N'title' AND @Descending = 1 THEN v.Title END DESC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 0 THEN v.PublishAt END ASC,
                 CASE WHEN @SortKey = N'publishAt' AND @Descending = 1 THEN v.PublishAt END DESC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 0 THEN v.Status END ASC,
                 CASE WHEN @SortKey = N'status' AND @Descending = 1 THEN v.Status END DESC,
                 CASE WHEN @SortKey = N'issueDate' AND @Descending = 0 THEN v.IssueDate END ASC,
                 CASE WHEN @SortKey = N'issueDate' AND @Descending = 1 THEN v.IssueDate END DESC,
                 CASE WHEN @Descending = 0 THEN v.Id END ASC,
                 v.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT n.Id, n.Title, p.Name AS PublicationName, n.IssuePeriod, CONVERT(char(10), n.IssueDate, 23) AS IssueDate, n.SourceType, n.ExternalUrl,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.NewsletterFile AS f WHERE f.NewsletterId = n.Id) THEN 1 ELSE 0 END AS bit) AS HasFile,
               CAST(CASE WHEN n.CoverStoredName IS NULL THEN 0 ELSE 1 END AS bit) AS HasCover, n.IsCurrent, n.Status,
               CONVERT(nvarchar(19), n.PublishAt, 126) + N'Z' AS PublishAt, n.IsFeatured,
               CAST(CASE WHEN n.ParishId IS NULL THEN 1 ELSE 0 END AS bit) AS IsDiocese,
               CAST(CASE WHEN @CanManage = 1 AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsEditable
        FROM @Page AS pg
        INNER JOIN dbo.Newsletter AS n ON n.Id = pg.Id
        INNER JOIN dbo.NewsletterPublication AS p ON p.Id = n.PublicationId
        ORDER BY pg.RowNo;

        WITH Visible AS
        (
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 1 AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
              AND (@CanManage = 1 OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 1) AND n.DioceseId = @DioceseId AND n.ParishId = @ParishId AND n.IsDeleted = 0
              AND (@CanManage = 1
                   OR (n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
                       AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                            OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.Newsletter AS n
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 1 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
            UNION ALL
            SELECT n.Id, n.Title, n.IssuePeriod, n.IssueDate, n.Status, n.PublicationId, n.IsFeatured, n.IsCurrent
            FROM dbo.NewsletterParish AS np
            INNER JOIN dbo.Newsletter AS n ON n.Id = np.NewsletterId
            WHERE @IsDiocesePortal = 0 AND ISNULL(@Source, 0) IN (0, 2) AND np.ParishId = @ParishId
              AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.AllParishes = 0 AND n.IsDeleted = 0
              AND n.Status = @Published AND n.PublishAt <= @Now AND (n.ExpiresAt IS NULL OR n.ExpiresAt > @Now)
              AND (NOT EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr WHERE nr.NewsletterId = n.Id)
                   OR EXISTS (SELECT 1 FROM dbo.NewsletterRole AS nr INNER JOIN @Held AS h ON h.RoleId = nr.RoleId WHERE nr.NewsletterId = n.Id))
        )
        SELECT COUNT(1) AS TotalCount
        FROM Visible AS v
        WHERE (@Pattern IS NULL
               OR v.Title LIKE @Pattern
               OR EXISTS (SELECT 1 FROM dbo.NewsletterPublication AS sp WHERE sp.Id = v.PublicationId AND sp.Name LIKE @Pattern)
               OR v.IssuePeriod LIKE @Pattern
               OR CONVERT(varchar(10), v.IssueDate, 101) LIKE @Pattern
               OR CASE WHEN v.IsCurrent = 1 THEN N'Current' END LIKE @Pattern
               OR CASE v.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Archived' END LIKE @Pattern
               OR CASE WHEN v.IsFeatured = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
          AND (@PublicationId IS NULL OR v.PublicationId = @PublicationId)
          AND (@Status IS NULL OR v.Status = @Status)
          AND (@IsFeatured IS NULL OR v.IsFeatured = @IsFeatured)
          AND (@IsCurrent IS NULL OR v.IsCurrent = @IsCurrent)
          AND (@YearFrom IS NULL OR (v.IssueDate >= @YearFrom AND v.IssueDate < @YearTo))
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The actions that change an existing newsletter (2, 3, 7, 8, 10, 11): the newsletter must be a live newsletter of the caller's scope, and the caller must manage the feature.
    DECLARE @Item int = CASE WHEN @ActionId IN (2, 3, 11) THEN @Id ELSE @NewsletterId END;
    IF @ActionId IN (2, 3, 7, 8, 10, 11)
       AND (@CanManage = 0
            OR NOT EXISTS (SELECT 1 FROM dbo.Newsletter AS n
                           WHERE n.Id = @Item AND n.DioceseId = @DioceseId AND n.IsDeleted = 0
                             AND ((@IsDiocesePortal = 1 AND n.ParishId IS NULL) OR n.ParishId = @ParishId)))
    BEGIN
        IF @ActionId = 8
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
        ELSE IF @ActionId IN (7, 10)
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
        ELSE
            SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE dbo.Newsletter SET IsDeleted = 1, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @NewFileId int;
        DECLARE @Replaced TABLE (StoredName nvarchar(100) NOT NULL);
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The newsletter row is locked so two uploads at once cannot both keep a file.
            UPDATE dbo.Newsletter SET UpdatedAt = UpdatedAt WHERE Id = @NewsletterId;

            DELETE FROM dbo.NewsletterFile OUTPUT deleted.StoredName INTO @Replaced (StoredName) WHERE NewsletterId = @NewsletterId AND Kind = @IssueFileKind;

            INSERT INTO dbo.NewsletterFile (NewsletterId, Kind, OriginalName, StoredName, ContentType, SizeBytes, CreatedBy)
            VALUES (@NewsletterId, @IssueFileKind, @OriginalName, @StoredName, @ContentType, @SizeBytes, @CallerId);
            SET @NewFileId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewFileId AS Result, (SELECT TOP (1) StoredName FROM @Replaced) AS PreviousStoredName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Newsletter WHERE Id = @NewsletterId AND Status = @Published AND SourceType = @FileSource)
        BEGIN
            SELECT -9 AS Result, CAST(NULL AS nvarchar(100)) AS StoredName;
            RETURN;
        END

        DECLARE @Removed TABLE (StoredName nvarchar(100) NOT NULL);
        DELETE FROM dbo.NewsletterFile OUTPUT deleted.StoredName INTO @Removed (StoredName) WHERE NewsletterId = @NewsletterId AND Kind = @IssueFileKind;
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 0 END AS Result, (SELECT TOP (1) StoredName FROM @Removed) AS StoredName;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        DECLARE @Previous TABLE (PreviousStoredName nvarchar(100) NULL);
        IF @StoredName IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.Newsletter WHERE Id = @NewsletterId AND CoverStoredName IS NOT NULL)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(100)) AS PreviousStoredName;
            RETURN;
        END

        UPDATE dbo.Newsletter
        SET CoverOriginalName = CASE WHEN @StoredName IS NULL THEN NULL ELSE @OriginalName END, CoverStoredName = @StoredName, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT deleted.CoverStoredName INTO @Previous (PreviousStoredName)
        WHERE Id = @NewsletterId;

        SELECT 1 AS Result, (SELECT TOP (1) PreviousStoredName FROM @Previous) AS PreviousStoredName;
        RETURN;
    END

    -- Set current (11): the other current issue of the same publication and owner (the caller's scope: the diocese, or the parish) is cleared in the same transaction.
    IF @ActionId = 11
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @CurrentPublicationId int = (SELECT PublicationId FROM dbo.Newsletter WITH (UPDLOCK) WHERE Id = @Id);
            IF ISNULL(@IsCurrent, 0) = 1
            BEGIN
                IF @IsDiocesePortal = 1
                    UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
                    WHERE DioceseId = @DioceseId AND PublicationId = @CurrentPublicationId AND ParishId IS NULL AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> @Id;
                ELSE
                    UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
                    WHERE DioceseId = @DioceseId AND PublicationId = @CurrentPublicationId AND ParishId = @ParishId AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> @Id;
            END

            UPDATE dbo.Newsletter SET IsCurrent = ISNULL(@IsCurrent, 0), UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    -- Insert (1) and update (2): an insert needs the right too.
    IF @ActionId = 1 AND @CanManage = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.NewsletterPublication AS p WHERE p.Id = @PublicationId AND p.IsDeleted = 0 AND (p.DioceseId IS NULL OR (p.DioceseId = @DioceseId AND (p.ParishId IS NULL OR p.ParishId = @ParishId))))
    BEGIN
        SELECT -5 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM @RoleIds AS x WHERE NOT EXISTS (SELECT 1 FROM @OfferedRoles AS o WHERE o.Id = x.Id))
    BEGIN
        SELECT -6 AS Result;
        RETURN;
    END

    DECLARE @StoreAllParishes bit = CASE WHEN @IsDiocesePortal = 1 THEN ISNULL(@AllParishes, 0) ELSE 0 END;
    IF @IsDiocesePortal = 1
       AND ((@StoreAllParishes = 0 AND NOT EXISTS (SELECT 1 FROM @ParishIds))
            OR EXISTS (SELECT 1 FROM @ParishIds AS x
                       WHERE NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = x.Id AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0)))
    BEGIN
        SELECT -7 AS Result;
        RETURN;
    END

    -- A Published File newsletter needs its file (never there on an insert).
    IF @Status = @Published AND @SourceType = @FileSource
       AND (@ActionId = 1 OR NOT EXISTS (SELECT 1 FROM dbo.NewsletterFile AS f WHERE f.NewsletterId = @Id AND f.Kind = @IssueFileKind))
    BEGIN
        SELECT -9 AS Result;
        RETURN;
    END

    -- The values a choice switches off are stored NULL (the form may still carry them).
    SET @Title = LTRIM(RTRIM(@Title));
    SET @IsCurrent = ISNULL(@IsCurrent, 0);
    IF @SourceType = @FileSource
        SET @ExternalUrl = NULL;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- At most one current issue per publication and owner: the other one is cleared first (UX_Newsletter_Current is the backstop).
        IF @IsCurrent = 1 AND @IsDiocesePortal = 1
            UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE DioceseId = @DioceseId AND PublicationId = @PublicationId AND ParishId IS NULL AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0);
        ELSE IF @IsCurrent = 1
            UPDATE dbo.Newsletter SET IsCurrent = 0, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE DioceseId = @DioceseId AND PublicationId = @PublicationId AND ParishId = @ParishId AND IsCurrent = 1 AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0);

        IF @ActionId = 1
        BEGIN
            INSERT INTO dbo.Newsletter (DioceseId, ParishId, PublicationId, Title, IssuePeriod, IssueDate, ShortDescription, SourceType, ExternalUrl, IsCurrent, Status, PublishAt,
                                        ExpiresAt, IsFeatured, AllParishes, CreatedBy)
            VALUES (@DioceseId, @ParishId, @PublicationId, @Title, @IssuePeriod, @IssueDate, @ShortDescription, @SourceType, @ExternalUrl, @IsCurrent, @Status, @PublishAt,
                    @ExpiresAt, ISNULL(@IsFeatured, 0), @StoreAllParishes, @CallerId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE dbo.Newsletter
            SET PublicationId = @PublicationId, Title = @Title, IssuePeriod = @IssuePeriod, IssueDate = @IssueDate, ShortDescription = @ShortDescription, SourceType = @SourceType,
                ExternalUrl = @ExternalUrl, IsCurrent = @IsCurrent, Status = @Status, PublishAt = @PublishAt, ExpiresAt = @ExpiresAt, IsFeatured = ISNULL(@IsFeatured, 0),
                AllParishes = @StoreAllParishes, UpdatedBy = @CallerId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            DELETE FROM dbo.NewsletterParish WHERE NewsletterId = @Id;
            DELETE FROM dbo.NewsletterRole WHERE NewsletterId = @Id;
        END

        IF @IsDiocesePortal = 1 AND @StoreAllParishes = 0
            INSERT INTO dbo.NewsletterParish (NewsletterId, ParishId) SELECT @Id, x.Id FROM @ParishIds AS x;

        INSERT INTO dbo.NewsletterRole (NewsletterId, RoleId) SELECT @Id, x.Id FROM @RoleIds AS x;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_NewsletterSubscription_Manage
    @ActionId      int,
    @ParishId      int,
    @UserId        int,
    @PublicationId int = NULL,
    @IsSubscribed  bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId);

    IF @ActionId = 1
    BEGIN
        SELECT p.Id AS PublicationId, p.Name, ISNULL(s.IsSubscribed, 0) AS IsSubscribed
        FROM dbo.NewsletterPublication AS p
             LEFT JOIN Parish.NewsletterSubscription AS s ON s.PublicationId = p.Id AND s.UserId = @UserId
        WHERE p.IsDeleted = 0 AND (p.IsSystem = 1 OR (p.DioceseId = @DioceseId AND (p.ParishId IS NULL OR p.ParishId = @ParishId)))
        ORDER BY p.Name, p.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.NewsletterPublication WHERE Id = @PublicationId AND IsDeleted = 0 AND (IsSystem = 1 OR (DioceseId = @DioceseId AND (ParishId IS NULL OR ParishId = @ParishId))))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        MERGE Parish.NewsletterSubscription AS t
        USING (SELECT @UserId AS UserId, @PublicationId AS PublicationId) AS s ON t.UserId = s.UserId AND t.PublicationId = s.PublicationId
        WHEN MATCHED THEN UPDATE SET IsSubscribed = @IsSubscribed, UpdatedAt = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN INSERT (UserId, PublicationId, IsSubscribed) VALUES (@UserId, @PublicationId, @IsSubscribed);
        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.NewsletterSubscription SET IsSubscribed = 0, UpdatedAt = SYSUTCDATETIME() WHERE UserId = @UserId AND IsSubscribed = 1;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_NewsletterSubscription_Manage: unknown @ActionId.', 1;
END
GO
