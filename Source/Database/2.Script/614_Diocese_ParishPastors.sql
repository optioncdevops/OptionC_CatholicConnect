-- More than one pastor in a parish, only one parish priest (owner decision 2026-11-30): the Diocese procedures. The model is script 613 (dbo.Parish.PastorId = the PARISH PRIEST, one,
-- may be NULL; dbo.ParishClergy RoleId 6 = a pastor who is not the parish priest, 11 associate, 12 assistant; dbo.PriestHistory.IsParishPriest). A person still serves at most one parish.
-- Every change is backward compatible: the new parameters and JSON fields have defaults that keep the behaviour before this script, and new columns are added to result sets.
--
-- dbo.PriestHistory: IX_PriestHistory_DateFrom (script 104) is re-created with IsParishPriest included (the pastor transfer report reads it for every row of the page).
--
-- Diocese.usp_Parish_Manage version 8 (base: 492_Diocese_Parish_Manage_NoAdminOnEdit.sql).
--   New parameter @PastorIds nvarchar(max) = NULL: a JSON array of account ids, the Pastors of a new parish (dbo.ParishClergy RoleId 6), read like @AssociatePastorIds.
--   ActionId 1 (insert): the Pastors are added to the clergy rows. Refused with -2 (as an invalid associate is): a person in two lists (Pastors, Associate Pastors, Assistant Pastors;
--                        the parish priest in any list was already -2), or a Pastor who does not have the Pastor role, is the parish priest of a live parish or is in the clergy of
--                        a live parish (the "free" rule of the parish priest). Like the associates, a Pastor's dbo.UserDetails.ParishId is not set and no dbo.PriestHistory row is
--                        written by this action (it never wrote one, not even for the parish priest).
--   ActionId 4 (get by id): unchanged; the clergy result set now also holds the RoleId 6 rows (ordered by RoleId: Pastors first).
--   ActionId 6 (form lists): unchanged; the second result set (free pastors: role Pastor, not parish priest of a live parish, not in the clergy of a live parish) feeds both the
--                        Parish Priest and the Pastors pickers.
--   ActionIds 2, 3, 5 and every other result code are unchanged.
-- Diocese.usp_Person_Manage version 4 (base: 503_Diocese_Person_SearchAllColumns.sql).
--   New parameter @IsParishPriest bit = 1. ActionId 1 (insert), role 6 with a parish: 1 = as before (dbo.Parish.PastorId, the previous parish priest detached: his open posting closed
--                        and his ParishId cleared; posting IsParishPriest 1); 0 = a dbo.ParishClergy RoleId 6 row, the parish priest untouched, posting IsParishPriest 0. Roles 11 and
--                        12 are unchanged (clergy row, posting IsParishPriest 0); the flag is ignored for them and for a Bishop.
--   ActionId 4 (get by id): result set 1 gains IsParishPriest (he is the parish priest of the parish he serves); result set 5 (postings) gains IsParishPriest.
--   ActionId 5 (list): the page gains IsParishPriest; the search also finds "Parish Priest", and the roleName sort orders by the role as the grid shows it ("Parish Priest" or the role).
--   ActionId 3 (delete): unchanged. It already refuses a person who is the parish priest of a live parish or in the clergy of a live parish, so a role 6 clergy row is covered too.
--   ActionIds 2, 6, 7 are unchanged.
-- Diocese.usp_PastorTransfer_Manage version 3 (base: 504_Diocese_PastorTransfer_SearchAllColumns.sql; the rules are in the header of 084_Diocese_PastorTransfer.sql).
--   ActionId 1 (transfer): every move of @Moves may carry "AsParishPriest" (bool, meaningful only for TargetRoleId 6, missing = true so a caller before this script keeps its meaning).
--                        Role 6 + true: the parish priest (as before: the current parish priest is detached unless he is moved in the same call). Role 6 + false: a dbo.ParishClergy
--                        row 6, the parish priest untouched. -6 is now "two parish priests are sent to the same parish" (any number of pastors may go to one parish). The no-op
--                        check compares the parish-priest flag too, so a pastor of a parish can be made its parish priest and the parish priest one of its pastors. Moving the parish
--                        priest out still clears dbo.Parish.PastorId and leaves the parish without one. The new posting carries IsParishPriest.
--   ActionId 2 (list): the page gains IsParishPriest (he is the parish priest of the parish he serves); the role search and the roleName sort use the role as the grid shows it
--                        ("Parish Priest" or the role name). RoleName itself is unchanged.
--   ActionId 3 is unchanged.
-- Diocese.usp_Report_Manage version 3 (base: 104_Diocese_Report_V2.sql). Same parameters, result sets and ActionIds.
--   ActionId 1 (directory: parishes): the parish priest is labelled "(Parish Priest)" in Pastors (was the name of his role, "Pastor"); the clergy rows keep their role name, so a role 6
--                        clergy row reads "(Pastor)".
--   ActionId 6 (institute members): RoleName is "Parish Priest" for the parish priest of the parish shown.
--   ActionId 8 (pastor transfers): RoleName is "Parish Priest" for a posting with IsParishPriest 1; the role sort orders by that text.
--   Every other ActionId is unchanged.
-- Checked and not changed: Diocese.usp_ParishImport_Manage (119; sets the parish priest only, writes no clergy row and no posting), Diocese.usp_Dashboard_Get (104; counts and the role
-- of a person, no parish role), Diocese.usp_Report_Manage actions 2 to 5, 7 and 9.
-- Depends on: 613_dbo_ParishClergy_Pastors.sql, 492, 503, 504, 104. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.index_columns AS ic INNER JOIN sys.indexes AS i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               WHERE i.object_id = OBJECT_ID(N'dbo.PriestHistory') AND i.name = N'IX_PriestHistory_DateFrom' AND COL_NAME(ic.object_id, ic.column_id) = N'IsParishPriest')
    CREATE INDEX IX_PriestHistory_DateFrom ON dbo.PriestHistory (DateFrom) INCLUDE (UserId, ParishId, RoleId, DateTo, IsParishPriest) WITH (DROP_EXISTING = ON);
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Parish_Manage
    @ActionId           int,
    @DioceseId          int,
    @Id                 int           = NULL,
    @Code               nvarchar(20)  = NULL,
    @Name               nvarchar(250) = NULL,
    @Patron             nvarchar(250) = NULL,
    @VicariateId        int           = NULL,
    @PastorId           int           = NULL,
    @AssociatePastorIds nvarchar(max) = NULL,
    @AssistantPastorIds nvarchar(max) = NULL,
    @PastorIds          nvarchar(max) = NULL,
    @StartedOn          date          = NULL,
    @EstablishedOn      date          = NULL,
    @AddressLine1       nvarchar(255) = NULL,
    @AddressLine2       nvarchar(255) = NULL,
    @City               nvarchar(100) = NULL,
    @StateId            int           = NULL,
    @ZipCode            nvarchar(10)  = NULL,
    @CountryId          int           = NULL,
    @Mobile             nvarchar(20)  = NULL,
    @Landline           nvarchar(20)  = NULL,
    @Email              nvarchar(255) = NULL,
    @Website            nvarchar(255) = NULL,
    @Landmark           nvarchar(255) = NULL,
    @History            nvarchar(max) = NULL,
    @Notes              nvarchar(max) = NULL,
    @AdminFirstName     nvarchar(100) = NULL,
    @AdminLastName      nvarchar(100) = NULL,
    @AdminGender        tinyint       = NULL,
    @AdminEmail         nvarchar(255) = NULL,
    @AdminPassword      nvarchar(40)  = NULL,
    @CreatedBy          int           = NULL,
    @UpdatedBy          int           = NULL,
    @PageNumber         int           = 1,
    @PageSize           int           = 10,
    @Search             nvarchar(100) = NULL,
    @SortBy             nvarchar(50)  = NULL,
    @SortDescending     bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AdminRoleId int = 1, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @ParishCodeKind tinyint = 2;
    DECLARE @CurrentAdminUserId int;

    DECLARE @AdminPasswordEncrypted varbinary(512);
    IF @ActionId = 1
        EXEC dbo.usp_Password_Encrypt @Password = @AdminPassword, @PasswordEncrypted = @AdminPasswordEncrypted OUTPUT;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 2
        BEGIN
            SELECT @CurrentAdminUserId = AdminUserId FROM dbo.Parish WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0;
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END
        END

        IF @VicariateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Vicariate WHERE Id = @VicariateId AND DioceseId = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE Email = @Email AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF @ActionId = 1 AND @AdminEmail IS NOT NULL
           AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @AdminEmail AND IsDeleted = 0)
        BEGIN
            SELECT -96 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @Clergy TABLE (UserId int NOT NULL, RoleId int NOT NULL, PRIMARY KEY (UserId, RoleId));
        INSERT INTO @Clergy (UserId, RoleId)
        SELECT DISTINCT TRY_CAST(j.value AS int), @AssociatePastorRoleId FROM OPENJSON(ISNULL(@AssociatePastorIds, N'[]')) AS j
        UNION
        SELECT DISTINCT TRY_CAST(j.value AS int), @AssistantPastorRoleId FROM OPENJSON(ISNULL(@AssistantPastorIds, N'[]')) AS j
        UNION
        SELECT DISTINCT TRY_CAST(j.value AS int), @PastorRoleId FROM OPENJSON(ISNULL(@PastorIds, N'[]')) AS j;

        IF @PastorId IS NOT NULL
           AND (NOT EXISTS (SELECT 1
                            FROM dbo.UserDetails AS u
                            WHERE u.Id = @PastorId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                              AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId)))
                OR EXISTS (SELECT 1 FROM dbo.Parish WHERE PastorId = @PastorId AND IsDeleted = 0)
                OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = @PastorId)
                OR EXISTS (SELECT 1 FROM @Clergy WHERE UserId = @PastorId))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1
                   FROM @Clergy AS c
                   WHERE c.UserId IS NULL
                      OR NOT EXISTS (SELECT 1
                                     FROM dbo.UserDetails AS u
                                     WHERE u.Id = c.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                       AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
                                            OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)))))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        -- Script 614: a person is in one list only, and a pastor of the Pastors list (role 6, not the parish priest) is a free pastor like the parish priest: role Pastor,
        -- not the parish priest of a live parish and not in the clergy of a live parish.
        IF EXISTS (SELECT 1 FROM @Clergy GROUP BY UserId HAVING COUNT(*) > 1)
           OR EXISTS (SELECT 1
                      FROM @Clergy AS c
                      WHERE c.RoleId = @PastorRoleId
                        AND (NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                                         WHERE u.Id = c.UserId
                                           AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId)))
                             OR EXISTS (SELECT 1 FROM dbo.Parish AS x WHERE x.PastorId = c.UserId AND x.IsDeleted = 0)
                             OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS x ON x.Id = pc.ParishId AND x.IsDeleted = 0 WHERE pc.UserId = c.UserId)))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @IsAutoCode bit = 0, @Prefix nvarchar(15), @NextNumber int;
        SELECT @IsAutoCode = IsAutoCode, @Prefix = ParishPrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;

        IF @IsAutoCode = 0 AND (@Code IS NULL OR LTRIM(RTRIM(@Code)) = N'')
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Diocese.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE DioceseId = @DioceseId AND CodeKind = @ParishCodeKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @ParishCodeKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -99 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, VicariateId, PastorId, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode,
                                    CountryId, Mobile, Landline, Email, Website, Landmark, History, Notes, CreatedBy)
            VALUES (@DioceseId, @Code, @Name, @Patron, @VicariateId, @PastorId, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode,
                    @CountryId, @Mobile, @Landline, @Email, @Website, @Landmark, @History, @Notes, @CreatedBy);
            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, HasDiocesePortalAccess, CreatedBy)
            VALUES (@DioceseId, @NewId, @AdminEmail, @AdminPasswordEncrypted, @AdminFirstName, @AdminLastName, @AdminGender, @AdminRoleId, 0, @CreatedBy);
            UPDATE dbo.Parish SET AdminUserId = CAST(SCOPE_IDENTITY() AS int) WHERE Id = @NewId;

            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT @NewId, c.UserId, c.RoleId, @CreatedBy FROM @Clergy AS c;

            IF @PastorId IS NOT NULL
                UPDATE dbo.UserDetails SET ParishId = @NewId, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PastorId;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The administrator account (dbo.Parish.AdminUserId and its dbo.UserDetails row) is not read or changed by an update (script 492, admin only on add).
            UPDATE dbo.Parish
            SET Name = @Name, Patron = @Patron, VicariateId = @VicariateId, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
                AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Mobile = @Mobile, Landline = @Landline,
                Email = @Email, Website = @Website, Landmark = @Landmark, History = @History, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        SELECT @CurrentAdminUserId = AdminUserId FROM dbo.Parish WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0;
        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE MainParishId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Family WHERE ParishId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            UPDATE dbo.Parish SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            UPDATE dbo.UserDetails SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @CurrentAdminUserId;
            UPDATE dbo.UserDetails SET ParishId = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE ParishId = @Id AND IsDeleted = 0 AND (@CurrentAdminUserId IS NULL OR Id <> @CurrentAdminUserId);
            DELETE FROM dbo.ParishClergy WHERE ParishId = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id: the parish, its mission parishes, its administrator, its clergy
    BEGIN
        SELECT p.Id, p.Code, p.Name, p.Patron, p.VicariateId, v.Name AS VicariateName, p.PastorId,
               LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS PastorName, p.StartedOn, p.EstablishedOn, p.AddressLine1, p.AddressLine2,
               p.City, p.StateId, s.Name AS StateName, p.ZipCode, p.CountryId, c.Name AS CountryName, p.Mobile, p.Landline, p.Email, p.Website, p.Landmark,
               p.History, p.Notes
        FROM dbo.Parish AS p
        LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
        LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
        LEFT JOIN dbo.State AS s ON s.Id = p.StateId
        INNER JOIN dbo.Country AS c ON c.Id = p.CountryId
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        SELECT m.Id, m.Code, m.Name, m.Patron, m.City
        FROM dbo.Parish AS m
        WHERE m.MainParishId = @Id AND m.DioceseId = @DioceseId AND m.IsDeleted = 0
        ORDER BY m.Name, m.Id;

        SELECT a.FirstName, a.LastName, a.Gender, a.Email
        FROM dbo.Parish AS p
        INNER JOIN dbo.UserDetails AS a ON a.Id = p.AdminUserId AND a.IsDeleted = 0
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0;

        SELECT pc.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, pc.RoleId
        FROM dbo.ParishClergy AS pc
        INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId
        WHERE pc.ParishId = @Id
        ORDER BY pc.RoleId, Name;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        -- The page is chosen on the index of the sort column where one exists (code, name), then its rows are read by key.
        -- The search matches every column the list shows (id, name, patron, vicariate, pastor, address, city, state, zip code, mobile number and establishment date
        -- as shown), anywhere in the text.
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
            LEFT JOIN dbo.State AS s ON s.Id = p.StateId
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
              AND (@VicariateId IS NULL OR p.VicariateId = @VicariateId)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR p.Patron LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) LIKE @Pattern OR p.AddressLine1 LIKE @Pattern OR p.AddressLine2 LIKE @Pattern OR p.City LIKE @Pattern OR s.Name LIKE @Pattern OR p.ZipCode LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Code END ASC, CASE WHEN @SortDescending = 1 THEN p.Code END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IN (N'patron', N'vicariateName', N'establishedOn', N'pastorName', N'address', N'city', N'stateName', N'zipCode')
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
            LEFT JOIN dbo.State AS s ON s.Id = p.StateId
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
              AND (@VicariateId IS NULL OR p.VicariateId = @VicariateId)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR p.Patron LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) LIKE @Pattern OR p.AddressLine1 LIKE @Pattern OR p.AddressLine2 LIKE @Pattern OR p.City LIKE @Pattern OR s.Name LIKE @Pattern OR p.ZipCode LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'patron' AND @SortDescending = 0 THEN p.Patron END ASC,
                     CASE WHEN @SortBy = N'patron' AND @SortDescending = 1 THEN p.Patron END DESC,
                     CASE WHEN @SortBy = N'vicariateName' AND @SortDescending = 0 THEN v.Name END ASC,
                     CASE WHEN @SortBy = N'vicariateName' AND @SortDescending = 1 THEN v.Name END DESC,
                     CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN p.EstablishedOn END ASC,
                     CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN p.EstablishedOn END DESC,
                     CASE WHEN @SortBy = N'pastorName' AND @SortDescending = 0 THEN pa.FirstName END ASC,
                     CASE WHEN @SortBy = N'pastorName' AND @SortDescending = 1 THEN pa.FirstName END DESC,
                     CASE WHEN @SortBy = N'address' AND @SortDescending = 0 THEN p.AddressLine1 END ASC,
                     CASE WHEN @SortBy = N'address' AND @SortDescending = 1 THEN p.AddressLine1 END DESC,
                     CASE WHEN @SortBy = N'address' AND @SortDescending = 0 THEN p.AddressLine2 END ASC,
                     CASE WHEN @SortBy = N'address' AND @SortDescending = 1 THEN p.AddressLine2 END DESC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN p.City END ASC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN p.City END DESC,
                     CASE WHEN @SortBy = N'stateName' AND @SortDescending = 0 THEN s.Name END ASC,
                     CASE WHEN @SortBy = N'stateName' AND @SortDescending = 1 THEN s.Name END DESC,
                     CASE WHEN @SortBy = N'zipCode' AND @SortDescending = 0 THEN p.ZipCode END ASC,
                     CASE WHEN @SortBy = N'zipCode' AND @SortDescending = 1 THEN p.ZipCode END DESC,
                     p.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
            LEFT JOIN dbo.State AS s ON s.Id = p.StateId
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
              AND (@VicariateId IS NULL OR p.VicariateId = @VicariateId)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR p.Patron LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) LIKE @Pattern OR p.AddressLine1 LIKE @Pattern OR p.AddressLine2 LIKE @Pattern OR p.City LIKE @Pattern OR s.Name LIKE @Pattern OR p.ZipCode LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Name END ASC, CASE WHEN @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT p.Id, p.Code, p.Name, p.Patron, p.VicariateId, v.Name AS VicariateName, p.EstablishedOn, p.PastorId,
               LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS PastorName, p.AddressLine1, p.AddressLine2, p.City, p.StateId, s.Name AS StateName,
               p.ZipCode, p.Mobile
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS p ON p.Id = pg.Id
        LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
        LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
        LEFT JOIN dbo.State AS s ON s.Id = p.StateId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
        LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
        LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
        LEFT JOIN dbo.State AS s ON s.Id = p.StateId
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
          AND (@VicariateId IS NULL OR p.VicariateId = @VicariateId)
          AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR p.Patron LIKE @Pattern OR v.Name LIKE @Pattern OR LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) LIKE @Pattern OR p.AddressLine1 LIKE @Pattern OR p.AddressLine2 LIKE @Pattern OR p.City LIKE @Pattern OR s.Name LIKE @Pattern OR p.ZipCode LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form lists
    BEGIN
        SELECT v.Id, v.Name FROM dbo.Vicariate AS v WHERE v.DioceseId = @DioceseId AND v.IsDeleted = 0 ORDER BY v.Name, v.Id;

        SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId))
          AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = u.Id AND p.IsDeleted = 0)
          AND NOT EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = u.Id)
        ORDER BY Name, u.Id;

        SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
               OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)))
        ORDER BY Name, u.Id;

        SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;

        SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT ISNULL(s.IsAutoCode, CAST(0 AS bit)) AS IsAutoCode, s.ParishPrefix AS Prefix
        FROM (SELECT @DioceseId AS DioceseId) AS d
        LEFT JOIN Diocese.DioceseSetting AS s ON s.DioceseId = d.DioceseId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Person_Manage
    @ActionId             int,
    @DioceseId            int,
    @Id                   int           = NULL,
    @RoleId               int           = NULL,
    @FirstName            nvarchar(100) = NULL,
    @LastName             nvarchar(100) = NULL,
    @LoginEmail           nvarchar(255) = NULL,
    @Password             nvarchar(40)  = NULL,
    @HasPortalAccess      bit           = NULL,
    @IsLocked             bit           = NULL,
    @IsActive             bit           = NULL,
    @ParishId             int           = NULL,
    @IsParishPriest       bit           = 1,
    @PrefixId             int           = NULL,
    @MiddleName           nvarchar(50)  = NULL,
    @BirthDate            date          = NULL,
    @BloodGroupId         int           = NULL,
    @DesignationId        int           = NULL,
    @ContactEmail         nvarchar(255) = NULL,
    @Mobile               nvarchar(20)  = NULL,
    @Consecrators         nvarchar(150) = NULL,
    @MissionParishId      int           = NULL,
    @AddressLine1         nvarchar(255) = NULL,
    @AddressLine2         nvarchar(255) = NULL,
    @City                 nvarchar(100) = NULL,
    @StateId              int           = NULL,
    @ZipCode              nvarchar(10)  = NULL,
    @CountryId            int           = NULL,
    @MailingSameAsAddress bit           = NULL,
    @MailingAddressLine1  nvarchar(255) = NULL,
    @MailingAddressLine2  nvarchar(255) = NULL,
    @MailingCity          nvarchar(100) = NULL,
    @MailingStateId       int           = NULL,
    @MailingZipCode       nvarchar(10)  = NULL,
    @MailingCountryId     int           = NULL,
    @Notes                nvarchar(max) = NULL,
    @PhotoFileName        nvarchar(260) = NULL,
    @SignatureFileName    nvarchar(260) = NULL,
    @Sacrament            nvarchar(max) = NULL,
    @Education            nvarchar(max) = NULL,
    @Formation            nvarchar(max) = NULL,
    @CreatedBy            int           = NULL,
    @UpdatedBy            int           = NULL,
    @PageNumber           int           = 1,
    @PageSize             int           = 10,
    @Search               nvarchar(100) = NULL,
    @SortBy               nvarchar(50)  = NULL,
    @SortDescending       bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 7
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @BishopRoleId int = 4, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;

    -- The roles of the module.
    DECLARE @TypeRoles TABLE (RoleId int NOT NULL PRIMARY KEY);
    INSERT INTO @TypeRoles (RoleId) VALUES (4), (6), (11), (12);

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        DECLARE @Email nvarchar(255), @CleanContactEmail nvarchar(255) = NULLIF(LTRIM(RTRIM(@ContactEmail)), N''), @CurrentUserId int, @CurrentEmail nvarchar(255),
                @CurrentAccess bit, @FinalAccess bit, @HasPersonRow bit = 0;

        IF @ActionId = 2
        BEGIN
            SELECT @CurrentUserId = u.Id, @CurrentEmail = u.Email, @CurrentAccess = u.HasDiocesePortalAccess
            FROM dbo.UserDetails AS u
            WHERE u.Id = @Id AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles);
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END
        END
        ELSE IF @RoleId IS NULL OR @RoleId NOT IN (SELECT RoleId FROM @TypeRoles)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @ActionId = 1 AND @RoleId = @BishopRoleId
           AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE DioceseId = @DioceseId AND PrimaryRoleId = @BishopRoleId AND IsDeleted = 0)
        BEGIN
            SELECT -95 AS Result;
            RETURN;
        END

        SET @FinalAccess = ISNULL(@HasPortalAccess, ISNULL(@CurrentAccess, 0));
        SET @Email = COALESCE(NULLIF(LTRIM(RTRIM(@LoginEmail)), N''), @CleanContactEmail, @CurrentEmail);

        IF @Email IS NULL
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF @FinalAccess = 1 AND NULLIF(@Password, N'') IS NULL AND (@ActionId = 1 OR @CurrentAccess = 0)
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @Email AND IsDeleted = 0 AND (@CurrentUserId IS NULL OR Id <> @CurrentUserId))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @CleanContactEmail IS NOT NULL
           AND EXISTS (SELECT 1 FROM Diocese.Person WHERE DioceseId = @DioceseId AND ContactEmail = @CleanContactEmail AND IsDeleted = 0 AND (@CurrentUserId IS NULL OR UserId <> @CurrentUserId))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        -- The parish of the posting (insert only; a role 4 never has one) and the mission parish.
        IF @ActionId = 1 AND @RoleId <> @BishopRoleId AND @ParishId IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @MissionParishId IS NOT NULL
           AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MissionParishId AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @CountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId)
           OR @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId)
           OR ISNULL(@MailingSameAsAddress, 1) = 0
              AND (@MailingCountryId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId)
                   OR @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId))
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF (@Sacrament IS NOT NULL AND ISJSON(@Sacrament) = 0) OR (@Education IS NOT NULL AND ISJSON(@Education) = 0) OR (@Formation IS NOT NULL AND ISJSON(@Formation) = 0)
            THROW 50003, 'A JSON parameter is not valid JSON.', 1;

        DECLARE @Edu TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, EducationLevelId int NOT NULL, EducationProgramId int NULL, Institution nvarchar(200) NOT NULL, YearOfPassing smallint NOT NULL, Notes nvarchar(max) NULL);
        DECLARE @Form TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, FormationStageId int NOT NULL, Institution nvarchar(200) NOT NULL, DateFrom date NOT NULL, DateTo date NOT NULL, Place nvarchar(150) NULL, Head nvarchar(50) NOT NULL);

        IF @Education IS NOT NULL
            INSERT INTO @Edu (EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes)
            SELECT e.EducationLevelId, e.EducationProgramId, e.Institution, e.YearOfPassing, e.Notes
            FROM OPENJSON(@Education)
                 WITH (EducationLevelId int '$.EducationLevelId', EducationProgramId int '$.EducationProgramId', Institution nvarchar(200) '$.Institution',
                       YearOfPassing smallint '$.YearOfPassing', Notes nvarchar(max) '$.Notes') AS e
            ORDER BY (SELECT NULL);

        IF @Formation IS NOT NULL
            INSERT INTO @Form (FormationStageId, Institution, DateFrom, DateTo, Place, Head)
            SELECT f.FormationStageId, f.Institution, f.DateFrom, f.DateTo, f.Place, f.Head
            FROM OPENJSON(@Formation)
                 WITH (FormationStageId int '$.FormationStageId', Institution nvarchar(200) '$.Institution', DateFrom date '$.DateFrom', DateTo date '$.DateTo',
                       Place nvarchar(150) '$.Place', Head nvarchar(50) '$.Head') AS f
            ORDER BY (SELECT NULL);

        -- The program rule of the legacy form: a program is asked for (and allowed) only for an education level above 3.
        IF EXISTS (SELECT 1
                   FROM @Edu AS e
                   LEFT JOIN dbo.EducationLevel AS l ON l.Id = e.EducationLevelId
                   LEFT JOIN dbo.EducationProgram AS p ON p.Id = e.EducationProgramId
                   WHERE l.Id IS NULL
                      OR (e.EducationProgramId IS NULL AND l.Id > 3)
                      OR (e.EducationProgramId IS NOT NULL AND (l.Id <= 3 OR p.Id IS NULL OR p.EducationLevelId <> e.EducationLevelId)))
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END
        IF EXISTS (SELECT 1
                   FROM @Form AS f
                   LEFT JOIN dbo.FormationStage AS s ON s.Id = f.FormationStageId
                   WHERE s.Id IS NULL OR s.IsForWomen = 1 OR f.DateTo < f.DateFrom)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END
        -- The password: the typed one, or (sign-in access off) a random one nobody knows.
        DECLARE @PasswordToStore nvarchar(40) = CASE WHEN @FinalAccess = 1 THEN NULLIF(@Password, N'') ELSE CONVERT(nvarchar(40), NEWID()) END;
        DECLARE @PasswordEncrypted varbinary(512);
        IF @PasswordToStore IS NOT NULL AND (@ActionId = 1 OR (@FinalAccess = 1 AND NULLIF(@Password, N'') IS NOT NULL))
            EXEC dbo.usp_Password_Encrypt @Password = @PasswordToStore, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        IF @ActionId = 2 AND EXISTS (SELECT 1 FROM Diocese.Person WHERE UserId = @Id)
            SET @HasPersonRow = 1;
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @Posted bit = CASE WHEN @RoleId <> @BishopRoleId AND @ParishId IS NOT NULL THEN 1 ELSE 0 END, @NewId int, @PreviousPastorId int;
        -- Script 614: a Pastor posted as the parish priest (the default) or as one of the pastors of the parish (a dbo.ParishClergy row 6).
        DECLARE @AsParishPriest bit = CASE WHEN @RoleId = @PastorRoleId AND ISNULL(@IsParishPriest, 1) = 1 THEN 1 ELSE 0 END;

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, HasDiocesePortalAccess, CreatedBy)
            VALUES (@DioceseId, CASE WHEN @Posted = 1 THEN @ParishId END, @Email, @PasswordEncrypted, @FirstName, @LastName, @RoleId, ISNULL(@IsActive, 1), ISNULL(@IsLocked, 0), @FinalAccess, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy) VALUES (@NewId, @RoleId, @CreatedBy);

            INSERT INTO Diocese.Person (UserId, DioceseId, PrefixId, MiddleName, BirthDate, BloodGroupId, DesignationId, ContactEmail, Mobile, Consecrators, MissionParishId,
                                        AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, MailingSameAsAddress, MailingAddressLine1, MailingAddressLine2, MailingCity,
                                        MailingStateId, MailingZipCode, MailingCountryId, PhotoFileName, SignatureFileName, Notes, CreatedBy)
            VALUES (@NewId, @DioceseId, @PrefixId, @MiddleName, @BirthDate, @BloodGroupId, @DesignationId, @CleanContactEmail, @Mobile, @Consecrators, @MissionParishId,
                    @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, ISNULL(@MailingSameAsAddress, 1),
                    CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine1 END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine2 END,
                    CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCity END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingStateId END,
                    CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingZipCode END, CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCountryId END,
                    @PhotoFileName, @SignatureFileName, @Notes, @CreatedBy);

            INSERT INTO Diocese.PersonSacrament (UserId, BaptismDate, BaptismGodFather, BaptismGodMother, BaptismParish, BaptismPastor, BaptismPlace, EucharistDate, EucharistParish,
                                                 EucharistPastor, EucharistPlace, ConfirmationDate, ConfirmationParish, ConfirmationPastor, ConfirmationPlace, OrdinationDate,
                                                 OrdinationParish, OrdinationBishop, OrdinationPlace, AnointingDate, AnointingPlace, AnointingParish, AnointingPastor, BurialPlace,
                                                 BurialRites, UpdatedBy, UpdatedAt)
            SELECT @NewId, s.BaptismDate, s.BaptismGodFather, s.BaptismGodMother, s.BaptismParish, s.BaptismPastor, s.BaptismPlace, s.EucharistDate, s.EucharistParish, s.EucharistPastor,
                   s.EucharistPlace, s.ConfirmationDate, s.ConfirmationParish, s.ConfirmationPastor, s.ConfirmationPlace, s.OrdinationDate, s.OrdinationParish, s.OrdinationBishop,
                   s.OrdinationPlace, s.AnointingDate, s.AnointingPlace, s.AnointingParish, s.AnointingPastor, s.BurialPlace, s.BurialRites, @CreatedBy, @Now
            FROM OPENJSON(ISNULL(@Sacrament, N'{}'))
                 WITH (BaptismDate date '$.BaptismDate', BaptismGodFather nvarchar(50) '$.BaptismGodFather', BaptismGodMother nvarchar(50) '$.BaptismGodMother',
                       BaptismParish nvarchar(150) '$.BaptismParish', BaptismPastor nvarchar(50) '$.BaptismPastor', BaptismPlace nvarchar(150) '$.BaptismPlace',
                       EucharistDate date '$.EucharistDate', EucharistParish nvarchar(150) '$.EucharistParish', EucharistPastor nvarchar(50) '$.EucharistPastor',
                       EucharistPlace nvarchar(150) '$.EucharistPlace', ConfirmationDate date '$.ConfirmationDate', ConfirmationParish nvarchar(150) '$.ConfirmationParish',
                       ConfirmationPastor nvarchar(50) '$.ConfirmationPastor', ConfirmationPlace nvarchar(150) '$.ConfirmationPlace', OrdinationDate date '$.OrdinationDate',
                       OrdinationParish nvarchar(150) '$.OrdinationParish', OrdinationBishop nvarchar(50) '$.OrdinationBishop', OrdinationPlace nvarchar(150) '$.OrdinationPlace',
                       AnointingDate date '$.AnointingDate', AnointingPlace nvarchar(100) '$.AnointingPlace', AnointingParish nvarchar(150) '$.AnointingParish',
                       AnointingPastor nvarchar(50) '$.AnointingPastor', BurialPlace nvarchar(150) '$.BurialPlace', BurialRites nvarchar(150) '$.BurialRites') AS s;

            INSERT INTO Diocese.PersonEducation (UserId, EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes)
            SELECT @NewId, e.EducationLevelId, e.EducationProgramId, e.Institution, e.YearOfPassing, e.Notes FROM @Edu AS e ORDER BY e.RowNo;

            INSERT INTO Diocese.PersonFormation (UserId, FormationStageId, Institution, DateFrom, DateTo, Place, Head)
            SELECT @NewId, f.FormationStageId, f.Institution, f.DateFrom, f.DateTo, f.Place, f.Head FROM @Form AS f ORDER BY f.RowNo;

            IF @Posted = 1 AND @RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
            BEGIN
                IF @AsParishPriest = 1
                BEGIN
                    SELECT @PreviousPastorId = PastorId FROM dbo.Parish WHERE Id = @ParishId;
                    IF @PreviousPastorId IS NOT NULL
                    BEGIN
                        UPDATE dbo.PriestHistory SET DateTo = @Now WHERE UserId = @PreviousPastorId AND DateTo IS NULL;
                        UPDATE dbo.UserDetails SET ParishId = NULL, UpdatedBy = @CreatedBy, UpdatedAt = @Now WHERE Id = @PreviousPastorId;
                    END

                    UPDATE dbo.Parish SET PastorId = @NewId, UpdatedBy = @CreatedBy, UpdatedAt = @Now WHERE Id = @ParishId;
                END
                ELSE
                    INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy) VALUES (@ParishId, @NewId, @RoleId, @CreatedBy);

                INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, IsParishPriest, DateFrom, TransferredBy) VALUES (@NewId, @ParishId, @RoleId, @AsParishPriest, @Now, @CreatedBy);
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A unique index refused a row that appeared after the check (a parallel writer).
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Person_ContactEmail%' THEN -97 ELSE -99 END AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE dbo.UserDetails
            SET FirstName = ISNULL(@FirstName, FirstName), LastName = @LastName, Email = @Email, IsActive = ISNULL(@IsActive, IsActive), IsLocked = ISNULL(@IsLocked, IsLocked),
                HasDiocesePortalAccess = @FinalAccess, PasswordEncrypted = ISNULL(@PasswordEncrypted, PasswordEncrypted), UpdatedBy = @UpdatedBy, UpdatedAt = @Now
            WHERE Id = @Id;

            IF @HasPersonRow = 0
                INSERT INTO Diocese.Person (UserId, DioceseId, CreatedBy) VALUES (@Id, @DioceseId, @UpdatedBy);

            UPDATE Diocese.Person
            SET PrefixId = @PrefixId, MiddleName = @MiddleName, BirthDate = @BirthDate, BloodGroupId = @BloodGroupId, DesignationId = @DesignationId, ContactEmail = @CleanContactEmail,
                Mobile = @Mobile, Consecrators = @Consecrators, MissionParishId = @MissionParishId, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2,
                City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, MailingSameAsAddress = ISNULL(@MailingSameAsAddress, 1),
                MailingAddressLine1 = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine1 END,
                MailingAddressLine2 = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingAddressLine2 END,
                MailingCity = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCity END,
                MailingStateId = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingStateId END,
                MailingZipCode = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingZipCode END,
                MailingCountryId = CASE WHEN ISNULL(@MailingSameAsAddress, 1) = 0 THEN @MailingCountryId END,
                PhotoFileName = ISNULL(@PhotoFileName, PhotoFileName), SignatureFileName = ISNULL(@SignatureFileName, SignatureFileName), Notes = @Notes,
                UpdatedBy = @UpdatedBy, UpdatedAt = @Now
            WHERE UserId = @Id;

            IF @Sacrament IS NOT NULL
            BEGIN
                DELETE FROM Diocese.PersonSacrament WHERE UserId = @Id;
                INSERT INTO Diocese.PersonSacrament (UserId, BaptismDate, BaptismGodFather, BaptismGodMother, BaptismParish, BaptismPastor, BaptismPlace, EucharistDate, EucharistParish,
                                                     EucharistPastor, EucharistPlace, ConfirmationDate, ConfirmationParish, ConfirmationPastor, ConfirmationPlace, OrdinationDate,
                                                     OrdinationParish, OrdinationBishop, OrdinationPlace, AnointingDate, AnointingPlace, AnointingParish, AnointingPastor, BurialPlace,
                                                     BurialRites, UpdatedBy, UpdatedAt)
                SELECT @Id, s.BaptismDate, s.BaptismGodFather, s.BaptismGodMother, s.BaptismParish, s.BaptismPastor, s.BaptismPlace, s.EucharistDate, s.EucharistParish, s.EucharistPastor,
                       s.EucharistPlace, s.ConfirmationDate, s.ConfirmationParish, s.ConfirmationPastor, s.ConfirmationPlace, s.OrdinationDate, s.OrdinationParish, s.OrdinationBishop,
                       s.OrdinationPlace, s.AnointingDate, s.AnointingPlace, s.AnointingParish, s.AnointingPastor, s.BurialPlace, s.BurialRites, @UpdatedBy, @Now
                FROM OPENJSON(@Sacrament)
                     WITH (BaptismDate date '$.BaptismDate', BaptismGodFather nvarchar(50) '$.BaptismGodFather', BaptismGodMother nvarchar(50) '$.BaptismGodMother',
                           BaptismParish nvarchar(150) '$.BaptismParish', BaptismPastor nvarchar(50) '$.BaptismPastor', BaptismPlace nvarchar(150) '$.BaptismPlace',
                           EucharistDate date '$.EucharistDate', EucharistParish nvarchar(150) '$.EucharistParish', EucharistPastor nvarchar(50) '$.EucharistPastor',
                           EucharistPlace nvarchar(150) '$.EucharistPlace', ConfirmationDate date '$.ConfirmationDate', ConfirmationParish nvarchar(150) '$.ConfirmationParish',
                           ConfirmationPastor nvarchar(50) '$.ConfirmationPastor', ConfirmationPlace nvarchar(150) '$.ConfirmationPlace', OrdinationDate date '$.OrdinationDate',
                           OrdinationParish nvarchar(150) '$.OrdinationParish', OrdinationBishop nvarchar(50) '$.OrdinationBishop', OrdinationPlace nvarchar(150) '$.OrdinationPlace',
                           AnointingDate date '$.AnointingDate', AnointingPlace nvarchar(100) '$.AnointingPlace', AnointingParish nvarchar(150) '$.AnointingParish',
                           AnointingPastor nvarchar(50) '$.AnointingPastor', BurialPlace nvarchar(150) '$.BurialPlace', BurialRites nvarchar(150) '$.BurialRites') AS s;
            END

            IF @Education IS NOT NULL
            BEGIN
                DELETE FROM Diocese.PersonEducation WHERE UserId = @Id;
                INSERT INTO Diocese.PersonEducation (UserId, EducationLevelId, EducationProgramId, Institution, YearOfPassing, Notes)
                SELECT @Id, e.EducationLevelId, e.EducationProgramId, e.Institution, e.YearOfPassing, e.Notes FROM @Edu AS e ORDER BY e.RowNo;
            END

            IF @Formation IS NOT NULL
            BEGIN
                DELETE FROM Diocese.PersonFormation WHERE UserId = @Id;
                INSERT INTO Diocese.PersonFormation (UserId, FormationStageId, Institution, DateFrom, DateTo, Place, Head)
                SELECT @Id, f.FormationStageId, f.Institution, f.DateFrom, f.DateTo, f.Place, f.Head FROM @Form AS f ORDER BY f.RowNo;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Person_ContactEmail%' THEN -97 ELSE -99 END AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0 AND PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE PastorId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = @Id)
           OR EXISTS (SELECT 1 FROM dbo.Vicariate WHERE VicarId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            UPDATE dbo.UserDetails SET IsDeleted = 1, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE Id = @Id;
            UPDATE Diocese.Person SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = @Now WHERE UserId = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id: profile and account, sacraments, education, formation, history
    BEGIN
        SELECT u.Id, u.FirstName, u.LastName, u.Email, u.PrimaryRoleId AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked, u.HasDiocesePortalAccess AS HasPortalAccess,
               u.ParishId, CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END AS ParishName, CAST(CASE WHEN pa.PastorId = u.Id THEN 1 ELSE 0 END AS bit) AS IsParishPriest,
               pe.PrefixId, pe.MiddleName, pe.BirthDate, pe.BloodGroupId, pe.DesignationId, d.Name AS DesignationName, pe.ContactEmail, pe.Mobile, pe.Consecrators,
               pe.MissionParishId, CASE WHEN mp.Id IS NULL THEN NULL ELSE mp.Name + N', ' + mp.City END AS MissionParishName,
               pe.AddressLine1, pe.AddressLine2, pe.City, pe.StateId, pe.ZipCode, pe.CountryId, ISNULL(pe.MailingSameAsAddress, CAST(1 AS bit)) AS MailingSameAsAddress,
               pe.MailingAddressLine1, pe.MailingAddressLine2, pe.MailingCity, pe.MailingStateId, pe.MailingZipCode, pe.MailingCountryId,
               pe.PhotoFileName, pe.SignatureFileName, pe.Notes,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS x WHERE x.PastorId = u.Id AND x.IsDeleted = 0)
                           OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS x ON x.Id = pc.ParishId AND x.IsDeleted = 0 WHERE pc.UserId = u.Id)
                           OR EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.VicarId = u.Id AND v.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsReferred
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
        LEFT JOIN dbo.Parish AS mp ON mp.Id = pe.MissionParishId AND mp.IsDeleted = 0
        WHERE u.Id = @Id AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles);

        SELECT s.BaptismDate, s.BaptismGodFather, s.BaptismGodMother, s.BaptismParish, s.BaptismPastor, s.BaptismPlace, s.EucharistDate, s.EucharistParish, s.EucharistPastor,
               s.EucharistPlace, s.ConfirmationDate, s.ConfirmationParish, s.ConfirmationPastor, s.ConfirmationPlace, s.OrdinationDate, s.OrdinationParish, s.OrdinationBishop,
               s.OrdinationPlace, s.AnointingDate, s.AnointingPlace, s.AnointingParish, s.AnointingPastor, s.BurialPlace, s.BurialRites
        FROM Diocese.PersonSacrament AS s
        INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        WHERE s.UserId = @Id;

        SELECT e.Id, e.EducationLevelId, l.Name AS EducationLevelName, e.EducationProgramId, p.Name AS EducationProgramName, e.Institution, e.YearOfPassing, e.Notes
        FROM Diocese.PersonEducation AS e
        INNER JOIN dbo.UserDetails AS u ON u.Id = e.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        INNER JOIN dbo.EducationLevel AS l ON l.Id = e.EducationLevelId
        LEFT JOIN dbo.EducationProgram AS p ON p.Id = e.EducationProgramId
        WHERE e.UserId = @Id
        ORDER BY e.Id;

        SELECT f.Id, f.FormationStageId, s.Name AS FormationStageName, f.Institution, f.DateFrom, f.DateTo, f.Place, f.Head
        FROM Diocese.PersonFormation AS f
        INNER JOIN dbo.UserDetails AS u ON u.Id = f.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        INNER JOIN dbo.FormationStage AS s ON s.Id = f.FormationStageId
        WHERE f.UserId = @Id
        ORDER BY f.DateFrom, f.Id;

        SELECT h.Id, h.ParishId, p.Name + N', ' + p.City AS ParishName, h.RoleId, r.Name AS RoleName, h.IsParishPriest, h.DateFrom, h.DateTo
        FROM dbo.PriestHistory AS h
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        INNER JOIN dbo.Parish AS p ON p.Id = h.ParishId
        INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
        WHERE h.UserId = @Id
        ORDER BY h.DateFrom DESC, h.Id DESC;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        -- The page is chosen on the narrow columns of the sort (one branch per kind of sort), then its rows are read by key.
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy IN (N'lastName', N'email')
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
            LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
            LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END LIKE @Pattern OR r.Name LIKE @Pattern OR (pa.PastorId = u.Id AND N'Parish Priest' LIKE @Pattern) OR d.Name LIKE @Pattern OR (EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6 AND ISNULL(scg.Abbreviation, scg.Name) LIKE @Pattern) OR (N'Diocesan' LIKE @Pattern AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6))) OR ISNULL(pe.ContactEmail, u.Email) LIKE @Pattern OR pe.Mobile LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'lastName' AND @SortDescending = 0 THEN u.LastName END ASC,
                     CASE WHEN @SortBy = N'lastName' AND @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                     CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                     u.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IN (N'parishName', N'roleName', N'designationName', N'mobile')
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
            LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
            LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END LIKE @Pattern OR r.Name LIKE @Pattern OR (pa.PastorId = u.Id AND N'Parish Priest' LIKE @Pattern) OR d.Name LIKE @Pattern OR (EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6 AND ISNULL(scg.Abbreviation, scg.Name) LIKE @Pattern) OR (N'Diocesan' LIKE @Pattern AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6))) OR ISNULL(pe.ContactEmail, u.Email) LIKE @Pattern OR pe.Mobile LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'parishName' AND @SortDescending = 0 THEN pa.Name END ASC,
                     CASE WHEN @SortBy = N'parishName' AND @SortDescending = 1 THEN pa.Name END DESC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN CASE WHEN pa.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END END ASC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN CASE WHEN pa.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END END DESC,
                     CASE WHEN @SortBy = N'designationName' AND @SortDescending = 0 THEN d.Name END ASC,
                     CASE WHEN @SortBy = N'designationName' AND @SortDescending = 1 THEN d.Name END DESC,
                     CASE WHEN @SortBy = N'mobile' AND @SortDescending = 0 THEN pe.Mobile END ASC,
                     CASE WHEN @SortBy = N'mobile' AND @SortDescending = 1 THEN pe.Mobile END DESC,
                     u.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
            LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
            LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END LIKE @Pattern OR r.Name LIKE @Pattern OR (pa.PastorId = u.Id AND N'Parish Priest' LIKE @Pattern) OR d.Name LIKE @Pattern OR (EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6 AND ISNULL(scg.Abbreviation, scg.Name) LIKE @Pattern) OR (N'Diocesan' LIKE @Pattern AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6))) OR ISNULL(pe.ContactEmail, u.Email) LIKE @Pattern OR pe.Mobile LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC, u.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id, u.FirstName, u.LastName, CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END AS ParishName, r.Name AS RoleName,
               CAST(CASE WHEN pa.PastorId = u.Id THEN 1 ELSE 0 END AS bit) AS IsParishPriest, d.Name AS DesignationName,
               pe.ContactEmail, u.Email, pe.Mobile,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Parish AS x WHERE x.PastorId = u.Id AND x.IsDeleted = 0)
                           OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS x ON x.Id = pc.ParishId AND x.IsDeleted = 0 WHERE pc.UserId = u.Id)
                           OR EXISTS (SELECT 1 FROM dbo.Vicariate AS v WHERE v.VicarId = u.Id AND v.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsReferred,
               cg.Name AS CongregationName, cg.Abbreviation AS CongregationAbbreviation
        FROM @Page AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
        LEFT JOIN dbo.CongregationMember AS cm ON cm.UserId = u.Id AND cm.IsDeleted = 0 AND cm.MemberStatus <> 6
        LEFT JOIN dbo.CongregationPresence AS cp ON cp.Id = cm.PresenceId AND cp.IsDeleted = 0
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = cp.CongregationId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        LEFT JOIN dbo.Designation AS d ON d.Id = pe.DesignationId
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
          AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END LIKE @Pattern OR r.Name LIKE @Pattern OR (pa.PastorId = u.Id AND N'Parish Priest' LIKE @Pattern) OR d.Name LIKE @Pattern OR (EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6 AND ISNULL(scg.Abbreviation, scg.Name) LIKE @Pattern) OR (N'Diocesan' LIKE @Pattern AND NOT EXISTS (SELECT 1 FROM dbo.CongregationMember AS scm INNER JOIN dbo.CongregationPresence AS scp ON scp.Id = scm.PresenceId AND scp.IsDeleted = 0 INNER JOIN dbo.Congregation AS scg ON scg.Id = scp.CongregationId WHERE scm.UserId = u.Id AND scm.IsDeleted = 0 AND scm.MemberStatus <> 6))) OR ISNULL(pe.ContactEmail, u.Email) LIKE @Pattern OR pe.Mobile LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form lists, eleven result sets in a fixed order
    BEGIN
        SELECT b.Id, b.Name FROM dbo.BloodGroup AS b WHERE b.IsActive = 1 ORDER BY b.Id;

        SELECT p.Id, p.Name FROM dbo.Prefix AS p WHERE p.IsActive = 1 AND p.Id IN (4, 7, 18, 19, 20, 21) ORDER BY p.Name, p.Id;

        SELECT d.Id, d.Name FROM dbo.Designation AS d WHERE d.IsActive = 1 AND d.Id <> 13 ORDER BY d.Name, d.Id;

        SELECT l.Id, l.Name, CAST(CASE WHEN l.Id > 3 THEN 1 ELSE 0 END AS bit) AS HasPrograms FROM dbo.EducationLevel AS l WHERE l.IsActive = 1 ORDER BY l.Id;

        SELECT p.Id, p.EducationLevelId, p.Name FROM dbo.EducationProgram AS p WHERE p.IsActive = 1 ORDER BY p.EducationLevelId, p.Name, p.Id;

        SELECT s.Id, s.Name FROM dbo.FormationStage AS s WHERE s.IsActive = 1 AND s.IsForWomen = 0 ORDER BY s.Id;

        SELECT p.Id, p.Name, p.City FROM dbo.Parish AS p WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 ORDER BY p.Name, p.Id;

        SELECT m.Id, m.MainParishId AS ParishId, m.Name, m.City
        FROM dbo.Parish AS m
        WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0 AND (@ParishId IS NULL OR m.MainParishId = @ParishId)
        ORDER BY m.Name, m.Id;

        SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;

        SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT r.Id, r.Name FROM dbo.Role AS r WHERE r.Id IN (SELECT RoleId FROM @TypeRoles) ORDER BY r.Name, r.Id;
    END
    ELSE IF @ActionId = 7   -- file names
    BEGIN
        SELECT pe.PhotoFileName, pe.SignatureFileName
        FROM Diocese.Person AS pe
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (SELECT RoleId FROM @TypeRoles)
        WHERE pe.UserId = @Id;
    END
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_PastorTransfer_Manage
    @ActionId       int,
    @DioceseId      int,
    @Moves          nvarchar(max) = NULL,
    @TransferredBy  int           = NULL,
    @ParishId       int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 3
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;
    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId = 1        -- transfer
    BEGIN
        IF @Moves IS NOT NULL AND (ISJSON(@Moves) = 0 OR LEFT(LTRIM(@Moves), 1) <> N'[')
            THROW 50003, 'The moves are not a JSON array.', 1;

        DECLARE @Move TABLE
        (
            RowNo          int IDENTITY (1, 1) PRIMARY KEY,
            UserId         int NULL,
            TargetParishId int NULL,
            TargetRoleId   int NULL,
            IsParishPriest bit NOT NULL DEFAULT (0),
            IsNoOp         bit NOT NULL DEFAULT (0)
        );

        BEGIN TRY
            -- Script 614: "AsParishPriest" says whether a role 6 move makes the person the parish priest (missing = true, the meaning before 614) or one of the pastors
            -- of the parish (a dbo.ParishClergy row 6). It means nothing for roles 11 and 12.
            INSERT INTO @Move (UserId, TargetParishId, TargetRoleId, IsParishPriest)
            SELECT m.UserId, m.TargetParishId, m.TargetRoleId, CASE WHEN m.TargetRoleId = @PastorRoleId AND ISNULL(m.AsParishPriest, 1) = 1 THEN 1 ELSE 0 END
            FROM OPENJSON(ISNULL(@Moves, N'[]'))
                 WITH (UserId int '$.UserId', TargetParishId int '$.TargetParishId', TargetRoleId int '$.TargetRoleId', AsParishPriest bit '$.AsParishPriest') AS m;
        END TRY
        BEGIN CATCH
            THROW 50003, 'The moves are not valid JSON objects.', 1;
        END CATCH

        DECLARE @ErrorCode int, @ErrorUserId int;

        IF NOT EXISTS (SELECT 1 FROM @Move)
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS int) AS ErrorUserId;
            RETURN;
        END

        -- -2: the person must be a live active pastor, associate or assistant pastor of this diocese.
        SELECT TOP (1) @ErrorCode = -2, @ErrorUserId = m.UserId
        FROM @Move AS m
        WHERE m.UserId IS NULL
           OR NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                          WHERE u.Id = m.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                            AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId))
        ORDER BY m.RowNo;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- -3: the target role.
        SELECT TOP (1) @ErrorCode = -3, @ErrorUserId = m.UserId
        FROM @Move AS m
        WHERE m.TargetRoleId IS NULL OR m.TargetRoleId NOT IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
        ORDER BY m.RowNo;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- -5: the target parish must be a live main parish of this diocese.
        SELECT TOP (1) @ErrorCode = -5, @ErrorUserId = m.UserId
        FROM @Move AS m
        WHERE m.TargetParishId IS NULL
           OR NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = m.TargetParishId AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0)
        ORDER BY m.RowNo;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- -4: a person at most once.
        SELECT TOP (1) @ErrorCode = -4, @ErrorUserId = d.UserId
        FROM (SELECT m.UserId, MIN(m.RowNo) AS FirstRow FROM @Move AS m GROUP BY m.UserId HAVING COUNT(*) > 1) AS d
        ORDER BY d.FirstRow;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- -6: at most one parish priest per target parish (any number of pastors that are not the parish priest).
        SELECT TOP (1) @ErrorCode = -6, @ErrorUserId = d.UserId
        FROM (SELECT m.TargetParishId, MIN(m.RowNo) AS FirstRow, MIN(m.UserId) AS UserId
              FROM @Move AS m WHERE m.IsParishPriest = 1 GROUP BY m.TargetParishId HAVING COUNT(*) > 1) AS d
        ORDER BY d.FirstRow;
        IF @ErrorCode IS NOT NULL
        BEGIN
            SELECT @ErrorCode AS Result, @ErrorUserId AS ErrorUserId;
            RETURN;
        END

        -- A person who already serves the target parish in the target role, as its parish priest or not as asked, stays where he is (a pastor of the parish can be made
        -- its parish priest and the parish priest one of its pastors).
        UPDATE m SET IsNoOp = 1
        FROM @Move AS m
        INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE u.ParishId = m.TargetParishId AND u.PrimaryRoleId = m.TargetRoleId
          AND ((m.IsParishPriest = 1 AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = m.TargetParishId AND p.PastorId = m.UserId))
               OR (m.IsParishPriest = 0 AND EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc WHERE pc.ParishId = m.TargetParishId AND pc.UserId = m.UserId AND pc.RoleId = m.TargetRoleId)));

        DECLARE @Moved int = (SELECT COUNT(*) FROM @Move WHERE IsNoOp = 0);
        IF @Moved = 0
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS int) AS ErrorUserId;
            RETURN;
        END

        -- The parish priests the moves displace: the current parish priest of a parish priest target that is not himself moved in this call.
        DECLARE @Displaced TABLE (UserId int NOT NULL PRIMARY KEY, ParishId int NOT NULL);
        INSERT INTO @Displaced (UserId, ParishId)
        SELECT p.PastorId, p.Id
        FROM @Move AS m
        INNER JOIN dbo.Parish AS p ON p.Id = m.TargetParishId
        WHERE m.IsNoOp = 0 AND m.IsParishPriest = 1 AND p.PastorId IS NOT NULL AND p.PastorId <> m.UserId
          AND NOT EXISTS (SELECT 1 FROM @Move AS o WHERE o.IsNoOp = 0 AND o.UserId = p.PastorId);

        BEGIN TRY
            BEGIN TRANSACTION;

            -- 1. Every moved person leaves his current posting.
            UPDATE p SET PastorId = NULL, UpdatedBy = @TransferredBy, UpdatedAt = @Now
            FROM dbo.Parish AS p
            WHERE p.PastorId IN (SELECT m.UserId FROM @Move AS m WHERE m.IsNoOp = 0);

            DELETE pc FROM dbo.ParishClergy AS pc WHERE pc.UserId IN (SELECT m.UserId FROM @Move AS m WHERE m.IsNoOp = 0);

            -- 2. The open posting of every moved and displaced person is closed.
            UPDATE h SET DateTo = CASE WHEN h.DateFrom > @Now THEN h.DateFrom ELSE @Now END
            FROM dbo.PriestHistory AS h
            WHERE h.DateTo IS NULL
              AND (h.UserId IN (SELECT m.UserId FROM @Move AS m WHERE m.IsNoOp = 0) OR h.UserId IN (SELECT d.UserId FROM @Displaced AS d));

            -- 3. A displaced pastor keeps role 6 but no parish.
            UPDATE u SET ParishId = NULL, UpdatedBy = @TransferredBy, UpdatedAt = @Now
            FROM dbo.UserDetails AS u
            INNER JOIN @Displaced AS d ON d.UserId = u.Id AND u.ParishId = d.ParishId;

            -- 4. The account of a moved person: parish, role, and the clergy row of dbo.UserRole.
            UPDATE u SET ParishId = m.TargetParishId, PrimaryRoleId = m.TargetRoleId, UpdatedBy = @TransferredBy, UpdatedAt = @Now
            FROM dbo.UserDetails AS u
            INNER JOIN @Move AS m ON m.UserId = u.Id AND m.IsNoOp = 0;

            DELETE ur FROM dbo.UserRole AS ur
            WHERE ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId) AND ur.UserId IN (SELECT m.UserId FROM @Move AS m WHERE m.IsNoOp = 0);

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT m.UserId, m.TargetRoleId, @TransferredBy FROM @Move AS m WHERE m.IsNoOp = 0;

            -- 5. The target: the parish priest of the parish, or a row of its clergy (a pastor that is not the parish priest, an associate or an assistant pastor).
            UPDATE p SET PastorId = m.UserId, UpdatedBy = @TransferredBy, UpdatedAt = @Now
            FROM dbo.Parish AS p
            INNER JOIN @Move AS m ON m.TargetParishId = p.Id AND m.IsNoOp = 0 AND m.IsParishPriest = 1;

            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT m.TargetParishId, m.UserId, m.TargetRoleId, @TransferredBy FROM @Move AS m WHERE m.IsNoOp = 0 AND m.IsParishPriest = 0;

            -- 6. The new open posting of every moved person, marked as a parish priest posting or not.
            INSERT INTO dbo.PriestHistory (UserId, ParishId, RoleId, IsParishPriest, DateFrom, TransferredBy)
            SELECT m.UserId, m.TargetParishId, m.TargetRoleId, m.IsParishPriest, @Now, @TransferredBy FROM @Move AS m WHERE m.IsNoOp = 0 ORDER BY m.RowNo;

            COMMIT TRANSACTION;
            SELECT @Moved AS Result, CAST(NULL AS int) AS ErrorUserId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A unique key refused a row that a parallel writer created after the checks: nothing was saved.
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -8 AS Result, CAST(NULL AS int) AS ErrorUserId;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @Pattern nvarchar(202) = CASE WHEN @Search IS NULL OR @Search = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @ParishFilter int = NULLIF(@ParishId, 0);

        IF @SortBy IN (N'lastName', N'parishName', N'roleName', N'dateFrom')
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
            LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
            CROSS APPLY (SELECT CAST(h.DateFrom AS date) AS S, CAST(SYSUTCDATETIME() AS date) AS E) AS t
            CROSS APPLY (SELECT CASE WHEN DATEADD(year, DATEDIFF(year, t.S, t.E), t.S) > t.E THEN DATEDIFF(year, t.S, t.E) - 1 ELSE DATEDIFF(year, t.S, t.E) END AS Y) AS yy
            CROSS APPLY (SELECT DATEADD(year, yy.Y, t.S) AS AfterYears) AS ay
            CROSS APPLY (SELECT CASE WHEN DATEADD(month, DATEDIFF(month, ay.AfterYears, t.E), ay.AfterYears) > t.E THEN DATEDIFF(month, ay.AfterYears, t.E) - 1 ELSE DATEDIFF(month, ay.AfterYears, t.E) END AS M) AS mm
            CROSS APPLY (SELECT DATEDIFF(day, DATEADD(month, mm.M, ay.AfterYears), t.E) AS D) AS dd
            CROSS APPLY (SELECT CASE WHEN t.S IS NULL OR t.E < t.S THEN NULL ELSE RTRIM(CONCAT(CASE WHEN yy.Y > 0 THEN CONCAT(yy.Y, CASE WHEN yy.Y = 1 THEN N' Year ' ELSE N' Years ' END) END, CASE WHEN mm.M > 0 THEN CONCAT(mm.M, CASE WHEN mm.M = 1 THEN N' Month ' ELSE N' Months ' END) END, CASE WHEN dd.D > 0 OR (yy.Y = 0 AND mm.M = 0) THEN CONCAT(dd.D, CASE WHEN dd.D = 1 THEN N' Day' ELSE N' Days' END) END)) END AS Txt) AS yt
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
              AND (@ParishFilter IS NULL OR u.ParishId = @ParishFilter)
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN p.Id IS NULL THEN NULL ELSE p.Name + N', ' + p.City END LIKE @Pattern OR CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END LIKE @Pattern OR yt.Txt LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'lastName' AND @SortDescending = 0 THEN u.LastName END ASC,
                     CASE WHEN @SortBy = N'lastName' AND @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortBy = N'parishName' AND @SortDescending = 0 THEN p.Name END ASC,
                     CASE WHEN @SortBy = N'parishName' AND @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END END ASC,
                     CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END END DESC,
                     CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN h.DateFrom END ASC,
                     CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN h.DateFrom END DESC,
                     u.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
            LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
            CROSS APPLY (SELECT CAST(h.DateFrom AS date) AS S, CAST(SYSUTCDATETIME() AS date) AS E) AS t
            CROSS APPLY (SELECT CASE WHEN DATEADD(year, DATEDIFF(year, t.S, t.E), t.S) > t.E THEN DATEDIFF(year, t.S, t.E) - 1 ELSE DATEDIFF(year, t.S, t.E) END AS Y) AS yy
            CROSS APPLY (SELECT DATEADD(year, yy.Y, t.S) AS AfterYears) AS ay
            CROSS APPLY (SELECT CASE WHEN DATEADD(month, DATEDIFF(month, ay.AfterYears, t.E), ay.AfterYears) > t.E THEN DATEDIFF(month, ay.AfterYears, t.E) - 1 ELSE DATEDIFF(month, ay.AfterYears, t.E) END AS M) AS mm
            CROSS APPLY (SELECT DATEDIFF(day, DATEADD(month, mm.M, ay.AfterYears), t.E) AS D) AS dd
            CROSS APPLY (SELECT CASE WHEN t.S IS NULL OR t.E < t.S THEN NULL ELSE RTRIM(CONCAT(CASE WHEN yy.Y > 0 THEN CONCAT(yy.Y, CASE WHEN yy.Y = 1 THEN N' Year ' ELSE N' Years ' END) END, CASE WHEN mm.M > 0 THEN CONCAT(mm.M, CASE WHEN mm.M = 1 THEN N' Month ' ELSE N' Months ' END) END, CASE WHEN dd.D > 0 OR (yy.Y = 0 AND mm.M = 0) THEN CONCAT(dd.D, CASE WHEN dd.D = 1 THEN N' Day' ELSE N' Days' END) END)) END AS Txt) AS yt
            WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
              AND (@ParishFilter IS NULL OR u.ParishId = @ParishFilter)
              AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN p.Id IS NULL THEN NULL ELSE p.Name + N', ' + p.City END LIKE @Pattern OR CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END LIKE @Pattern OR yt.Txt LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id, u.FirstName, u.LastName, u.ParishId, CASE WHEN p.Id IS NULL THEN NULL ELSE p.Name + N', ' + p.City END AS ParishName, u.PrimaryRoleId AS RoleId, r.Name AS RoleName,
               CAST(CASE WHEN p.PastorId = u.Id THEN 1 ELSE 0 END AS bit) AS IsParishPriest, h.DateFrom
        FROM @Page AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.PriestHistory AS h ON h.UserId = u.Id AND h.DateTo IS NULL
        CROSS APPLY (SELECT CAST(h.DateFrom AS date) AS S, CAST(SYSUTCDATETIME() AS date) AS E) AS t
        CROSS APPLY (SELECT CASE WHEN DATEADD(year, DATEDIFF(year, t.S, t.E), t.S) > t.E THEN DATEDIFF(year, t.S, t.E) - 1 ELSE DATEDIFF(year, t.S, t.E) END AS Y) AS yy
        CROSS APPLY (SELECT DATEADD(year, yy.Y, t.S) AS AfterYears) AS ay
        CROSS APPLY (SELECT CASE WHEN DATEADD(month, DATEDIFF(month, ay.AfterYears, t.E), ay.AfterYears) > t.E THEN DATEDIFF(month, ay.AfterYears, t.E) - 1 ELSE DATEDIFF(month, ay.AfterYears, t.E) END AS M) AS mm
        CROSS APPLY (SELECT DATEDIFF(day, DATEADD(month, mm.M, ay.AfterYears), t.E) AS D) AS dd
        CROSS APPLY (SELECT CASE WHEN t.S IS NULL OR t.E < t.S THEN NULL ELSE RTRIM(CONCAT(CASE WHEN yy.Y > 0 THEN CONCAT(yy.Y, CASE WHEN yy.Y = 1 THEN N' Year ' ELSE N' Years ' END) END, CASE WHEN mm.M > 0 THEN CONCAT(mm.M, CASE WHEN mm.M = 1 THEN N' Month ' ELSE N' Months ' END) END, CASE WHEN dd.D > 0 OR (yy.Y = 0 AND mm.M = 0) THEN CONCAT(dd.D, CASE WHEN dd.D = 1 THEN N' Day' ELSE N' Days' END) END)) END AS Txt) AS yt
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
          AND (@ParishFilter IS NULL OR u.ParishId = @ParishFilter)
          AND (@Pattern IS NULL OR u.FirstName LIKE @Pattern OR u.LastName LIKE @Pattern OR CASE WHEN p.Id IS NULL THEN NULL ELSE p.Name + N', ' + p.City END LIKE @Pattern OR CASE WHEN p.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END LIKE @Pattern OR yt.Txt LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE                    -- options (3)
    BEGIN
        SELECT p.Id, p.Name, p.City
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
    END
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Report_Manage
    @ActionId       int,
    @DioceseId      int,
    @ParishId       int           = NULL,
    @InstituteId    int           = NULL,
    @FromDate       date          = NULL,
    @ToDate         date          = NULL,
    @Today          date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 9
        THROW 50001, 'Unknown ActionId.', 1;

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
    DECLARE @AssociationKind tinyint = 1, @CommunityKind tinyint = 4;
    DECLARE @DirectorId int = 1, @PresidentId int = 2, @VicePresidentId int = 3, @SecretaryId int = 5, @TreasurerId int = 7;
    DECLARE @ActiveMember tinyint = 1;

    IF @ActionId = 1        -- directory: parishes
    BEGIN
        IF @SortBy = N'vicariate'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN v.Name END ASC, CASE WHEN @SortDescending = 1 THEN v.Name END DESC, p.Name ASC, p.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN p.Code END ASC,
                     CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN p.Code END DESC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN p.City END ASC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN p.City END DESC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'code', N'city')) AND @SortDescending = 1 THEN p.Name END DESC,
                     p.Name ASC, p.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT p.Id, p.Code, p.Name, p.City, st.Name AS StateName, p.Mobile AS Phone, p.Email, v.Name AS VicariateName,
               (SELECT STRING_AGG(c.Label, N'; ') WITHIN GROUP (ORDER BY c.Ranking, c.Label)
                FROM (SELECT 1 AS Ranking, pu.FirstName + CASE WHEN pu.LastName IS NULL THEN N'' ELSE N' ' + pu.LastName END + N' (Parish Priest)' AS Label
                      FROM dbo.UserDetails AS pu
                      WHERE pu.Id = p.PastorId AND pu.IsDeleted = 0
                      UNION ALL
                      SELECT 2, cu.FirstName + CASE WHEN cu.LastName IS NULL THEN N'' ELSE N' ' + cu.LastName END + N' (' + cr.Name + N')'
                      FROM dbo.ParishClergy AS pc
                      INNER JOIN dbo.UserDetails AS cu ON cu.Id = pc.UserId AND cu.IsDeleted = 0
                      INNER JOIN dbo.Role AS cr ON cr.Id = pc.RoleId
                      WHERE pc.ParishId = p.Id) AS c) AS Pastors
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS p ON p.Id = pg.Id
        LEFT JOIN dbo.State AS st ON st.Id = p.StateId
        LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- directory: mission parishes
    BEGIN
        IF @SortBy = N'parish'
            INSERT INTO @Page (Id)
            SELECT m.Id
            FROM dbo.Parish AS m
            INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
            WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN mp.Name END ASC, CASE WHEN @SortDescending = 1 THEN mp.Name END DESC, m.Name ASC, m.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT m.Id
            FROM dbo.Parish AS m
            WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN m.City END ASC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN m.City END DESC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy <> N'city') AND @SortDescending = 1 THEN m.Name END DESC,
                     m.Name ASC, m.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT m.Id, m.Code, m.Name, mp.Name AS ParishName, m.City
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS m ON m.Id = pg.Id
        INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS m
        WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (3, 4)   -- directory: associations (3) and communities (4)
    BEGIN
        DECLARE @Kind tinyint = CASE WHEN @ActionId = 3 THEN @AssociationKind ELSE @CommunityKind END;

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM Diocese.Ministry AS m
        WHERE m.DioceseId = @DioceseId AND m.Kind = @Kind AND m.IsDeleted = 0 AND m.IsActive = 1 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortDescending = 1 THEN m.Name END DESC, m.Name ASC, m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        IF @ActionId = 3
            SELECT m.Id, m.Name,
                   (SELECT STRING_AGG(g.Label, N'; ') WITHIN GROUP (ORDER BY g.SortOrder)
                    FROM (SELECT mr.SortOrder, mr.Name + N': ' + STRING_AGG(u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END, N', ') WITHIN GROUP (ORDER BY u.FirstName, u.Id) AS Label
                          FROM Diocese.MinistryMember AS mm
                          INNER JOIN dbo.ManagementRole AS mr ON mr.Id = mm.ManagementRoleId
                          INNER JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
                          WHERE mm.MinistryId = m.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember
                            AND mm.ManagementRoleId IN (@DirectorId, @PresidentId, @VicePresidentId, @SecretaryId, @TreasurerId)
                          GROUP BY mr.SortOrder, mr.Name) AS g) AS OfficeBearers,
                   (SELECT COUNT(1) FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = m.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember) AS MemberCount
            FROM @Page AS pg
            INNER JOIN Diocese.Ministry AS m ON m.Id = pg.Id
            ORDER BY pg.RowNo;
        ELSE
            SELECT m.Id, m.Name,
                   (SELECT STRING_AGG(u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END, N', ') WITHIN GROUP (ORDER BY u.FirstName, u.Id)
                    FROM Diocese.MinistryMember AS mm
                    INNER JOIN dbo.UserDetails AS u ON u.Id = mm.UserId
                    WHERE mm.MinistryId = m.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember AND mm.ManagementRoleId = @PresidentId) AS President,
                   (SELECT COUNT(1) FROM Diocese.MinistryMember AS mm WHERE mm.MinistryId = m.Id AND mm.IsDeleted = 0 AND mm.Status = @ActiveMember) AS MemberCount
            FROM @Page AS pg
            INNER JOIN Diocese.Ministry AS m ON m.Id = pg.Id
            ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Ministry AS m
        WHERE m.DioceseId = @DioceseId AND m.Kind = @Kind AND m.IsDeleted = 0 AND m.IsActive = 1 AND (@Search IS NULL OR m.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- institutes
    BEGIN
        INSERT INTO @Page (Id)
        SELECT i.Id
        FROM Diocese.Institute AS i
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN i.Code END DESC,
                 CASE WHEN @SortBy = N'manageBy' AND @SortDescending = 0 THEN i.ManageBy END ASC,
                 CASE WHEN @SortBy = N'manageBy' AND @SortDescending = 1 THEN i.ManageBy END DESC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 0 THEN i.IsActive END ASC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 1 THEN i.IsActive END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'code', N'manageBy', N'isActive')) AND @SortDescending = 1 THEN i.Name END DESC,
                 i.Name ASC, i.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT i.Id, i.Code, i.Name, CASE i.ManageBy WHEN 1 THEN N'Religious Men' ELSE N'Religious Women' END AS ManageByName, i.IsActive,
               (SELECT COUNT(1) FROM Diocese.Person AS pe WHERE pe.InstituteId = i.Id AND pe.DioceseId = @DioceseId AND pe.IsDeleted = 0) AS MemberCount
        FROM @Page AS pg
        INNER JOIN Diocese.Institute AS i ON i.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Institute AS i
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- institute members: the live pastors who belong to an institute
    BEGIN
        INSERT INTO @Page (Id)
        SELECT pe.UserId
        FROM Diocese.Institute AS i
        INNER JOIN Diocese.Person AS pe ON pe.InstituteId = i.Id AND pe.DioceseId = @DioceseId AND pe.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId AND u.IsDeleted = 0
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@InstituteId IS NULL OR i.Id = @InstituteId)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'institute' AND @SortDescending = 0 THEN i.Name END ASC,
                 CASE WHEN @SortBy = N'institute' AND @SortDescending = 1 THEN i.Name END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy <> N'institute') AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy <> N'institute') AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'institute' THEN u.LastName END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy <> N'institute' THEN u.FirstName END ASC,
                 u.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT u.Id, u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS Name, CASE WHEN pa.PastorId = u.Id THEN N'Parish Priest' ELSE r.Name END AS RoleName, i.Name AS InstituteName,
               CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END AS ParishName, pe.Mobile, COALESCE(pe.ContactEmail, u.Email) AS Email
        FROM @Page AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        INNER JOIN Diocese.Institute AS i ON i.Id = pe.InstituteId
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Institute AS i
        INNER JOIN Diocese.Person AS pe ON pe.InstituteId = i.Id AND pe.DioceseId = @DioceseId AND pe.IsDeleted = 0
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId AND u.IsDeleted = 0
        WHERE i.DioceseId = @DioceseId AND i.IsDeleted = 0 AND (@InstituteId IS NULL OR i.Id = @InstituteId)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + N'%' OR u.LastName LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- institutions of the parishes (Parish portal table)
    BEGIN
        IF OBJECT_ID(N'Parish.Institution', N'U') IS NULL
        BEGIN
            SELECT CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(20)) AS Code, CAST(NULL AS nvarchar(200)) AS Name, CAST(NULL AS nvarchar(400)) AS ParishName, CAST(NULL AS nvarchar(100)) AS City,
                   CAST(NULL AS bit) AS IsManagedByParish, CAST(NULL AS nvarchar(20)) AS Mobile, CAST(NULL AS int) AS MemberCount
            WHERE 1 = 0;

            SELECT 0 AS TotalCount;
            RETURN;
        END

        IF @SortBy = N'parish'
            INSERT INTO @Page (Id)
            SELECT x.Id
            FROM dbo.Parish AS pa
            INNER JOIN Parish.Institution AS x ON x.ParishId = pa.Id AND x.IsDeleted = 0
            WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0 AND (@Search IS NULL OR x.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN pa.Name END ASC, CASE WHEN @SortDescending = 1 THEN pa.Name END DESC, x.Name ASC, x.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT x.Id
            FROM dbo.Parish AS pa
            INNER JOIN Parish.Institution AS x ON x.ParishId = pa.Id AND x.IsDeleted = 0
            WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0 AND (@Search IS NULL OR x.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 1 THEN x.Name END DESC, x.Name ASC, x.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT x.Id, x.Code, x.Name, pa.Name + N', ' + pa.City AS ParishName, x.City, x.IsManagedByParish, x.Mobile,
               (SELECT COUNT(1) FROM Parish.InstitutionMember AS im WHERE im.InstitutionId = x.Id AND im.IsDeleted = 0 AND im.IsActive = 1) AS MemberCount
        FROM @Page AS pg
        INNER JOIN Parish.Institution AS x ON x.Id = pg.Id
        INNER JOIN dbo.Parish AS pa ON pa.Id = x.ParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS pa
        INNER JOIN Parish.Institution AS x ON x.ParishId = pa.Id AND x.IsDeleted = 0
        WHERE pa.DioceseId = @DioceseId AND pa.MainParishId IS NULL AND pa.IsDeleted = 0 AND (@Search IS NULL OR x.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- pastor transfers: the postings that overlap the range
    BEGIN
        DECLARE @Date date = ISNULL(@Today, CAST(SYSUTCDATETIME() AS date));
        DECLARE @Start date = CASE WHEN @FromDate IS NULL AND @ToDate IS NULL THEN DATEADD(month, -12, @Date) ELSE ISNULL(@FromDate, CONVERT(date, '0001-01-01')) END;
        DECLARE @End date = CASE WHEN @FromDate IS NULL AND @ToDate IS NULL THEN @Date ELSE ISNULL(@ToDate, CONVERT(date, '9998-12-31')) END;
        DECLARE @EndExclusive datetime2(3) = DATEADD(day, 1, CAST(@End AS datetime2(3)));
        DECLARE @StartAt datetime2(3) = CAST(@Start AS datetime2(3));

        -- A posting belongs to the diocese through its pastor's account (a pastor is posted to parishes of his own diocese), so the page is cut from the postings and the pastor only; the role
        -- and the parish are joined only when the sort needs them (one branch per kind of sort, as the other lists do). Index: IX_PriestHistory_DateFrom (script 104) for the date order.
        IF @SortBy = N'role'
            INSERT INTO @Page (Id)
            SELECT h.Id
            FROM dbo.PriestHistory AS h
            INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
            INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
            WHERE h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt) AND (@ParishId IS NULL OR h.ParishId = @ParishId)
            ORDER BY CASE WHEN @SortDescending = 0 THEN CASE WHEN h.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END END ASC, CASE WHEN @SortDescending = 1 THEN CASE WHEN h.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END END DESC, h.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'parish'
            INSERT INTO @Page (Id)
            SELECT h.Id
            FROM dbo.PriestHistory AS h
            INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
            INNER JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
            WHERE h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt) AND (@ParishId IS NULL OR h.ParishId = @ParishId)
            ORDER BY CASE WHEN @SortDescending = 0 THEN pa.Name END ASC, CASE WHEN @SortDescending = 1 THEN pa.Name END DESC, h.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT h.Id
            FROM dbo.PriestHistory AS h
            INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
            WHERE h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt) AND (@ParishId IS NULL OR h.ParishId = @ParishId)
            ORDER BY CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN u.LastName END ASC,
                     CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortBy = N'pastor' AND @SortDescending = 0 THEN u.FirstName END ASC,
                     CASE WHEN @SortBy = N'pastor' AND @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 0 THEN h.DateTo END ASC,
                     CASE WHEN @SortBy = N'dateTo' AND @SortDescending = 1 THEN h.DateTo END DESC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'dateTo')) AND @SortDescending = 1 THEN h.DateFrom END ASC,
                     CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'pastor', N'dateTo')) AND @SortDescending = 0 THEN h.DateFrom END DESC,
                     h.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT h.Id, u.FirstName + CASE WHEN u.LastName IS NULL THEN N'' ELSE N' ' + u.LastName END AS PastorName, CASE WHEN h.IsParishPriest = 1 THEN N'Parish Priest' ELSE r.Name END AS RoleName, pa.Name + N', ' + pa.City AS ParishName, h.DateFrom, h.DateTo
        FROM @Page AS pg
        INNER JOIN dbo.PriestHistory AS h ON h.Id = pg.Id
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId
        INNER JOIN dbo.Role AS r ON r.Id = h.RoleId
        INNER JOIN dbo.Parish AS pa ON pa.Id = h.ParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.PriestHistory AS h
        INNER JOIN dbo.UserDetails AS u ON u.Id = h.UserId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0
        WHERE h.DateFrom < @EndExclusive AND (h.DateTo IS NULL OR h.DateTo >= @StartAt) AND (@ParishId IS NULL OR h.ParishId = @ParishId)
        OPTION (RECOMPILE);
    END
    ELSE                    -- 9: the Parish filter of the transfer report
    BEGIN
        SELECT p.Id, p.Name + N', ' + p.City AS Name
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;
    END
END
GO
