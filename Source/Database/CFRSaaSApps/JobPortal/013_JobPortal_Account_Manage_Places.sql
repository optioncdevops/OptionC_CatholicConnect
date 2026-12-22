-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 013: JobPortal.usp_Account_Manage reads the places through the views of 008.
-- Runs on: CFRSaaSApps. Depends on: 006, 008. Phase: JP11 step C2.
-- The procedure of 006 unchanged except the place joins of ActionId 1: JobPortal.PlaceDiocese, PlaceParish and PlaceSchool
-- instead of core.Diocese, core.Parish and core.Organization, so a school with a parish but no diocese of its own gets the
-- diocese of its parish (PlaceSchool.DioceseId) and sees that diocese's jobs. ActionIds 1, 2, 3 as in 006.
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'JobPortal.PlaceSchool', N'V') IS NULL
    THROW 50001, N'Run script 008 first.', 1;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Account_Manage
    @ActionId  int,
    @Id        int              = NULL,
    @CfrUserId uniqueidentifier = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- sign-in sync of every account of @CfrUserId, and the start of the session
    BEGIN
        DECLARE @Email nvarchar(512), @FirstName nvarchar(100), @LastName nvarchar(100), @DateOfBirth date,
                @AdultBorn date = DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date));

        SELECT @Email = u.Email, @FirstName = LEFT(ISNULL(u.FirstName, N''), 100), @LastName = LEFT(ISNULL(u.LastName, N''), 100), @DateOfBirth = u.DateOfBirth
        FROM auth.[User] AS u
        WHERE u.CFRUserId = @CfrUserId;

        DECLARE @Candidate TABLE
        (
            SourceId       int              NOT NULL,
            ProductId      uniqueidentifier NOT NULL,
            SourceRoleId   int              NULL,
            UnitKind       tinyint          NOT NULL,
            UnitId         int              NOT NULL,
            PortalRole     tinyint          NOT NULL,
            DioceseId      int              NULL,
            ParishId       int              NULL,
            OrganizationId int              NULL,
            IsAdult        bit              NOT NULL,
            PRIMARY KEY (UnitKind, UnitId)
        );

        IF @Email IS NOT NULL
        BEGIN
            WITH Row AS
            (
                SELECT up.CFRUserDetailId AS SourceId, up.ProductId, up.RoleId, x.UnitKind, CAST(up.OrgId AS int) AS UnitId,
                       CASE WHEN EXISTS (SELECT 1 FROM JobPortal.PosterRole AS pr
                                         WHERE pr.ProductId = up.ProductId AND pr.RoleId = up.RoleId AND pr.UnitKind = x.UnitKind) THEN 1 ELSE 0 END AS IsPoster,
                       CASE WHEN EXISTS (SELECT 1 FROM JobPortal.AudienceGroupRole AS gr
                                         JOIN JobPortal.AudienceGroupKind AS gk ON gk.Id = gr.GroupKindId AND gk.TreatAsMinor = 1
                                         WHERE gr.ProductId = up.ProductId AND gr.RoleId = up.RoleId) THEN 1 ELSE 0 END AS IsMinorRole
                FROM auth.UserProduct AS up
                CROSS APPLY (SELECT CAST(CASE up.OrgEntityType WHEN 2 THEN 1 WHEN 3 THEN 2 ELSE 3 END AS tinyint) AS UnitKind) AS x
                WHERE up.CFRUserId = @CfrUserId AND up.IsDeleted = 0 AND up.IsActive = 1 AND up.IsLoginDisabled = 0
                  AND up.OrgEntityType IN (1, 2, 3) AND up.OrgId BETWEEN 1 AND 2147483647
            ),
            Ranked AS
            (
                SELECT r.SourceId, r.ProductId, r.RoleId, r.UnitKind, r.UnitId, r.IsPoster,
                       ROW_NUMBER() OVER (PARTITION BY r.UnitKind, r.UnitId ORDER BY r.IsPoster DESC, r.SourceId) AS RowNo,
                       MAX(r.IsMinorRole) OVER (PARTITION BY r.UnitKind, r.UnitId) AS AnyMinorRole
                FROM Row AS r
            )
            INSERT INTO @Candidate (SourceId, ProductId, SourceRoleId, UnitKind, UnitId, PortalRole, DioceseId, ParishId, OrganizationId, IsAdult)
            SELECT k.SourceId, k.ProductId, k.RoleId, k.UnitKind, k.UnitId,
                   CAST(CASE WHEN k.IsPoster = 1 THEN k.UnitKind + 1 ELSE 1 END AS tinyint),
                   COALESCE(d.Id, p.DioceseId, o.DioceseId), COALESCE(p.Id, o.ParishId), o.Id,
                   CAST(CASE WHEN @DateOfBirth IS NOT NULL THEN CASE WHEN @DateOfBirth <= @AdultBorn THEN 1 ELSE 0 END
                             WHEN k.AnyMinorRole = 1 THEN 0 ELSE 1 END AS bit)
            FROM Ranked AS k
            LEFT JOIN JobPortal.PlaceDiocese AS d ON k.UnitKind = 1 AND d.Id = k.UnitId AND d.IsDeleted = 0
            LEFT JOIN JobPortal.PlaceParish AS p ON k.UnitKind = 2 AND p.Id = k.UnitId AND p.IsDeleted = 0
            LEFT JOIN JobPortal.PlaceSchool AS o ON k.UnitKind = 3 AND o.Id = k.UnitId AND o.IsDeleted = 0
            WHERE k.RowNo = 1 AND (d.Id IS NOT NULL OR p.Id IS NOT NULL OR o.Id IS NOT NULL);
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            MERGE JobPortal.Account WITH (HOLDLOCK) AS target
            USING @Candidate AS source
               ON target.CFRUserId = @CfrUserId AND target.UnitKind = source.UnitKind AND target.UnitId = source.UnitId
            WHEN MATCHED THEN
                UPDATE SET Email = @Email, SourceId = source.SourceId, ProductId = source.ProductId, SourceRoleId = source.SourceRoleId,
                           FirstName = @FirstName, LastName = @LastName, PortalRole = source.PortalRole, DioceseId = source.DioceseId,
                           ParishId = source.ParishId, OrganizationId = source.OrganizationId, IsAdult = source.IsAdult, IsActive = 1,
                           UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (CFRUserId, Email, SourceId, ProductId, SourceRoleId, UnitKind, UnitId, FirstName, LastName, PortalRole, DioceseId, ParishId,
                        OrganizationId, IsAdult)
                VALUES (@CfrUserId, @Email, source.SourceId, source.ProductId, source.SourceRoleId, source.UnitKind, source.UnitId, @FirstName,
                        @LastName, source.PortalRole, source.DioceseId, source.ParishId, source.OrganizationId, source.IsAdult);

            UPDATE a
            SET IsActive = 0, UpdatedAt = SYSUTCDATETIME()
            FROM JobPortal.Account AS a
            WHERE a.CFRUserId = @CfrUserId AND a.IsActive = 1
              AND NOT EXISTS (SELECT 1 FROM @Candidate AS c WHERE c.UnitKind = a.UnitKind AND c.UnitId = a.UnitId);

            WITH FirstAccount AS
            (
                SELECT TOP (1) a.LastSignInAt
                FROM JobPortal.Account AS a
                WHERE a.CFRUserId = @CfrUserId AND a.IsActive = 1
                ORDER BY a.PortalRole DESC, a.Id
            )
            UPDATE FirstAccount SET LastSignInAt = SYSUTCDATETIME();

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;

        SELECT c.AccountId, c.CFRUserId, c.Email, c.FirstName, c.LastName, c.ProductId, c.SourceRoleId, c.UnitKind, c.UnitId, c.PortalRole,
               c.DioceseId, c.DioceseName, c.ParishId, c.ParishName, c.OrganizationId, c.OrganizationName, c.IsAdult, c.SessionStartedAt
        FROM JobPortal.fn_AccountCurrent() AS c
        WHERE c.CFRUserId = @CfrUserId
        ORDER BY c.PortalRole DESC, c.AccountId;
    END
    ELSE IF @ActionId = 2   -- get one current account
    BEGIN
        SELECT c.AccountId, c.CFRUserId, c.Email, c.FirstName, c.LastName, c.ProductId, c.SourceRoleId, c.UnitKind, c.UnitId, c.PortalRole,
               c.DioceseId, c.DioceseName, c.ParishId, c.ParishName, c.OrganizationId, c.OrganizationName, c.IsAdult, c.SessionStartedAt
        FROM JobPortal.fn_AccountCurrent() AS c
        WHERE c.AccountId = @Id;
    END
    ELSE IF @ActionId = 3   -- the current accounts of the same person as the current account @Id
    BEGIN
        SELECT c.AccountId, c.CFRUserId, c.Email, c.FirstName, c.LastName, c.ProductId, c.SourceRoleId, c.UnitKind, c.UnitId, c.PortalRole,
               c.DioceseId, c.DioceseName, c.ParishId, c.ParishName, c.OrganizationId, c.OrganizationName, c.IsAdult, c.SessionStartedAt
        FROM JobPortal.fn_AccountCurrent() AS me
        JOIN JobPortal.fn_AccountCurrent() AS c ON c.CFRUserId = me.CFRUserId
        WHERE me.AccountId = @Id
        ORDER BY c.PortalRole DESC, c.AccountId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END;
GO
