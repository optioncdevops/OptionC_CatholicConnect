-- ParishAcutis.usp_Parish_Manage version 5: the two grids of the Parish screens are searched on every column they show, not only the start of the name and the code.
-- ActionId 5 (Parish Details grid): @Search matches, anywhere in the text and in any case, the id (code), name, diocese name, start date and establishment date as the grid shows them
-- (MM/DD/YYYY), mobile number, address (line 1, line 2 and city joined with a comma, as the grid shows it), email and the number of mission parishes.
-- ActionId 7 (users of a parish grid): @Search matches the name (as shown, "Last, First"), role, email, the status text (Active / Inactive), Locked (Yes / No) and Administrator (Yes / No).
-- The wildcards of the typed text are escaped (a typed % _ [ is an ordinary character) and the text is trimmed. The page and the count use the same predicate, so the total always matches the
-- rows. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in script 070. The diocese (ActionId 5) and the role (ActionId 7) are now
-- joined in every page branch and in the count because the grids search them; both joins are by primary key and were already made by the rows of the page.
-- Cost: a contains-match cannot use an index seek (the earlier prefix match could on name and code). The MainParishId IS NULL, IsDeleted = 0 and diocese filters stay first, so the scan
-- is the main parishes of the chosen diocese (all parishes when no diocese is chosen: the biggest list of this procedure, up to 100,000 rows; the plan must be checked on that volume).
-- The mission parish count is a seek per candidate row, evaluated only when a search text is typed. The users of one parish are bounded by ParishId.
-- Depends on: 070_ParishAcutis_Parish_V4.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Parish_Manage
    @ActionId                    int,
    @Id                          int            = NULL,
    @DioceseId                   int            = NULL,
    @Code                        nvarchar(20)   = NULL,
    @Name                        nvarchar(250)  = NULL,
    @Patron                      nvarchar(250)  = NULL,
    @StartedOn                   date           = NULL,
    @EstablishedOn               date           = NULL,
    @AddressLine1                nvarchar(255)  = NULL,
    @AddressLine2                nvarchar(255)  = NULL,
    @City                        nvarchar(100)  = NULL,
    @StateId                     int            = NULL,
    @ZipCode                     nvarchar(10)   = NULL,
    @CountryId                   int            = NULL,
    @Mobile                      nvarchar(20)   = NULL,
    @Landline                    nvarchar(20)   = NULL,
    @Email                       nvarchar(255)  = NULL,
    @Website                     nvarchar(255)  = NULL,
    @IsMemberRegistrationEnabled bit            = NULL,
    @LogoFileName                nvarchar(255)  = NULL,
    @RemoveLogo                  bit            = 0,
    @PastorId                    int            = NULL,
    @AssociatePastorIds          nvarchar(max)  = NULL,
    @AssistantPastorIds          nvarchar(max)  = NULL,
    @AdminEmail                  nvarchar(255)  = NULL,
    @AdminFirstName              nvarchar(100)  = NULL,
    @AdminLastName               nvarchar(100)  = NULL,
    @AdminGender                 tinyint        = NULL,
    @Password                    nvarchar(40)   = NULL,
    @CreatedBy                   int            = NULL,
    @UpdatedBy                   int            = NULL,
    @PageNumber                  int            = 1,
    @PageSize                    int            = 10,
    @Search                      nvarchar(100)  = NULL,
    @SortBy                      nvarchar(50)   = NULL,
    @SortDescending              bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AdminRoleId int = 1, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12;
    DECLARE @NewId int, @AdminId int, @PreviousLogo nvarchar(255), @ParishName nvarchar(250), @DioceseName nvarchar(250), @CurrentPastorId int;

    DECLARE @PasswordEncrypted varbinary(512);
    IF @ActionId = 1 OR @ActionId = 2
        EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        -- Reference checks shared by insert and update. An update of a parish that does not exist (or is a mission parish) answers 0 first.
        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @Id AND MainParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @ActionId = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -5 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -12 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        DECLARE @Clergy TABLE (UserId int NULL, RoleId int NOT NULL);
        INSERT INTO @Clergy (UserId, RoleId)
        SELECT DISTINCT TRY_CAST(j.value AS int), @AssociatePastorRoleId FROM OPENJSON(ISNULL(@AssociatePastorIds, N'[]')) AS j
        UNION
        SELECT DISTINCT TRY_CAST(j.value AS int), @AssistantPastorRoleId FROM OPENJSON(ISNULL(@AssistantPastorIds, N'[]')) AS j;

        -- The pastor and the clergy are accounts of the diocese with the right role; a person holds one place only.
        IF @PastorId IS NOT NULL
           AND (NOT EXISTS (SELECT 1
                            FROM dbo.UserDetails AS u
                            WHERE u.Id = @PastorId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                              AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId)))
                OR EXISTS (SELECT 1 FROM dbo.Parish WHERE PastorId = @PastorId AND IsDeleted = 0)
                OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = @PastorId)
                OR EXISTS (SELECT 1 FROM @Clergy WHERE UserId = @PastorId))
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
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
            SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0)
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

            INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, PastorId, StartedOn, EstablishedOn, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, Mobile, Landline,
                                    Email, Website, IsMemberRegistrationEnabled, LogoFileName, CreatedBy)
            VALUES (@DioceseId, @Code, @Name, @Patron, @PastorId, @StartedOn, @EstablishedOn, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @Mobile, @Landline,
                    @Email, @Website, ISNULL(@IsMemberRegistrationEnabled, 0), @LogoFileName, @CreatedBy);

            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, IsActive, HasDiocesePortalAccess, CreatedBy)
            VALUES (@DioceseId, @NewId, @AdminEmail, @PasswordEncrypted, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminGender, @AdminRoleId, 1, 0, @CreatedBy);

            SET @AdminId = CAST(SCOPE_IDENTITY() AS int);

            UPDATE dbo.Parish SET AdminUserId = @AdminId WHERE Id = @NewId;

            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT @NewId, c.UserId, c.RoleId, @CreatedBy FROM @Clergy AS c;

            IF @PastorId IS NOT NULL
                UPDATE dbo.UserDetails SET ParishId = @NewId, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PastorId;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Parish_DioceseId_Code%' THEN -1
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Parish_Email%' THEN -2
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

            SELECT @DioceseId = DioceseId, @AdminId = AdminUserId, @PreviousLogo = LogoFileName
            FROM dbo.Parish WITH (UPDLOCK)
            WHERE Id = @Id AND MainParishId IS NULL AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE DioceseId = @DioceseId AND Code = @Code AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            -- The administrator account is found through the parish; a missing or deleted one is created again when a password was given.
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

            UPDATE dbo.Parish
            SET Code = @Code, Name = @Name, Patron = @Patron, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2,
                City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId, Mobile = @Mobile, Landline = @Landline, Email = @Email, Website = @Website,
                IsMemberRegistrationEnabled = ISNULL(@IsMemberRegistrationEnabled, IsMemberRegistrationEnabled),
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
                INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, Gender, PrimaryRoleId, IsActive, HasDiocesePortalAccess, CreatedBy)
                VALUES (@DioceseId, @Id, @AdminEmail, @PasswordEncrypted, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminGender, @AdminRoleId, 1, 0, @UpdatedBy);

                SET @AdminId = CAST(SCOPE_IDENTITY() AS int);

                UPDATE dbo.Parish SET AdminUserId = @AdminId WHERE Id = @Id;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CASE WHEN @LogoFileName IS NOT NULL OR @RemoveLogo = 1 THEN @PreviousLogo END AS PreviousLogoFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT CASE WHEN ERROR_MESSAGE() LIKE N'%UX_Parish_DioceseId_Code%' THEN -1
                            WHEN ERROR_MESSAGE() LIKE N'%UX_Parish_Email%' THEN -2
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

            SELECT @AdminId = AdminUserId, @CurrentPastorId = PastorId, @PreviousLogo = LogoFileName
            FROM dbo.Parish WITH (UPDLOCK)
            WHERE Id = @Id AND MainParishId IS NULL AND IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Parish WITH (UPDLOCK, HOLDLOCK) WHERE MainParishId = @Id AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF @CurrentPastorId IS NOT NULL OR EXISTS (SELECT 1 FROM dbo.ParishClergy WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @Id AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            -- The records of the parish: a parish that still has families or members is "referred" (the legacy refused a parish with baptisms, audit DEC-12).
            -- Seeks on UX_Family_ParishId_Code and UX_Member_ParishId_Code (both filtered on IsDeleted = 0).
            IF EXISTS (SELECT 1 FROM Parish.Family WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @Id AND IsDeleted = 0)
               OR EXISTS (SELECT 1 FROM Parish.Member WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @Id AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            UPDATE dbo.Parish SET IsDeleted = 1, LogoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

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
        SELECT p.Id, p.DioceseId, d.Name AS DioceseName, p.Code, p.Name, p.Patron, p.StartedOn, p.EstablishedOn, p.AddressLine1, p.AddressLine2, p.City, p.StateId, p.ZipCode,
               p.CountryId, p.Mobile, p.Landline, p.Email, p.Website, p.IsMemberRegistrationEnabled,
               CAST(CASE WHEN p.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo,
               LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS PastorName,
               (SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS MissionParishCount,
               (SELECT COUNT(1) FROM dbo.ParishClergy AS c WHERE c.ParishId = p.Id) AS ClergyCount,
               a.Email AS AdminEmail, a.FirstName AS AdminFirstName, ISNULL(a.LastName, N'') AS AdminLastName, a.Gender AS AdminGender
        FROM dbo.Parish AS p
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        LEFT JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId
        LEFT JOIN dbo.UserDetails AS a ON a.Id = p.AdminUserId AND a.IsDeleted = 0
        WHERE p.Id = @Id AND p.MainParishId IS NULL AND p.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows are read by key.
        DECLARE @Pattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Code END ASC, CASE WHEN @SortDescending = 1 THEN p.Code END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'startedOn'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.StartedOn END ASC, CASE WHEN @SortDescending = 1 THEN p.StartedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'establishedOn'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.EstablishedOn END ASC, CASE WHEN @SortDescending = 1 THEN p.EstablishedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'dioceseName'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Diocese AS d
            INNER JOIN dbo.Parish AS p ON p.DioceseId = d.Id
            WHERE d.IsDeleted = 0 AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Name END ASC, CASE WHEN @SortDescending = 1 THEN d.Name END DESC, p.Name ASC, p.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
              AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Name END ASC, CASE WHEN @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT p.Id, p.DioceseId, d.Name AS DioceseName, p.Code, p.Name, p.StartedOn, p.EstablishedOn, p.Mobile, p.AddressLine1, p.AddressLine2, p.City, p.Email,
               ISNULL(ms.Cnt, 0) AS MissionParishCount,
               CAST(CASE WHEN ms.Cnt > 0 OR p.PastorId IS NOT NULL OR cl.Hit IS NOT NULL OR us.Hit IS NOT NULL OR fm.Hit IS NOT NULL OR me.Hit IS NOT NULL THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS p ON p.Id = pg.Id
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        OUTER APPLY (SELECT COUNT(1) AS Cnt FROM dbo.Parish AS m WITH (FORCESEEK) WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS ms
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.ParishClergy AS c WHERE c.ParishId = p.Id) AS cl
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.UserDetails AS u WITH (FORCESEEK) WHERE u.ParishId = p.Id AND u.IsDeleted = 0 AND u.Id <> ISNULL(p.AdminUserId, 0)) AS us
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM Parish.Family AS fa WHERE fa.ParishId = p.Id AND fa.IsDeleted = 0) AS fm
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM Parish.Member AS mb WHERE mb.ParishId = p.Id AND mb.IsDeleted = 0) AS me
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
          AND (@Pattern IS NULL OR p.Code LIKE @Pattern OR p.Name LIKE @Pattern OR d.Name LIKE @Pattern OR CONVERT(varchar(10), p.StartedOn, 101) LIKE @Pattern OR CONVERT(varchar(10), p.EstablishedOn, 101) LIKE @Pattern OR p.Mobile LIKE @Pattern OR CONCAT_WS(N', ', NULLIF(p.AddressLine1, N''), NULLIF(p.AddressLine2, N''), NULLIF(p.City, N'')) LIKE @Pattern OR p.Email LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.Parish AS m WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS varchar(10)) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- form options (bounded lists, returned whole)
    BEGIN
        SELECT d.Id AS DioceseId, d.Code AS DioceseCode, d.Name AS DioceseName
        FROM dbo.Diocese AS d
        WHERE d.IsDeleted = 0
        ORDER BY d.Name, d.Id;

        SELECT c.Id AS CountryId, c.Name AS CountryName, c.Code AS CountryCode,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName
        FROM dbo.State AS s
        WHERE s.IsActive = 1
        ORDER BY s.Name, s.Id;

        SELECT u.Id AS PersonId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PersonName
        FROM dbo.UserDetails AS u
        WHERE @DioceseId IS NOT NULL AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId))
          AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = u.Id AND p.IsDeleted = 0)
          AND NOT EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = u.Id)
        ORDER BY PersonName, u.Id;

        SELECT u.Id AS PersonId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PersonName
        FROM dbo.UserDetails AS u
        WHERE @DioceseId IS NOT NULL AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
               OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId IN (@PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)))
        ORDER BY PersonName, u.Id;
    END
    ELSE IF @ActionId = 7   -- users of a parish: the parish, one page of its accounts, the total count
    BEGIN
        SELECT @ParishName = p.Name, @DioceseName = d.Name, @AdminId = p.AdminUserId
        FROM dbo.Parish AS p
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE p.Id = @Id AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT CAST(NULL AS nvarchar(250)) AS ParishName, CAST(NULL AS nvarchar(250)) AS DioceseName WHERE 1 = 0;
            RETURN;
        END

        SELECT @ParishName AS ParishName, @DioceseName AS DioceseName;

        DECLARE @UserPattern nvarchar(302) = CASE WHEN LTRIM(RTRIM(ISNULL(@Search, N''))) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @UserPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'email'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserDetails AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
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
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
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
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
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
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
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
        WHERE u.ParishId = @Id AND u.IsDeleted = 0
          AND (@UserPattern IS NULL OR ISNULL(u.LastName, N'') + N', ' + u.FirstName LIKE @UserPattern OR r.Name LIKE @UserPattern OR u.Email LIKE @UserPattern OR CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @UserPattern OR CASE WHEN u.IsLocked = 1 THEN N'Yes' ELSE N'No' END LIKE @UserPattern OR CASE WHEN u.Id = @AdminId THEN N'Yes' ELSE N'No' END LIKE @UserPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- logo file name
    BEGIN
        SELECT p.LogoFileName
        FROM dbo.Parish AS p
        WHERE p.Id = @Id AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.LogoFileName IS NOT NULL;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
