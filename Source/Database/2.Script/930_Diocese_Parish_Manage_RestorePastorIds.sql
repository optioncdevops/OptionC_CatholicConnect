-- Repair of a lost change (found 2026-12-17 while writing the data-flow notes): Diocese.usp_Parish_Manage version 10 (version 9 is script 852; earlier versions 044, 068, 168,
-- 485, 492, 614 and 807; all applied, not edited).
-- What went wrong: script 614 (more than one pastor in a parish, 2026-11-30) added the parameter @PastorIds and its rules to version 8 (text of 492). Script 807 (institutions guard)
-- was written from the text of 492, not from 614, and script 852 (clusters) from 807, so on a database built in number order the procedure has no @PastorIds. The C# repository
-- (ParishRepository.cs, Params.Parish.PastorIds) always sends it, and SQL Server answers a call with an undeclared parameter with "too many arguments": the parish insert and update
-- fail. A database where 614 was applied after 807 and 852 would also lose the guards of 807 and 852 the other way round.
-- Changed: the text of 852 plus the two pieces of 614 that 807 and 852 dropped (a three-way merge of 492 -> 614 onto 852, no conflict):
--   New parameter @PastorIds nvarchar(max) = NULL (a JSON array of account ids, the Pastors of a parish, dbo.ParishClergy RoleId 6), read like @AssociatePastorIds.
--   ActionId 1 (insert): the Pastors are added to the clergy rows; refused with -2 when a person is in two lists, or a Pastor has no Pastor role, is the parish priest of a live
--                        parish or is in the clergy of a live parish (the "free" rule of the parish priest).
-- Unchanged: every other parameter, ActionIds 2 to 6, the institutions guard (-10), the cluster guard (-11), the three result sets of ActionId 4 (the clergy set holds the RoleId 6
-- rows, Pastors first), every result code. ActionIds: 1 insert, 2 update, 3 delete, 4 get by id, 5 get list (page + total count), 6 form lists; any other value THROWs 50001.
-- Depends on: 613_dbo_ParishClergy_Pastors.sql, 852_Diocese_Parish_Manage_ClusterGuard.sql (replaced). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of 852.

SET NOCOUNT ON;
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

        -- The register (IN1): the parish owns (kind 2) or houses a live institution.
        IF EXISTS (SELECT 1 FROM dbo.Institution WHERE SponsorParishId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.Institution WHERE LocatedInParishId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        -- Clusters (script 852): the parish is one of the parishes of a cluster.
        IF EXISTS (SELECT 1 FROM dbo.ClusterParish WHERE ParishId = @Id)
        BEGIN
            SELECT -11 AS Result;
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
    ELSE IF @ActionId = 4   -- get by id: the parish, its administrator, its clergy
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
