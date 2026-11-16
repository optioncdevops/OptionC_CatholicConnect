-- Diocese.usp_SupportData_Manage version 2 (phase 7, plan check at 100,000 roles): the User Role list (ActionId 5, node 1) of script 095 computed the InUse flag of every role of the
-- diocese before the page was cut, so a deep page cost two index seeks per skipped row (page 2,000 of 20,000 roles: 100,000 reads; at 100,000 roles the call ran for minutes). Now the page of
-- ids is chosen first from the two name-ordered ranges and only the ten rows of the page get their InUse flag; the total is two counts. Nothing else changes: every other action, the
-- parameters, the result sets, the codes and the other nodes are the text of script 095. Script 095 is left as it was applied; this script replaces the procedure.
-- Depends on: 095_Diocese_SupportData.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: IX_Role_Name and UX_Role_DioceseId_Name (the two ordered ranges), PK_Role (the page rows), IX_UserDetails_PrimaryRoleId and IX_UserRole_RoleId (the in-use test of ten rows).
-- Plan check: .claude/phases/Diocese/phase-7-administration/TEST.md (case DB-3, db-plan-094-administration.sql).

CREATE OR ALTER PROCEDURE Diocese.usp_SupportData_Manage
    @ActionId       int,
    @DioceseId      int,
    @SupportDataId  int,
    @Id             int          = NULL,
    @Name           nvarchar(50) = NULL,
    @CreatedBy      int          = NULL,
    @UpdatedBy      int          = NULL,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50) = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseRoleType tinyint = 1, @NewId int, @CurrentIsSystem bit;
    SET @Name = LTRIM(RTRIM(@Name));

    IF @SupportDataId IS NULL OR @SupportDataId NOT IN (1, 2, 3, 4, 5)
        THROW 50002, 'Unknown SupportDataId.', 1;

    IF @ActionId IN (1, 2, 3) AND @SupportDataId <> 1
    BEGIN
        SELECT -6 AS Result;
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

            IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.PrimaryRoleId = @Id AND u.IsDeleted = 0)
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
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.PrimaryRoleId = r.Id AND u.IsDeleted = 0)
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
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.PrimaryRoleId = r.Id AND u.IsDeleted = 0)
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
