-- =============================================================================================================
-- Script      : 728_Institution_StaffAccess_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN3 item IN3-6 (Doc/Migration/Institution/README.md decision IN9, section 5.3): Institution.usp_StaffAccess_Manage, the Access tab of a
--               staff person (Admin only). The access is given to the person's login in the institution (Institution.InstitutionUser of the staff row's AccountUserId) on
--               each grantable, active feature (Institution.ModuleFeature.IsGrantable = 1): 0 None (no row), 1 View (CanView), 2 Manage (CanView and CanManage).
--               Institution.usp_ModuleRight_Manage (718) already reads Institution.UserModuleAccess for the menu and for FeatureAccessFilter on every request, so a change
--               takes effect on the person's next request (the menu on the next sign-in or session read).
--               The institution (@InstitutionId) and the caller (@UserId) come from the token; the caller must hold an active Admin login here.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = get (One)     @StaffId. Result 1: one row Result (1 found; 0 the staff row is not in the institution; -1 the caller is not the Admin; -17 the person cannot sign in)
--                     and PortalRole of the person's login (1 Admin: has everything, the page shows no switches). Result 2: the grantable active features (FeatureId, Title,
--                     SortOrder, AccessLevel), empty unless Result is 1.
--   2 = save (Two)    @StaffId, @Access = JSON array of { FeatureId, AccessLevel } (0, 1, 2). Features that are not grantable or not active are ignored; AccessLevel 0
--                     removes the row. One row Result: 1 saved; 0; -1; -17; -18 the person is an Admin (has every access).
--   Any other @ActionId: THROW 50001. @Access not a JSON array: THROW 50003.
-- Indexes     : PK_InstitutionStaff, UX_InstitutionUser_UserId_InstitutionId, UX_UserModuleAccess_InstitutionUserId_ModuleFeatureId, PK_ModuleFeature (at most 10 features: no paging).
-- Depends on  : 622, 716, 717.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_StaffAccess_Manage
    @ActionId      int,
    @InstitutionId int,
    @UserId        int,
    @StaffId       int,
    @Access        nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, N'Unknown ActionId.', 1;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Result int = 1, @InstitutionUserId int, @PortalRole tinyint, @Found bit = 0;

    IF EXISTS (SELECT 1 FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0)
        SET @Found = 1;

    SELECT @InstitutionUserId = iu.Id, @PortalRole = iu.PortalRole
    FROM dbo.InstitutionStaff AS s
    INNER JOIN Institution.InstitutionUser AS iu ON iu.UserId = s.AccountUserId AND iu.InstitutionId = s.InstitutionId AND iu.IsActive = 1
    WHERE s.Id = @StaffId AND s.InstitutionId = @InstitutionId AND s.IsDeleted = 0;

    IF @Found = 0
        SET @Result = 0;
    ELSE IF NOT EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @UserId AND InstitutionId = @InstitutionId AND IsActive = 1 AND PortalRole = 1)
        SET @Result = -1;
    ELSE IF @InstitutionUserId IS NULL
        SET @Result = -17;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT @Result AS Result, CAST(ISNULL(@PortalRole, 0) AS int) AS PortalRole;

        SELECT f.Id AS FeatureId, f.Title, f.SortOrder,
               CAST(CASE WHEN a.CanManage = 1 THEN 2 WHEN a.CanView = 1 THEN 1 ELSE 0 END AS tinyint) AS AccessLevel
        FROM Institution.ModuleFeature AS f
        LEFT JOIN Institution.UserModuleAccess AS a ON a.InstitutionUserId = @InstitutionUserId AND a.ModuleFeatureId = f.Id
        WHERE @Result = 1 AND f.IsGrantable = 1 AND f.IsActive = 1
        ORDER BY f.SortOrder, f.Id;
        RETURN;
    END

    -- 2 = save
    IF @Result = 1 AND @PortalRole = 1
        SET @Result = -18;

    IF @Result <> 1
    BEGIN
        SELECT @Result AS Result;
        RETURN;
    END

    IF @Access IS NULL OR ISJSON(@Access) = 0 OR LEFT(LTRIM(@Access), 1) <> N'['
        THROW 50003, N'Access must be a JSON array.', 1;

    DECLARE @Wanted TABLE (FeatureId int NOT NULL PRIMARY KEY, AccessLevel tinyint NOT NULL);

    INSERT INTO @Wanted (FeatureId, AccessLevel)
    SELECT j.FeatureId, MAX(j.AccessLevel)
    FROM OPENJSON(@Access) WITH (FeatureId int, AccessLevel tinyint) AS j
    INNER JOIN Institution.ModuleFeature AS f ON f.Id = j.FeatureId AND f.IsGrantable = 1 AND f.IsActive = 1
    WHERE j.AccessLevel IN (0, 1, 2)
    GROUP BY j.FeatureId;

    BEGIN TRY
        BEGIN TRANSACTION;

        DELETE a
        FROM Institution.UserModuleAccess AS a
        INNER JOIN @Wanted AS w ON w.FeatureId = a.ModuleFeatureId AND w.AccessLevel = 0
        WHERE a.InstitutionUserId = @InstitutionUserId;

        UPDATE a
        SET a.CanView = 1, a.CanManage = CASE WHEN w.AccessLevel = 2 THEN 1 ELSE 0 END, a.UpdatedBy = @UserId, a.UpdatedAt = @Now
        FROM Institution.UserModuleAccess AS a
        INNER JOIN @Wanted AS w ON w.FeatureId = a.ModuleFeatureId AND w.AccessLevel > 0
        WHERE a.InstitutionUserId = @InstitutionUserId;

        INSERT INTO Institution.UserModuleAccess (InstitutionUserId, ModuleFeatureId, CanView, CanManage, CreatedBy)
        SELECT @InstitutionUserId, w.FeatureId, 1, CASE WHEN w.AccessLevel = 2 THEN 1 ELSE 0 END, @UserId
        FROM @Wanted AS w
        WHERE w.AccessLevel > 0
          AND NOT EXISTS (SELECT 1 FROM Institution.UserModuleAccess AS a WHERE a.InstitutionUserId = @InstitutionUserId AND a.ModuleFeatureId = w.FeatureId);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH

    SELECT 1 AS Result;
END
GO
