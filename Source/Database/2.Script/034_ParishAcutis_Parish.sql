-- ParishAcutis.usp_Parish_Manage: the Parish screens of the Acutis portal, across every diocese (Doc/Migration/ParishAcutis/MAPPING.md rows 4.1 to 4.4).
-- Replaces the legacy [Acutis].[GetAllParishDetails] (ActionId 1, 2), [acutis].[FetchParishDetails], [acutis].[SaveParishSetupDetails], [Diocese].[GetParishDetails]
-- (ActionId 3, the delete) and [dbo].[GetDioceseAndParishUsersData] (ActionId 2). The Diocese portal has its own procedure for ONE diocese (Diocese.usp_Parish_Manage,
-- script 016); this one writes the same shared tables (dbo.Parish, dbo.UserAccount, dbo.ParishClergy) for the Acutis administrators. Rows with MainParishId are mission
-- parishes: they belong to the Diocese service and are only counted here.
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)       parish + its administrator account (role 1 Admin, no portal access of the Diocese or Acutis, password hash only) + the pastor
--                                        and the associate (11) and assistant (12) pastors, in ONE transaction; the pastor's account moves to the parish. The code is typed.
--                                        Result: the new Id (> 0), or -1 code exists in the diocese, -2 parish e-mail exists, -3 administrator e-mail exists, -4 diocese does
--                                        not exist, -5 country not valid, -6 state not valid for the country, -7 pastor or clergy not valid. PreviousLogoFileName is NULL.
--   2 = update (DefaultNumber.Two)       the parish columns INCLUDING the state and the member-registration switch (the legacy update ignored both, defects F-7 and F-8)
--                                        and the administrator account found THROUGH the parish (never by a user id of the request): its name, gender and e-mail, its
--                                        password only when a hash is given. The diocese, the pastor and the clergy are not changed (the Diocese portal's Pastor Transfer
--                                        changes them). A logo name replaces the logo, @RemoveLogo removes it. A parish without an administrator account gets one when a
--                                        hash is given. Result: 1, 0 not found, -1, -2, -3, -5, -6, -8 a new administrator needs a password. PreviousLogoFileName is the file to remove.
--   3 = delete (DefaultNumber.Three)     soft delete of the parish and its administrator account ONLY (the legacy also deleted every account of the parish). Refused with
--                                        -9 while it has mission parishes, -10 while it has a pastor or clergy rows, -11 while accounts other than its administrator
--                                        belong to it (the members and staff). Result: 1, 0 not found (or a mission parish), -9, -10, -11. PreviousLogoFileName is the file to remove.
--   4 = get by id (DefaultNumber.Four)   one row: the parish, its diocese name, the administrator's name, gender and e-mail (NO password, NO hash, NO account id), the pastor's name,
--                                        the number of mission parishes and of clergy rows
--   5 = get list (DefaultNumber.Five)    one page of the main parishes of every diocese (search: prefix of the name or the code; filter @DioceseId; sort code, name, dioceseName,
--                                        startedOn, establishedOn, default name; every sort ends with the Id), then the total count. Each row carries the number of mission
--                                        parishes and InUse (the Delete action is refused while the parish has mission parishes, a pastor or clergy, or other accounts)
--   6 = form options (DefaultNumber.Six) 1 dioceses, 2 countries, 3 states, 4 free pastors of @DioceseId (role 6, active, not pastor or clergy of a parish), 5 possible clergy of
--                                        @DioceseId (roles 6, 11, 12); sets 4 and 5 are empty when @DioceseId is NULL. Bounded lists, returned whole.
--   7 = users of a parish (DefaultNumber.Seven)  result 1 the parish and diocese names (no row when the parish does not exist), 2 one page of its accounts (search: prefix of
--                                        the last name, first name or e-mail; sort name, email, role, status; NO password column), 3 the total count
--   8 = logo file name (DefaultNumber.Eight)  the stored logo file name of a parish, or no row
-- Duplicates are checked inside the transaction under range locks (UPDLOCK, HOLDLOCK) and guarded by the unique indexes: error 2601 or 2627 is mapped to the same codes by the
-- index name, so two saves at the same moment cannot both succeed.
-- Not reproduced on purpose: the legacy dbo.Organizations row and the EDV flags (deferred integration), the Parish portal rights templates, the import settings and the code formats
-- (Parish portal, later), the staff code (the new model has no such column; the counters are Diocese.CodeCounter), the sign-in-as button (deferred, D-A7).
-- Depends on: 013_dbo_Parish.sql, 033_dbo_Parish_AcutisAdmin.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Parish_DioceseId_Code, UX_Parish_Email, UX_UserAccount_Email (duplicate checks), IX_Parish_AcutisListName / _ListCode / _ListStartedOn / _ListEstablishedOn (the sorts),
-- IX_Parish_List (diocese filter, sort by diocese), IX_Diocese_ListName (sort by diocese), IX_Parish_MainParishId (mission parishes), IX_UserAccount_ParishId (InUse, delete guard),
-- IX_UserAccount_ParishUsers (users screen), PK_ParishClergy (clergy). Plan check: see the phase 4 TEST.md (case DB-1).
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
    @PasswordHash                varchar(200)   = NULL,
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

        IF NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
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
                            FROM dbo.UserAccount AS u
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
                                     FROM dbo.UserAccount AS u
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

            IF EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK) WHERE Email = @AdminEmail AND IsDeleted = 0)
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

            INSERT INTO dbo.UserAccount (DioceseId, ParishId, Email, PasswordHash, FirstName, LastName, Gender, PrimaryRoleId, IsActive, HasDiocesePortalAccess, CreatedBy)
            VALUES (@DioceseId, @NewId, @AdminEmail, @PasswordHash, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminGender, @AdminRoleId, 1, 0, @CreatedBy);

            SET @AdminId = CAST(SCOPE_IDENTITY() AS int);

            UPDATE dbo.Parish SET AdminUserId = @AdminId WHERE Id = @NewId;

            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT @NewId, c.UserId, c.RoleId, @CreatedBy FROM @Clergy AS c;

            IF @PastorId IS NOT NULL
                UPDATE dbo.UserAccount SET ParishId = @NewId, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PastorId;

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
                            WHEN ERROR_MESSAGE() LIKE N'%UX_UserAccount_Email%' THEN -3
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
            IF @AdminId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.UserAccount WHERE Id = @AdminId AND IsDeleted = 0)
                SET @AdminId = NULL;

            IF @AdminId IS NULL AND @PasswordHash IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK) WHERE Email = @AdminEmail AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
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
                UPDATE dbo.UserAccount
                SET Email = @AdminEmail, FirstName = @AdminFirstName, LastName = NULLIF(@AdminLastName, N''), Gender = @AdminGender,
                    PasswordHash = ISNULL(@PasswordHash, PasswordHash), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @AdminId;
            ELSE
            BEGIN
                INSERT INTO dbo.UserAccount (DioceseId, ParishId, Email, PasswordHash, FirstName, LastName, Gender, PrimaryRoleId, IsActive, HasDiocesePortalAccess, CreatedBy)
                VALUES (@DioceseId, @Id, @AdminEmail, @PasswordHash, @AdminFirstName, NULLIF(@AdminLastName, N''), @AdminGender, @AdminRoleId, 1, 0, @UpdatedBy);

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
                            WHEN ERROR_MESSAGE() LIKE N'%UX_UserAccount_Email%' THEN -3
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

            IF EXISTS (SELECT 1 FROM dbo.UserAccount WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @Id AND IsDeleted = 0 AND Id <> ISNULL(@AdminId, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result, CAST(NULL AS nvarchar(255)) AS PreviousLogoFileName;
                RETURN;
            END

            UPDATE dbo.Parish SET IsDeleted = 1, LogoFileName = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            IF @AdminId IS NOT NULL
                UPDATE dbo.UserAccount SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AdminId AND IsDeleted = 0;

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
        LEFT JOIN dbo.UserAccount AS pa ON pa.Id = p.PastorId
        LEFT JOIN dbo.UserAccount AS a ON a.Id = p.AdminUserId AND a.IsDeleted = 0
        WHERE p.Id = @Id AND p.MainParishId IS NULL AND p.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page is chosen on the narrow filtered index of the sort column (one branch per column, so the index order is used), then its rows are read by key.
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'code'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
              AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Code END ASC, CASE WHEN @SortDescending = 1 THEN p.Code END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'startedOn'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
              AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.StartedOn END ASC, CASE WHEN @SortDescending = 1 THEN p.StartedOn END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'establishedOn'
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
              AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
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
              AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN d.Name END ASC, CASE WHEN @SortDescending = 1 THEN d.Name END DESC, p.Name ASC, p.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id)
            SELECT p.Id
            FROM dbo.Parish AS p
            WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
              AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN p.Name END ASC, CASE WHEN @SortDescending = 1 THEN p.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN p.Id END ASC, CASE WHEN @SortDescending = 1 THEN p.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT p.Id, p.DioceseId, d.Name AS DioceseName, p.Code, p.Name, p.StartedOn, p.EstablishedOn, p.Mobile, p.AddressLine1, p.AddressLine2, p.City, p.Email,
               ISNULL(ms.Cnt, 0) AS MissionParishCount,
               CAST(CASE WHEN ms.Cnt > 0 OR p.PastorId IS NOT NULL OR cl.Hit IS NOT NULL OR us.Hit IS NOT NULL THEN 1 ELSE 0 END AS bit) AS InUse
        FROM @Page AS pg
        INNER JOIN dbo.Parish AS p ON p.Id = pg.Id
        INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        OUTER APPLY (SELECT COUNT(1) AS Cnt FROM dbo.Parish AS m WITH (FORCESEEK) WHERE m.MainParishId = p.Id AND m.IsDeleted = 0) AS ms
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.ParishClergy AS c WHERE c.ParishId = p.Id) AS cl
        OUTER APPLY (SELECT TOP (1) 1 AS Hit FROM dbo.UserAccount AS u WITH (FORCESEEK) WHERE u.ParishId = p.Id AND u.IsDeleted = 0 AND u.Id <> ISNULL(p.AdminUserId, 0)) AS us
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
        WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND (@DioceseId IS NULL OR p.DioceseId = @DioceseId)
          AND (@Search IS NULL OR p.Name LIKE @Search + N'%' OR p.Code LIKE @Search + N'%')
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
        FROM dbo.UserAccount AS u
        WHERE @DioceseId IS NOT NULL AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId))
          AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = u.Id AND p.IsDeleted = 0)
          AND NOT EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = u.Id)
        ORDER BY PersonName, u.Id;

        SELECT u.Id AS PersonId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS PersonName
        FROM dbo.UserAccount AS u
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

        DECLARE @UserPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SortBy = N'email'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.Email END ASC, CASE WHEN @SortDescending = 1 THEN u.Email END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'role'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'status'
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.IsActive END ASC, CASE WHEN @SortDescending = 1 THEN u.IsActive END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @UserPage (Id)
            SELECT u.Id
            FROM dbo.UserAccount AS u
            WHERE u.ParishId = @Id AND u.IsDeleted = 0
              AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN u.LastName END ASC, CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC, CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                     CASE WHEN @SortDescending = 0 THEN u.Id END ASC, CASE WHEN @SortDescending = 1 THEN u.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT u.Id AS UserId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email, u.PrimaryRoleId AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked,
               CAST(CASE WHEN u.Id = @AdminId THEN 1 ELSE 0 END AS bit) AS IsAdministrator
        FROM @UserPage AS pg
        INNER JOIN dbo.UserAccount AS u ON u.Id = pg.Id
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserAccount AS u
        WHERE u.ParishId = @Id AND u.IsDeleted = 0
          AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%' OR u.Email LIKE @Search + N'%')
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
