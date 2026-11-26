-- ParishAcutis.usp_Diocese_Manage version 7: a diocese that a Religious Congregation still refers to is in use. Script 490 is version 6, applied, not edited.
-- ActionId 3 (delete) answers -7 (in use) also while a live row refers to the diocese: dbo.Congregation.HomeDioceseId (the home diocese of a diocesan-right congregation),
-- a live dbo.CongregationPresence.DioceseId (a congregation present in the diocese) or a not deleted dbo.CongregationRequest.DioceseId (a request of the diocese, any status).
-- ActionId 5 (list): InUse is also 1 for such a diocese, so the grid disables Delete for the same rows the delete refuses.
-- The new checks take UPDLOCK, HOLDLOCK like the existing ones, so a congregation added at the same moment cannot slip between the check and the delete.
-- Every other action, parameter, result set and code is the text of version 6; the C# caller is unchanged (-7 already maps to the in-use status).
-- Indexes relied on: IX_Congregation_HomeDioceseId, IX_CongregationPresence_List (DioceseId, Status; filtered on IsDeleted = 0), IX_CongregationRequest_DioceseId_Status (filtered on IsDeleted = 0).
-- Depends on: 490_ParishAcutis_Diocese_SearchAllColumns.sql, 460_dbo_Congregation.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Diocese_Manage
    @ActionId        int,
    @Id              int            = NULL,
    @Code            nvarchar(20)   = NULL,
    @Name            nvarchar(250)  = NULL,
    @Motto           nvarchar(50)   = NULL,
    @StartedOn       date           = NULL,
    @EstablishedOn   date           = NULL,
    @AddressLine1    nvarchar(255)  = NULL,
    @AddressLine2    nvarchar(255)  = NULL,
    @City            nvarchar(50)   = NULL,
    @StateId         int            = NULL,
    @ZipCode         nvarchar(10)   = NULL,
    @CountryId       int            = NULL,
    @Email           nvarchar(255)  = NULL,
    @Mobile          nvarchar(20)   = NULL,
    @Phone           nvarchar(20)   = NULL,
    @Fax             nvarchar(15)   = NULL,
    @Website         nvarchar(255)  = NULL,
    @IsClosed        bit            = NULL,
    @LogoFileName    nvarchar(255)  = NULL,
    @RemoveLogo      bit            = 0,
    @AdminEmail      nvarchar(255)  = NULL,
    @AdminFirstName  nvarchar(100)  = NULL,
    @AdminLastName   nvarchar(100)  = NULL,
    @AdminGender     tinyint        = NULL,
    @Password        nvarchar(40)   = NULL,
    @CreatedBy       int            = NULL,
    @UpdatedBy       int            = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AdminRoleId int = 1;
    DECLARE @NewId int, @AdminId int, @PreviousLogo nvarchar(255), @DioceseName nvarchar(250);

    DECLARE @PasswordEncrypted varbinary(512);
    IF @ActionId = 1 OR @ActionId = 2
        EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        -- Reference checks shared by insert and update. An update of a diocese that does not exist answers 0 first.
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @Id AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @AdminEmail AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            INSERT INTO dbo.Diocese (Code, Name, Motto, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Email, Mobile, Phone, Fax, Website, IsClosed, LogoFileName, CreatedBy)
            VALUES (@Code, @Name, @Motto, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Email, @Mobile, @Phone, @Fax, @Website, ISNULL(@IsClosed, 0), @LogoFileName, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess, Gender, CreatedBy)
            VALUES (@NewId, @AdminEmail, @PasswordEncrypted, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId, 1, 1, @AdminGender, @CreatedBy);

            SET @AdminId = CAST(SCOPE_IDENTITY() AS int);

            UPDATE dbo.Diocese SET AdminUserId = @AdminId WHERE Id = @NewId;

            INSERT INTO Diocese.DioceseSetting (DioceseId, CreatedBy) VALUES (@NewId, @CreatedBy);

            INSERT INTO Diocese.ModuleRight (DioceseId, RoleId, FeatureId, AccessRight, CreatedBy)
            SELECT @NewId, d.RoleId, d.FeatureId, d.AccessRight, @CreatedBy
            FROM ParishAcutis.DioceseDefaultRight AS d;

            IF @@ROWCOUNT = 0
                THROW 50030, 'ParishAcutis.DioceseDefaultRight has no rows: a new diocese would have no rights.', 1;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_Code%' THEN -1
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_Name%' THEN -2
                            WHEN ERROR_MESSAGE() LIKE N'%UX_UserDetails_Email%' THEN -3
                            ELSE -1 END AS Result,
                       CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @AdminId = AdminUserId, @PreviousLogo = LogoFileName
            FROM dbo.Diocese WITH (UPDLOCK)
            WHERE Id = @Id AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Code = @Code AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Diocese WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            -- The administrator account found through the diocese; a missing or deleted one is created again when a password was given.
            IF @AdminId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @AdminId AND IsDeleted = 0)
                SET @AdminId = NULL;

            IF @AdminId IS NULL AND @PasswordEncrypted IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @AdminEmail AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            UPDATE dbo.Diocese
            SET Code = @Code, Name = @Name, Motto = @Motto, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1,
                AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Email = @Email,
                Mobile = @Mobile, Phone = @Phone, Fax = @Fax, Website = @Website, IsClosed = ISNULL(@IsClosed, IsClosed),
                LogoFileName = CASE WHEN @LogoFileName IS NOT NULL THEN @LogoFileName WHEN @RemoveLogo = 1 THEN NULL ELSE LogoFileName END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            IF @AdminId IS NOT NULL
                UPDATE dbo.UserDetails
                SET Email = @AdminEmail, FirstName = @AdminFirstName, LastName = NULLIF(@AdminLastName, N''), Gender = @AdminGender,
                    PasswordEncrypted = ISNULL(@PasswordEncrypted, PasswordEncrypted), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @AdminId;
            ELSE
            BEGIN
                INSERT INTO dbo.UserDetails (DioceseId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasDiocesePortalAccess, Gender, CreatedBy)
                VALUES (@Id, @AdminEmail, @PasswordEncrypted, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminRoleId, 1, 1, @AdminGender, @UpdatedBy);

                SET @AdminId = CAST(SCOPE_IDENTITY() AS int);

                UPDATE dbo.Diocese SET AdminUserId = @AdminId WHERE Id = @Id;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @LogoFileName IS NOT NULL OR @RemoveLogo = 1 THEN @PreviousLogo END AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_Code%' THEN -1
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Diocese_Name%' THEN -2
                            WHEN ERROR_MESSAGE() LIKE N'%UX_UserDetails_Email%' THEN -3
                            ELSE -1 END AS Result,
                       CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @AdminId = AdminUserId, @PreviousLogo = LogoFileName
            FROM dbo.Diocese WITH (UPDLOCK)
            WHERE Id = @Id AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.Vicariate WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
               OR EXISTS (SELECT 1 FROM dbo.Congregation WITH (UPDLOCK, HOLDLOCK) WHERE HomeDioceseId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.CongregationPresence WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM dbo.CongregationRequest WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @Id AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            UPDATE dbo.Diocese SET IsDeleted = 1, LogoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            IF @AdminId IS NOT NULL
                UPDATE dbo.UserDetails SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AdminId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @PreviousLogo AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT d.Id, d.Code, d.Name, d.Motto, d.StartedOn, d.EstablishedOn, d.AddressLine1, d.AddressLine2, d.City, d.StateId, d.ZipCode, d.CountryId,
               d.Email, d.Mobile, d.Phone, d.Fax, d.Website, d.IsClosed,
               CAST(CASE WHEN d.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo,
               a.Email AS AdminEmail, a.FirstName AS AdminFirstName, ISNULL(a.LastName, N'') AS AdminLastName, a.Gender AS AdminGender
        FROM dbo.Diocese AS d
        LEFT JOIN dbo.UserDetails AS a ON a.Id = d.AdminUserId AND a.IsDeleted = 0
        WHERE d.Id = @Id AND d.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows
        -- are read by key.
        DECLARE @Pattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Closed' ELSE N'Open' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Code END ASC, CASE WHEN @SortDescending = 1 THEN d.Code END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'startedOn'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Closed' ELSE N'Open' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.StartedOn END ASC, CASE WHEN @SortDescending = 1 THEN d.StartedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'establishedOn'
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Closed' ELSE N'Open' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.EstablishedOn END ASC, CASE WHEN @SortDescending = 1 THEN d.EstablishedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT d.Id
            FROM dbo.Diocese AS d
            WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
              AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Closed' ELSE N'Open' END LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Name END ASC, CASE WHEN @SortDescending = 1 THEN d.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN d.Id END ASC, CASE WHEN @SortDescending = 1 THEN d.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT d.Id, d.Code, d.Name, d.StartedOn, d.EstablishedOn, d.Mobile, d.AddressLine1, d.AddressLine2, d.City, d.Email, d.IsClosed,
               CAST(CASE WHEN pr.Hit IS NOT NULL OR vi.Hit IS NOT NULL OR us.Hit IS NOT NULL OR cg.Hit IS NOT NULL OR cp.Hit IS NOT NULL OR cr.Hit IS NOT NULL THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.Diocese AS d ON d.Id = pg.Id
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.Parish AS p WITH (FORCESEEK) WHERE p.DioceseId = d.Id AND p.IsDeleted = 0) AS pr
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.Vicariate AS v WITH (FORCESEEK) WHERE v.DioceseId = d.Id AND v.IsDeleted = 0) AS vi
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.UserDetails AS u WITH (FORCESEEK) WHERE u.DioceseId = d.Id AND u.IsDeleted = 0 AND u.Id <> ISNULL(d.AdminUserId, 0)) AS us
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.Congregation AS g WITH (FORCESEEK) WHERE g.HomeDioceseId = d.Id AND g.IsDeleted = 0) AS cg
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.CongregationPresence AS q WITH (FORCESEEK) WHERE q.DioceseId = d.Id AND q.IsDeleted = 0) AS cp
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.CongregationRequest AS r WITH (FORCESEEK) WHERE r.DioceseId = d.Id AND r.IsDeleted = 0) AS cr
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0 AND (@IsClosed IS NULL OR d.IsClosed = @IsClosed)
          AND (@Pattern IS NULL OR d.Code LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), d.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), d.EstablishedOn, 101) LIKE @Pattern OR d.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(d.AddressLine1, N''), NULLIF(d.AddressLine2, N''), NULLIF(d.City, N'')) LIKE @Pattern OR d.Email LIKE @Pattern OR CASE WHEN d.IsClosed = 1 THEN N'Closed' ELSE N'Open' END LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form options (bounded lists, returned whole)
    BEGIN
        SELECT c.Id AS CountryId, c.Name AS CountryName, c.Code AS CountryCode,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName
        FROM dbo.State AS s
        WHERE s.IsActive = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 7   -- users of a diocese: the diocese, one page of its portal users, the total count
    BEGIN
        SELECT @DioceseName = d.Name, @AdminId = d.AdminUserId
        FROM dbo.Diocese AS d
        WHERE d.Id = @Id AND d.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT CAST(NULL AS nvarchar(250)) AS DioceseName WHERE 1 = 0;
            RETURN;
        END

        SELECT @DioceseName AS DioceseName;

        DECLARE @UserPattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @UserPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'email'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.Email END ASC, CASE WHEN @SortDescending = 1 THEN u.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'role'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.IsActive END ASC, CASE WHEN @SortDescending = 1 THEN u.IsActive END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
              AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.LastName END ASC, CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id AS UserId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email, u.PrimaryRoleId AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked,
               CAST(CASE WHEN u.Id = @AdminId THEN 1 ELSE 0 END AS bit) AS IsAdministrator
        FROM @UserPage AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        WHERE u.DioceseId = @Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
          AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- logo file name
    BEGIN
        SELECT d.LogoFileName
        FROM dbo.Diocese AS d
        WHERE d.Id = @Id AND d.IsDeleted = 0 AND d.LogoFileName IS NOT NULL;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
