-- CFR app hub launch sign-in of the Diocese and Parish portals (owner decision of 2026-11-24): a person who opens the Diocese or Parish app from the CFR hub is signed in by the
-- API with no password, after CFR proved the e-mail and the diocese or parish the person chose (CFR ExchangeToken: entityType, productEntityId = dbo.Diocese.Id / dbo.Parish.Id).
-- New objects (no existing object is changed):
--   Diocese.usp_Authentication_FindLaunchUser  @Email, @DioceseId -> one row (UserId) or none: the live account with that e-mail in that diocese that may use the Diocese portal.
--   Parish.usp_Authentication_FindLaunchUser   @Email, @ParishId  -> one row (UserId) or none: the live account with that e-mail in that parish (or mission parish) that may use the
--                                                                    Parish portal.
-- Identity is by ids and flags only, never by name: dbo.UserDetails.DioceseId / ParishId must equal the id CFR sent and HasDiocesePortalAccess / HasParishPortalAccess must be 1;
-- a deleted account, or a deleted diocese or parish, is not found. A locked or deactivated account IS found (IsActive and IsLocked are read afterwards through
-- usp_Authentication_GetUser with @UserId so the API can answer 403 instead of 404). The session, roles and menu are then loaded by the existing Diocese/Parish
-- usp_Authentication_GetUser with @UserId, exactly as for a sign-in-as transfer. Idempotent.
-- Depends on: 003_dbo_Diocese.sql, 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 014_Diocese_Authentication_PortalAccess.sql, 053_dbo_UserDetails_ParishPortalAccess.sql.
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Authentication_FindLaunchUser
    @Email     nvarchar(255),
    @DioceseId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) u.Id AS UserId
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
    WHERE u.Email = @Email AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.HasDiocesePortalAccess = 1
    ORDER BY u.Id;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Authentication_FindLaunchUser
    @Email    nvarchar(255),
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1) u.Id AS UserId
    FROM dbo.UserDetails AS u
    INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
    WHERE u.Email = @Email AND u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.HasParishPortalAccess = 1
    ORDER BY u.Id;
END
GO
