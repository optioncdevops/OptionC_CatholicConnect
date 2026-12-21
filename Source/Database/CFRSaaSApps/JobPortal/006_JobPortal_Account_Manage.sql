-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 006: JobPortal.usp_Account_Manage, the sign-in sync on CFR.
-- Runs on: CFRSaaSApps. Depends on: 003, 004, 005; auth.User, auth.UserProduct, core.Diocese, core.Parish,
--          core.Organization (CFR).
-- Phase: JP11 step C1. Replaces the optionccom_parish procedure (scripts 674, 675, 702): the person is now the CFR user
-- named by the CFR launch (CfrLaunchExchangeResult.CfrUserId); no parish database users, no parishioner rows, no
-- optionccom_ed organization users, no password (decision C-D2).
--
-- @ActionId
--   1  sign-in sync of every account of @CfrUserId, and the start of the session. One account per place (UnitKind,
--      UnitId) of the person's live auth.UserProduct rows (active, not deleted, not login-disabled, at a diocese, parish
--      or school that exists); when the person has several products at one place, the row with a poster role
--      (JobPortal.PosterRole) wins, then the lowest CFRUserDetailId. PortalRole = UnitKind + 1 for a poster row, else 1
--      (a place without a live licence still shows 1: fn_AccountCurrent). IsAdult from auth.User.DateOfBirth; with no
--      date of birth, 0 when a row of the person at that place is in a TreatAsMinor group (Student), else 1.
--      Accounts of the person that are no longer backed by a row are switched off (IsActive 0, never deleted: their
--      jobs and applications keep their owner). The session is stamped on the first account (posters first).
--      Returns the person's current accounts, posters first; none when the CFR user does not exist.
--   2  get one current account (@Id).
--   3  the current accounts of the same person as the current account @Id, posters first.
-- The merge holds a range lock (HOLDLOCK) so two sign-ins of one person at the same moment cannot add the same account
-- twice (UX_Account_User_Unit is the second guard).
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'JobPortal.fn_AccountCurrent', N'IF') IS NULL
    THROW 50001, N'Run script 005 first.', 1;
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
                   COALESCE(d.DioceseId, p.DioceseId, o.DioceseId), COALESCE(p.ParishId, o.ParishId), o.ID,
                   CAST(CASE WHEN @DateOfBirth IS NOT NULL THEN CASE WHEN @DateOfBirth <= @AdultBorn THEN 1 ELSE 0 END
                             WHEN k.AnyMinorRole = 1 THEN 0 ELSE 1 END AS bit)
            FROM Ranked AS k
            LEFT JOIN core.Diocese AS d ON k.UnitKind = 1 AND d.DioceseId = k.UnitId AND d.IsDeleted = 0
            LEFT JOIN core.Parish AS p ON k.UnitKind = 2 AND p.ParishId = k.UnitId AND p.IsDeleted = 0
            LEFT JOIN core.Organization AS o ON k.UnitKind = 3 AND o.ID = k.UnitId AND o.IsDeleted = 0
            WHERE k.RowNo = 1 AND (d.DioceseId IS NOT NULL OR p.ParishId IS NOT NULL OR o.ID IS NOT NULL);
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
