-- Diocese.usp_MissionParish_Manage version 2 and Diocese.usp_Parish_Manage version 4: a parish or mission parish with families is not deleted (found while
-- closing phase 3 of the Parish Portal migration, .claude/phases/Parish/PHASES.md open item 11). The families of a parish live in Parish.Family (script 064);
-- the deletes are soft, so the foreign keys did not stop them: the families kept pointing at a deleted parish or mission parish, and the parish delete also
-- detached the members' sign-in accounts (dbo.UserDetails.ParishId = NULL).
-- Changed: Diocese.usp_MissionParish_Manage ActionId 3 answers -9 while a live Parish.Family row has MissionParishId = @Id (the mission parish of the diocese;
-- otherwise 0 as before); Diocese.usp_Parish_Manage ActionId 3 answers -9 while a live Parish.Family row has ParishId = @Id (after the -4 mission parish check).
-- Inactive families count (they still hold members). Everything else is the text of scripts 017 and 044 unchanged; scripts 017 and 016 describe every action.
-- Depends on: 017_Diocese_MissionParish.sql, 044_Diocese_Parish_PasswordEncrypted.sql, 064_Parish_People.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: IX_Family_MissionParishId and IX_Family_List (ParishId leading) for the new checks, the indexes of scripts 017 and 044.
CREATE OR ALTER PROCEDURE Diocese.usp_MissionParish_Manage
    @ActionId       int,
    @DioceseId      int,
    @Id             int           = NULL,
    @MainParishId   int           = NULL,
    @Code           nvarchar(20)  = NULL,
    @Name           nvarchar(250) = NULL,
    @Patron         nvarchar(250) = NULL,
    @StartedOn      date          = NULL,
    @EstablishedOn  date          = NULL,
    @AddressLine1   nvarchar(255) = NULL,
    @AddressLine2   nvarchar(255) = NULL,
    @City           nvarchar(100) = NULL,
    @StateId        int           = NULL,
    @ZipCode        nvarchar(10)  = NULL,
    @CountryId      int           = NULL,
    @Mobile         nvarchar(20)  = NULL,
    @Landline       nvarchar(20)  = NULL,
    @Email          nvarchar(255) = NULL,
    @Website        nvarchar(255) = NULL,
    @History        nvarchar(max) = NULL,
    @Notes          nvarchar(max) = NULL,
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

    DECLARE @MissionParishCodeKind tinyint = 3;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MainParishId AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0)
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
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @IsAutoCode bit = 0, @Prefix nvarchar(15), @NextNumber int;
        SELECT @IsAutoCode = IsAutoCode, @Prefix = MissionParishPrefix FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;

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
                WHERE DioceseId = @DioceseId AND CodeKind = @MissionParishCodeKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Diocese.CodeCounter (DioceseId, CodeKind, LastNumber) VALUES (@DioceseId, @MissionParishCodeKind, @NextNumber);
                END

                SET @Code = ISNULL(@Prefix, N'') + CAST(@NextNumber AS nvarchar(10));
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -99 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                    Mobile, Landline, Email, Website, History, Notes, CreatedBy)
            VALUES (@DioceseId, @MainParishId, @Code, @Name, @Patron, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId,
                    @Mobile, @Landline, @Email, @Website, @History, @Notes, @CreatedBy);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);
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
        UPDATE dbo.Parish
        SET MainParishId = @MainParishId, Name = @Name, Patron = @Patron, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
            AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Mobile = @Mobile, Landline = @Landline,
            Email = @Email, Website = @Website, History = @History, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0)
           AND EXISTS (SELECT 1 FROM Parish.Family WHERE MissionParishId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        UPDATE dbo.Parish
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND MainParishId IS NOT NULL AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT m.Id, m.Code, m.Name, m.MainParishId, mp.Name AS MainParishName, m.Patron, m.StartedOn, m.EstablishedOn, m.AddressLine1, m.AddressLine2,
               m.City, m.StateId, m.ZipCode, m.CountryId, m.Mobile, m.Landline, m.Email, m.Website, m.History, m.Notes
        FROM dbo.Parish AS m
        INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
        WHERE m.Id = @Id AND m.DioceseId = @DioceseId AND m.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT m.Id
        FROM dbo.Parish AS m
        INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
        WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0
          AND (@MainParishId IS NULL OR m.MainParishId = @MainParishId)
          AND (@Search IS NULL OR m.Name LIKE @Search + N'%' OR m.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN m.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN m.Code END DESC,
                 CASE WHEN @SortBy = N'mainParishName' AND @SortDescending = 0 THEN mp.Name END ASC,
                 CASE WHEN @SortBy = N'mainParishName' AND @SortDescending = 1 THEN mp.Name END DESC,
                 CASE WHEN @SortBy = N'patron' AND @SortDescending = 0 THEN m.Patron END ASC,
                 CASE WHEN @SortBy = N'patron' AND @SortDescending = 1 THEN m.Patron END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN m.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN m.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN m.Name END DESC,
                 m.Name ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, m.Name, m.MainParishId, mp.Name AS MainParishName, m.Patron, m.EstablishedOn, m.Mobile
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS m ON m.Id = pg.Id
        INNER JOIN dbo.Parish AS mp ON mp.Id = m.MainParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS m
        WHERE m.DioceseId = @DioceseId AND m.MainParishId IS NOT NULL AND m.IsDeleted = 0
          AND (@MainParishId IS NULL OR m.MainParishId = @MainParishId)
          AND (@Search IS NULL OR m.Name LIKE @Search + N'%' OR m.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form lists
    BEGIN
        SELECT p.Id, p.Name + N' (' + p.City + N')' AS Name
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
        ORDER BY p.Name, p.Id;

        SELECT c.Id, c.Name FROM dbo.Country AS c WHERE c.IsActive = 1 ORDER BY c.Name, c.Id;

        SELECT s.Id, s.CountryId, s.Name FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT ISNULL(s.IsAutoCode, CAST(0 AS bit)) AS IsAutoCode, s.MissionParishPrefix AS Prefix
        FROM (SELECT @DioceseId AS DioceseId) AS d
        LEFT JOIN Diocese.DioceseSetting AS s ON s.DioceseId = d.DioceseId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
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
    IF @ActionId = 1 OR @ActionId = 2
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

        IF @AdminEmail IS NOT NULL
           AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email = @AdminEmail AND IsDeleted = 0 AND (@CurrentAdminUserId IS NULL OR Id <> @CurrentAdminUserId))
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
        SELECT DISTINCT TRY_CAST(j.value AS int), @AssistantPastorRoleId FROM OPENJSON(ISNULL(@AssistantPastorIds, N'[]')) AS j;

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
        IF @CurrentAdminUserId IS NULL AND @AdminEmail IS NOT NULL AND @AdminPasswordEncrypted IS NULL
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE dbo.Parish
            SET Name = @Name, Patron = @Patron, VicariateId = @VicariateId, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
                AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Mobile = @Mobile, Landline = @Landline,
                Email = @Email, Website = @Website, Landmark = @Landmark, History = @History, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND DioceseId = @DioceseId;

            IF @CurrentAdminUserId IS NOT NULL
                UPDATE dbo.UserDetails
                SET FirstName = ISNULL(@AdminFirstName, FirstName), LastName = @AdminLastName, Gender = @AdminGender, Email = ISNULL(@AdminEmail, Email),
                    PasswordEncrypted = ISNULL(@AdminPasswordEncrypted, PasswordEncrypted), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @CurrentAdminUserId;
            ELSE IF @AdminEmail IS NOT NULL
            BEGIN
                INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, HasDiocesePortalAccess, CreatedBy)
                VALUES (@DioceseId, @Id, @AdminEmail, @AdminPasswordEncrypted, @AdminFirstName, @AdminLastName, @AdminGender, @AdminRoleId, 0, @UpdatedBy);
                UPDATE dbo.Parish SET AdminUserId = CAST(SCOPE_IDENTITY() AS int) WHERE Id = @Id;
            END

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
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
              AND (@VicariateId IS NULL OR p.VicariateId = @VicariateId)
              AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Code END ASC, CASE WHEN @SortDescending = 1 THEN p.Code END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy IN (N'patron', N'vicariateName', N'establishedOn', N'pastorName', N'city')
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
            LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
              AND (@VicariateId IS NULL OR p.VicariateId = @VicariateId)
              AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortBy = N'patron' AND @SortDescending = 0 THEN p.Patron END ASC,
                     CASE WHEN @SortBy = N'patron' AND @SortDescending = 1 THEN p.Patron END DESC,
                     CASE WHEN @SortBy = N'vicariateName' AND @SortDescending = 0 THEN v.Name END ASC,
                     CASE WHEN @SortBy = N'vicariateName' AND @SortDescending = 1 THEN v.Name END DESC,
                     CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN p.EstablishedOn END ASC,
                     CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN p.EstablishedOn END DESC,
                     CASE WHEN @SortBy = N'pastorName' AND @SortDescending = 0 THEN pa.FirstName END ASC,
                     CASE WHEN @SortBy = N'pastorName' AND @SortDescending = 1 THEN pa.FirstName END DESC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN p.City END ASC,
                     CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN p.City END DESC,
                     p.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
              AND (@VicariateId IS NULL OR p.VicariateId = @VicariateId)
              AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Name END ASC, CASE WHEN @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT p.Id, p.Code, p.Name, p.Patron, p.VicariateId, v.Name AS VicariateName, p.EstablishedOn, p.PastorId,
               LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS PastorName, p.City, p.Mobile
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS p ON p.Id = pg.Id
        LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId
        LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0
          AND (@VicariateId IS NULL OR p.VicariateId = @VicariateId)
          AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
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
