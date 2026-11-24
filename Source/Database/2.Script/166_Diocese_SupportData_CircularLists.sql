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
                           WHERE Name = @Name AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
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
                    IF EXISTS (SELECT 1 FROM dbo.NewsletterPublication WITH (UPDLOCK, HOLDLOCK)
                               WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND (DioceseId = @DioceseId OR DioceseId IS NULL))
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
            WHERE c.Id = @Id AND c.IsDeleted = 0 AND (c.DioceseId = @DioceseId OR c.DioceseId IS NULL);
        ELSE IF @ActionId = 5
        BEGIN
            DECLARE @PublicationPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

            INSERT INTO @PublicationPage (Id)
            SELECT x.Id
            FROM (SELECT c.Id, c.Name FROM dbo.NewsletterPublication AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')
                  UNION ALL
                  SELECT c.Id, c.Name FROM dbo.NewsletterPublication AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS x
            ORDER BY CASE WHEN @SortDescending = 0 THEN x.Name END ASC, CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT c.Id, c.Name, CAST(NULL AS int) AS EducationLevelId, CAST(NULL AS nvarchar(50)) AS EducationLevelName, c.IsSystem,
                   CAST(CASE WHEN c.IsSystem = 1 THEN 0 WHEN EXISTS (SELECT 1 FROM dbo.Newsletter AS n WHERE n.PublicationId = c.Id AND n.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @PublicationPage AS pg
            INNER JOIN dbo.NewsletterPublication AS c ON c.Id = pg.Id
            ORDER BY pg.RowNo;

            SELECT (SELECT COUNT(1) FROM dbo.NewsletterPublication AS c WHERE c.DioceseId IS NULL AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM dbo.NewsletterPublication AS c WHERE c.DioceseId = @DioceseId AND c.IsDeleted = 0 AND (@Search IS NULL OR c.Name LIKE @Search + N'%')) AS TotalCount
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
