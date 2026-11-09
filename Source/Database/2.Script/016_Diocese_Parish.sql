-- Diocese.usp_Parish_Manage: the Parish screens of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md rows 2.6, 2.8 to 2.10).
-- Replaces the legacy [Diocese].[GetParishDetails] (ActionId 2, 3, 4), [Diocese].[SaveParishDetails] and [Diocese].[GetParishSupportDetails].
-- Every action is limited to @DioceseId, the signed-in user's diocese. Rows with MainParishId are mission parishes (usp_MissionParish_Manage).
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)      parish + its administrator account (role 1 Admin, no Diocese portal access, password hash only) +
--                                       associate (11) and assistant (12) pastors, in one transaction; the pastor's account moves to the parish.
--                                       Result: new Id, or -99 code exists, -97 parish e-mail exists, -96 administrator e-mail exists,
--                                       -6 state not in country, -5 vicariate not of the diocese, -3 code required, -2 invalid pastor or clergy
--   2 = update (DefaultNumber.Two)      parish fields and the administrator account (password only when a new hash is given); the code, the
--                                       pastor and the clergy are not changed (the legacy form disabled them; Pastor Transfer changes them).
--                                       Result: 1, 0 not found, -97, -96, -6, -5, -7 a new administrator needs a password
--   3 = delete (DefaultNumber.Three)    soft delete of the parish and its administrator account; the clergy rows are removed and accounts
--                                       placed in the parish are released. Result: 1, 0 not found, -4 the parish has mission parishes.
--                                       (The legacy delete also soft-deleted every account of the parish, priests included; not reproduced.)
--   4 = get by id (DefaultNumber.Four)  result 1 the parish, 2 its mission parishes, 3 its administrator (no password), 4 its clergy
--   5 = get list (DefaultNumber.Five)   one page (search: prefix of name or code; filter @VicariateId; sort code, name, patron, vicariateName,
--                                       establishedOn, pastorName, city; default name), then the total count
--   6 = form lists (DefaultNumber.Six)  1 vicariates, 2 free pastors (role 6, not pastor or clergy of a parish), 3 possible clergy (roles 6,
--                                       11, 12), 4 countries, 5 states, 6 the code setting (IsAutoCode, ParishPrefix)
-- Not reproduced on purpose (Parish portal, later): the Parish portal rights templates, import settings, EDV organisation, family and
-- member code formats; pastor history rows are written by Pastor Transfer (phase 3).
-- Depends on: 013_dbo_Parish.sql, 007_Diocese_Setting.sql. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes: UX_Parish_DioceseId_Code, UX_Parish_Email, IX_Parish_List, IX_Parish_MainParishId, IX_Parish_VicariateId, UX_UserAccount_Email,
-- IX_UserAccount_DioceseId_PrimaryRoleId, IX_UserRole_RoleId, IX_ParishClergy_UserId. Plan checked 2026-11-09 (list on 100,000 rolled-back rows).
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
    @AdminPasswordHash  varchar(200)  = NULL,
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
           AND EXISTS (SELECT 1 FROM dbo.UserAccount WHERE Email = @AdminEmail AND IsDeleted = 0 AND (@CurrentAdminUserId IS NULL OR Id <> @CurrentAdminUserId))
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
                            FROM dbo.UserAccount AS u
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
                                     FROM dbo.UserAccount AS u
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

            INSERT INTO dbo.UserAccount (DioceseId, ParishId, Email, PasswordHash, FirstName, LastName, Gender, PrimaryRoleId, HasDiocesePortalAccess, CreatedBy)
            VALUES (@DioceseId, @NewId, @AdminEmail, @AdminPasswordHash, @AdminFirstName, @AdminLastName, @AdminGender, @AdminRoleId, 0, @CreatedBy);
            UPDATE dbo.Parish SET AdminUserId = CAST(SCOPE_IDENTITY() AS int) WHERE Id = @NewId;

            INSERT INTO dbo.ParishClergy (ParishId, UserId, RoleId, CreatedBy)
            SELECT @NewId, c.UserId, c.RoleId, @CreatedBy FROM @Clergy AS c;

            IF @PastorId IS NOT NULL
                UPDATE dbo.UserAccount SET ParishId = @NewId, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PastorId;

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
        IF @CurrentAdminUserId IS NULL AND @AdminEmail IS NOT NULL AND @AdminPasswordHash IS NULL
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
                UPDATE dbo.UserAccount
                SET FirstName = ISNULL(@AdminFirstName, FirstName), LastName = @AdminLastName, Gender = @AdminGender, Email = ISNULL(@AdminEmail, Email),
                    PasswordHash = ISNULL(@AdminPasswordHash, PasswordHash), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @CurrentAdminUserId;
            ELSE IF @AdminEmail IS NOT NULL
            BEGIN
                INSERT INTO dbo.UserAccount (DioceseId, ParishId, Email, PasswordHash, FirstName, LastName, Gender, PrimaryRoleId, HasDiocesePortalAccess, CreatedBy)
                VALUES (@DioceseId, @Id, @AdminEmail, @AdminPasswordHash, @AdminFirstName, @AdminLastName, @AdminGender, @AdminRoleId, 0, @UpdatedBy);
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

        BEGIN TRY
            BEGIN TRANSACTION;
            UPDATE dbo.Parish SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            UPDATE dbo.UserAccount SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @CurrentAdminUserId;
            UPDATE dbo.UserAccount SET ParishId = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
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
        LEFT JOIN dbo.UserAccount AS pa ON pa.Id = p.PastorId
        INNER JOIN dbo.State AS s ON s.Id = p.StateId
        INNER JOIN dbo.Country AS c ON c.Id = p.CountryId
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        SELECT m.Id, m.Code, m.Name, m.Patron, m.City
        FROM dbo.Parish AS m
        WHERE m.MainParishId = @Id AND m.DioceseId = @DioceseId AND m.IsDeleted = 0
        ORDER BY m.Name, m.Id;

        SELECT a.FirstName, a.LastName, a.Gender, a.Email
        FROM dbo.Parish AS p
        INNER JOIN dbo.UserAccount AS a ON a.Id = p.AdminUserId AND a.IsDeleted = 0
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0;

        SELECT pc.UserId, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, pc.RoleId
        FROM dbo.ParishClergy AS pc
        INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0
        INNER JOIN dbo.UserAccount AS u ON u.Id = pc.UserId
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
            LEFT JOIN dbo.UserAccount AS pa ON pa.Id = p.PastorId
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
        LEFT JOIN dbo.UserAccount AS pa ON pa.Id = p.PastorId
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
        FROM dbo.UserAccount AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = @PastorRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = @PastorRoleId))
          AND NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.PastorId = u.Id AND p.IsDeleted = 0)
          AND NOT EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc INNER JOIN dbo.Parish AS p ON p.Id = pc.ParishId AND p.IsDeleted = 0 WHERE pc.UserId = u.Id)
        ORDER BY Name, u.Id;

        SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name
        FROM dbo.UserAccount AS u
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
