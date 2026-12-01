-- ParishAcutis role management (owner request 2026-11-30: the Acutis portal has roles but no page to manage them): the menu feature "Role Details" and ParishAcutis.usp_Role_Manage.
--   17 Role Details  /role-details  (ParishAcutisFeature.Roles)
-- Feature id 17 is free (1 to 16 are used; 11 is inactive and never reused). The menu entry is a top item (Kind 1) with the sort order of User Details (5); it sorts after it by id. Read/Write for role 1
-- Acutis Admin only: every other role gets its right on the User Rights page, like any page. If id 17 already holds a menu with another route the script stops and changes nothing.
-- ParishAcutis.usp_Role_Manage (version 1) works on ParishAcutis.Role (script 051: Id, Name, IsSystem, IsDeleted, audit columns; UX_AcutisRole_Name is unique among the rows that are not deleted):
--   @ActionId 1 insert        -> one row, Result = the new id, or -1 the name exists.
--   @ActionId 2 update        -> one row, Result = 1 done, 0 not found, -1 the name exists, -2 a system role (a system role cannot be renamed).
--   @ActionId 3 delete        -> one row, Result = 1 done, 0 not found, -2 a system role, -3 the role is in use (an account that is not deleted has it). The row is soft deleted (IsDeleted = 1, so the
--                                name can be used again) and its ModuleRight rows are removed in the same transaction.
--   @ActionId 4 get by id     -> one row (Id, Name, IsSystem, UserCount), none when the role does not exist or is deleted.
--   @ActionId 5 get list      -> the page (same columns, @SortBy name / type / users, name by default), then the total count (two result sets). @Search is trimmed, its wildcards are escaped and it is
--                                matched anywhere in the name, in the Type text (System / Custom) and in the Users figure, the columns the grid shows; the page and the count use the same predicate.
-- The role table holds tens of rows at most, so the user count of every role is computed once per call (one aggregate on IX_AcutisUserDetails_RoleId), no per-row subquery.
-- A new role appears at once in the User Details role select (usp_User_Manage ActionId 6) and on the User Rights page (usp_UserRight_Manage ActionId 1, Acutis portal): both read every role that is not deleted.
-- Depends on: 051_ParishAcutis_UserDetails_Role.sql, 020_ParishAcutis_ModuleFeature.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, RoutePath nvarchar(100) NOT NULL, Icon nvarchar(50) NOT NULL);
INSERT INTO @Feature (Id, Title, RoutePath, Icon) VALUES
    (17, N'Role Details', N'/role-details', N'UserCheck');

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> f.RoutePath)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature id 17 already holds another menu; nothing was changed. Choose a free id and update ParishAcutisFeature.', 16, 1);
    RETURN;
END;

DECLARE @SortOrder int = ISNULL((SELECT SortOrder FROM ParishAcutis.ModuleFeature WHERE Id = 5), 5);

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (target.ParentId IS NOT NULL OR target.Title <> source.Title OR target.Kind <> 1 OR ISNULL(target.Icon, N'') <> source.Icon
                  OR target.SortOrder <> @SortOrder OR target.IsActive = 0) THEN
    UPDATE SET ParentId = NULL, Title = source.Title, Kind = 1, Icon = source.Icon, SortOrder = @SortOrder, IsActive = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, NULL, source.Title, 1, source.RoutePath, source.Icon, @SortOrder);

INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);

COMMIT TRANSACTION;
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Role_Manage
    @ActionId       int,
    @Id             int            = NULL,
    @Name           nvarchar(50)   = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewId int, @CurrentIsSystem bit;
    SET @Name = LTRIM(RTRIM(@Name));

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM ParishAcutis.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO ParishAcutis.Role (Name, IsSystem, CreatedBy) VALUES (@Name, 0, @CreatedBy);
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

            SELECT @CurrentIsSystem = IsSystem FROM ParishAcutis.Role WITH (UPDLOCK) WHERE Id = @Id AND IsDeleted = 0;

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

            IF EXISTS (SELECT 1 FROM ParishAcutis.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE ParishAcutis.Role SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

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

            SELECT @CurrentIsSystem = IsSystem FROM ParishAcutis.Role WITH (UPDLOCK) WHERE Id = @Id AND IsDeleted = 0;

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

            IF EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE RoleId = @Id AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            DELETE FROM ParishAcutis.ModuleRight WHERE RoleId = @Id;
            UPDATE ParishAcutis.Role SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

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
        SELECT r.Id, r.Name, r.IsSystem,
               (SELECT COUNT(1) FROM ParishAcutis.UserDetails AS u WHERE u.RoleId = r.Id AND u.IsDeleted = 0) AS UserCount
        FROM ParishAcutis.Role AS r
        WHERE r.Id = @Id AND r.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        DECLARE @Pattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Counts TABLE (RoleId int NOT NULL PRIMARY KEY, UserCount int NOT NULL);
        DECLARE @Matches TABLE (Id int NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL, IsSystem bit NOT NULL, UserCount int NOT NULL);

        INSERT INTO @Counts (RoleId, UserCount)
        SELECT u.RoleId, COUNT(1)
        FROM ParishAcutis.UserDetails AS u
        WHERE u.IsDeleted = 0
        GROUP BY u.RoleId;

        INSERT INTO @Matches (Id, Name, IsSystem, UserCount)
        SELECT r.Id, r.Name, r.IsSystem, ISNULL(c.UserCount, 0)
        FROM ParishAcutis.Role AS r
        LEFT JOIN @Counts AS c ON c.RoleId = r.Id
        WHERE r.IsDeleted = 0
          AND (@Pattern IS NULL OR r.Name LIKE @Pattern OR CASE WHEN r.IsSystem = 1 THEN N'System' ELSE N'Custom' END LIKE @Pattern OR CAST(ISNULL(c.UserCount, 0) AS nvarchar(10)) LIKE @Pattern);

        SELECT m.Id, m.Name, m.IsSystem, m.UserCount
        FROM @Matches AS m
        ORDER BY CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN m.IsSystem END ASC, CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN m.IsSystem END DESC,
                 CASE WHEN @SortBy = N'users' AND @SortDescending = 0 THEN m.UserCount END ASC, CASE WHEN @SortBy = N'users' AND @SortDescending = 1 THEN m.UserCount END DESC,
                 CASE WHEN ISNULL(@SortBy, N'name') NOT IN (N'type', N'users') AND @SortDescending = 1 THEN m.Name END DESC, m.Name ASC, m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Matches;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
