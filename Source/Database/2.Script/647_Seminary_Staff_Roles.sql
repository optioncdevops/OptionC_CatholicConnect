-- Seminary Portal, module 2 (Administration): the role of a staff member is chosen from a list defined in the procedure (owner request 2026-12-04: Add Staff is a page and the Role is a
-- dropdown whose id is stored and whose name is shown). Depends on 628 (the procedure restated here) and on 613 / 614 (Seminary.Staff). Safe to run more than once.
-- Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema; no table changes (Seminary.Staff keeps its IsAdmin, IsFormator and IsFaculty flags, which
-- every other procedure reads).
--
-- Seminary.usp_Staff_Manage is restated from 628 with these changes only (every other line, and ActionIds 1 to 8, are as in 628):
--   roles       defined once in the procedure: 1 Admin, 2 Formator, 3 Faculty (@Roles). A person may hold several, so the backend takes a list.
--   parameters  @RoleIds nvarchar(100), a JSON array of role numbers such as [1,3], replaces @IsAdmin, @IsFormator and @IsFaculty; the three flags are derived from it inside the procedure.
--   1 = add, 2 = update    unchanged apart from that (the flags, the default User Rights and the "roles changed" test work as in 628).
--   4 = get, 5 = list      also return RoleIds (comma separated, "1,3") and RoleNames ("Admin, Faculty"); the three flags are still returned.
--   9 = roles (Nine)       new: the roles of the dropdown, Id and Name, by Id.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: as 628.
CREATE OR ALTER PROCEDURE Seminary.usp_Staff_Manage
    @ActionId                 int,
    @UserId                   int            = NULL,
    @SeminaryId               int            = NULL,
    @Id                       int            = NULL,
    @FirstName                nvarchar(100)  = NULL,
    @LastName                 nvarchar(100)  = NULL,
    @Email                    nvarchar(255)  = NULL,
    @Mobile                   nvarchar(30)   = NULL,
    @Password                 nvarchar(40)   = NULL,
    @RoleIds                  nvarchar(100)  = NULL,
    @HasAdministration        bit            = NULL,
    @HasFormationDecisions    bit            = NULL,
    @HasConfidentialDocuments bit            = NULL,
    @StartDate                date           = NULL,
    @EndDate                  date           = NULL,
    @RightsJson               nvarchar(max)  = NULL,
    @PageNumber               int            = 1,
    @PageSize                 int            = 20,
    @Search                   nvarchar(100)  = NULL,
    @SortBy                   nvarchar(50)   = NULL,
    @SortDescending           bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40) = @Password;
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @PasswordEncrypted varbinary(512);
    -- The roles of the staff (the one place they are defined): Id is the role number the API and the form use; the Staff row keeps one flag per role.
    DECLARE @Roles TABLE (Id tinyint PRIMARY KEY, Name nvarchar(50) NOT NULL);
    INSERT INTO @Roles (Id, Name) VALUES (1, N'Admin'), (2, N'Formator'), (3, N'Faculty');
    -- @RoleIds is a JSON array of role numbers, e.g. [1,3] (a person may hold several); the flags below are derived from it.
    DECLARE @IsAdmin bit = CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@RoleIds) AS j WHERE TRY_CAST(j.value AS int) = 1) THEN 1 ELSE 0 END;
    DECLARE @IsFormator bit = CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@RoleIds) AS j WHERE TRY_CAST(j.value AS int) = 2) THEN 1 ELSE 0 END;
    DECLARE @IsFaculty bit = CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(@RoleIds) AS j WHERE TRY_CAST(j.value AS int) = 3) THEN 1 ELSE 0 END;
    DECLARE @Defaults TABLE (Role tinyint, FeatureId int, AccessRight tinyint);
    INSERT INTO @Defaults (Role, FeatureId, AccessRight)
    VALUES (1, 1, 1), (1, 2, 1), (1, 3, 1), (1, 4, 1), (1, 5, 1), (1, 6, 1), (1, 7, 1), (1, 8, 1), (1, 9, 1),
           (2, 1, 1), (2, 3, 1), (2, 4, 1), (2, 5, 1), (2, 7, 2), (2, 8, 1), (2, 9, 1),
           (3, 1, 1), (3, 3, 2), (3, 5, 1), (3, 6, 1), (3, 8, 1);

    IF @ActionId = 1        -- add
    BEGIN
        DECLARE @AccountId int = (SELECT Id FROM Seminary.UserAccount WHERE Email = @Email AND IsDeleted = 0);

        IF @AccountId IS NOT NULL AND EXISTS (SELECT 1 FROM Seminary.Staff WHERE SeminaryId = @SeminaryId AND UserId = @AccountId AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF @AccountId IS NULL AND NULLIF(@GivenPassword, N'') IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @AccountId IS NULL
            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        DECLARE @NewStaffId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @AccountId IS NULL
            BEGIN
                INSERT INTO Seminary.UserAccount (Email, PasswordEncrypted, FirstName, LastName, Mobile, CreatedBy)
                VALUES (@Email, @PasswordEncrypted, @FirstName, @LastName, @Mobile, @UserId);
                SET @AccountId = SCOPE_IDENTITY();
            END

            INSERT INTO Seminary.Staff (SeminaryId, UserId, IsAdmin, IsFormator, IsFaculty, HasAdministration, HasFormationDecisions, HasConfidentialDocuments, StartDate, EndDate, CreatedBy)
            VALUES (@SeminaryId, @AccountId, @IsAdmin, @IsFormator, @IsFaculty, CASE WHEN @IsAdmin = 1 THEN @HasAdministration ELSE 0 END,
                    CASE WHEN @IsAdmin = 1 THEN @HasFormationDecisions ELSE 0 END, @HasConfidentialDocuments, @StartDate, @EndDate, @UserId);
            SET @NewStaffId = SCOPE_IDENTITY();

            INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy)
            SELECT @NewStaffId, d.FeatureId, MIN(d.AccessRight), @UserId
            FROM @Defaults AS d
            WHERE (d.Role = 1 AND @IsAdmin = 1) OR (d.Role = 2 AND @IsFormator = 1) OR (d.Role = 3 AND @IsFaculty = 1)
            GROUP BY d.FeatureId;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @NewStaffId, 1, N'Staff member added.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewStaffId AS Result;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        DECLARE @Old TABLE (UserId int, IsAdmin bit, IsFormator bit, IsFaculty bit, IsAdministrator bit);
        INSERT INTO @Old SELECT UserId, IsAdmin, IsFormator, IsFaculty, IsAdministrator FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Old)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Old WHERE IsAdministrator = 1) AND (@IsAdmin = 0 OR @HasAdministration = 0 OR @HasFormationDecisions = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Old WHERE UserId = @UserId) AND (@IsAdmin = 0 OR @HasAdministration = 0)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        DECLARE @RolesChanged bit = CASE WHEN EXISTS (SELECT 1 FROM @Old WHERE IsAdmin = @IsAdmin AND IsFormator = @IsFormator AND IsFaculty = @IsFaculty) THEN 0 ELSE 1 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Staff
            SET IsAdmin = @IsAdmin, IsFormator = @IsFormator, IsFaculty = @IsFaculty, HasAdministration = CASE WHEN @IsAdmin = 1 THEN @HasAdministration ELSE 0 END,
                HasFormationDecisions = CASE WHEN @IsAdmin = 1 THEN @HasFormationDecisions ELSE 0 END, HasConfidentialDocuments = @HasConfidentialDocuments,
                StartDate = @StartDate, EndDate = @EndDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE ua
            SET FirstName = @FirstName, LastName = @LastName, Mobile = @Mobile, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            FROM Seminary.UserAccount AS ua
            JOIN @Old AS o ON o.UserId = ua.Id;

            IF @RolesChanged = 1
            BEGIN
                DELETE FROM Seminary.ModuleRight WHERE StaffId = @Id;
                INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy)
                SELECT @Id, d.FeatureId, MIN(d.AccessRight), @UserId
                FROM @Defaults AS d
                WHERE (d.Role = 1 AND @IsAdmin = 1) OR (d.Role = 2 AND @IsFormator = 1) OR (d.Role = 3 AND @IsFaculty = 1)
                GROUP BY d.FeatureId;
            END

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, CASE WHEN @RolesChanged = 1 THEN N'Roles changed; User Rights reset to the defaults of the roles.' ELSE N'Staff details changed.' END);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- end access
    BEGIN
        DECLARE @Target TABLE (UserId int, IsAdministrator bit);
        INSERT INTO @Target SELECT UserId, IsAdministrator FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Target)
            SELECT -6 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @Target WHERE IsAdministrator = 1)
            SELECT -4 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @Target WHERE UserId = @UserId)
            SELECT -5 AS Result;
        ELSE
        BEGIN
            UPDATE Seminary.Staff SET EndDate = @Today, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, N'Access ended today.');
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 4   -- get
    BEGIN
        SELECT s.Id, ua.FirstName, ISNULL(ua.LastName, N'') AS LastName, ua.Email, ua.Mobile, s.IsAdmin, s.IsFormator, s.IsFaculty, s.HasAdministration, s.HasFormationDecisions,
               s.HasConfidentialDocuments, s.IsAdministrator, s.StartDate, s.EndDate, s.IsActive, rl.RoleIds, rl.RoleNames
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        OUTER APPLY (SELECT STRING_AGG(CAST(r.Id AS nvarchar(3)), N',') WITHIN GROUP (ORDER BY r.Id) AS RoleIds, STRING_AGG(r.Name, N', ') WITHIN GROUP (ORDER BY r.Id) AS RoleNames
                     FROM @Roles AS r WHERE (r.Id = 1 AND s.IsAdmin = 1) OR (r.Id = 2 AND s.IsFormator = 1) OR (r.Id = 3 AND s.IsFaculty = 1)) AS rl
        WHERE s.Id = @Id AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, Name nvarchar(201), Email nvarchar(255), IsAdmin bit, IsFormator bit, IsFaculty bit, HasAdministration bit, HasFormationDecisions bit,
                             IsAdministrator bit, StartDate date, EndDate date, Status tinyint, RoleIds nvarchar(10), RoleNames nvarchar(100));

        INSERT INTO @Rows
        SELECT s.Id, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')), ua.Email, s.IsAdmin, s.IsFormator, s.IsFaculty, s.HasAdministration, s.HasFormationDecisions,
               s.IsAdministrator, s.StartDate, s.EndDate,
               CAST(CASE WHEN s.StartDate > @Today THEN 3 WHEN s.EndDate IS NOT NULL AND s.EndDate < @Today THEN 2 ELSE 1 END AS tinyint), rl.RoleIds, rl.RoleNames
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        OUTER APPLY (SELECT STRING_AGG(CAST(r.Id AS nvarchar(3)), N',') WITHIN GROUP (ORDER BY r.Id) AS RoleIds, STRING_AGG(r.Name, N', ') WITHIN GROUP (ORDER BY r.Id) AS RoleNames
                     FROM @Roles AS r WHERE (r.Id = 1 AND s.IsAdmin = 1) OR (r.Id = 2 AND s.IsFormator = 1) OR (r.Id = 3 AND s.IsFaculty = 1)) AS rl
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0
          AND (@Like IS NULL OR ua.FirstName LIKE @Like OR ua.LastName LIKE @Like OR ua.Email LIKE @Like);

        SELECT r.Id, r.Name, r.Email, r.IsAdmin, r.IsFormator, r.IsFaculty, r.HasAdministration, r.HasFormationDecisions, r.IsAdministrator, r.StartDate, r.EndDate, r.Status, r.RoleIds, r.RoleNames
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'StartDate' THEN r.StartDate END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'StartDate' THEN r.StartDate END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.Status END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.Status END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'Name') NOT IN (N'StartDate', N'Status') THEN r.Name END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'Name') NOT IN (N'StartDate', N'Status') THEN r.Name END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 6   -- rights
    BEGIN
        SELECT s.Id AS StaffId, LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS Name, s.IsAdmin, s.IsFormator, s.IsFaculty, s.IsAdministrator, s.HasConfidentialDocuments,
               CASE WHEN s.IsAdministrator = 1 THEN N'1,2,3,4,5,6,7,8,9'
                    ELSE ISNULL((SELECT STRING_AGG(CAST(r.FeatureId AS nvarchar(10)), N',') WITHIN GROUP (ORDER BY r.FeatureId) FROM Seminary.ModuleRight AS r WHERE r.StaffId = s.Id), N'') END AS FeatureIds,
               CASE WHEN s.IsAdministrator = 1 THEN N''
                    ELSE ISNULL((SELECT STRING_AGG(CAST(r.FeatureId AS nvarchar(10)), N',') WITHIN GROUP (ORDER BY r.FeatureId) FROM Seminary.ModuleRight AS r WHERE r.StaffId = s.Id AND r.AccessRight = 2), N'') END AS ReadOnlyFeatureIds
        FROM Seminary.Staff AS s
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND (s.EndDate IS NULL OR s.EndDate >= @Today)
        ORDER BY ua.LastName, ua.FirstName, s.Id;
    END
    ELSE IF @ActionId = 7   -- save rights
    BEGIN
        DECLARE @Input TABLE (StaffId int PRIMARY KEY, Confidential bit, FeatureIds nvarchar(max), ReadOnlyFeatureIds nvarchar(max));
        INSERT INTO @Input (StaffId, Confidential, FeatureIds, ReadOnlyFeatureIds)
        SELECT j.StaffId, ISNULL(j.Confidential, 0), j.FeatureIds, j.ReadOnlyFeatureIds
        FROM OPENJSON(@RightsJson) WITH (StaffId int '$.StaffId', Confidential bit '$.Confidential', FeatureIds nvarchar(max) '$.FeatureIds' AS JSON, ReadOnlyFeatureIds nvarchar(max) '$.ReadOnlyFeatureIds' AS JSON) AS j
        JOIN Seminary.Staff AS s ON s.Id = j.StaffId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsAdministrator = 0;

        DECLARE @NewRights TABLE (StaffId int, FeatureId int, AccessRight tinyint, PRIMARY KEY (StaffId, FeatureId));
        INSERT INTO @NewRights (StaffId, FeatureId, AccessRight)
        SELECT DISTINCT i.StaffId, CAST(f.value AS int), CASE WHEN EXISTS (SELECT 1 FROM OPENJSON(i.ReadOnlyFeatureIds) AS ro WHERE CAST(ro.value AS int) = CAST(f.value AS int)) THEN 2 ELSE 1 END
        FROM @Input AS i
        CROSS APPLY OPENJSON(i.FeatureIds) AS f
        WHERE CAST(f.value AS int) BETWEEN 1 AND 9;

        BEGIN TRY
            BEGIN TRANSACTION;

            DELETE r FROM Seminary.ModuleRight AS r JOIN @Input AS i ON i.StaffId = r.StaffId;
            INSERT INTO Seminary.ModuleRight (StaffId, FeatureId, AccessRight, CreatedBy) SELECT StaffId, FeatureId, AccessRight, @UserId FROM @NewRights;
            UPDATE s SET HasConfidentialDocuments = i.Confidential, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() FROM Seminary.Staff AS s JOIN @Input AS i ON i.StaffId = s.Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, NULL, 2, N'User Rights saved; they apply at the next sign-in.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT COUNT(*) AS Result FROM @Input;
    END
    ELSE IF @ActionId = 8   -- set password
    BEGIN
        DECLARE @Account int = (SELECT UserId FROM Seminary.Staff WHERE Id = @Id AND SeminaryId = @SeminaryId AND IsDeleted = 0);
        IF @Account IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        UPDATE Seminary.UserAccount SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Account;
        INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
        VALUES (@SeminaryId, @UserId, 1, N'Staff And Rights', 9, @Id, 2, N'Password set by the Admin.');
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9   -- roles
    BEGIN
        SELECT r.Id, r.Name FROM @Roles AS r ORDER BY r.Id;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
