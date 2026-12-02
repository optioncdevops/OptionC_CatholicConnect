-- CFR app hub launch sign-in, version 2 (owner decision 2026-11-30): when the CFR code exchange names NO entity (entityType and productEntityId both empty), the person is found by the
-- e-mail CFR proved alone, but only when exactly one live account with that e-mail may use the portal. Zero or several matches return no row (the API answers "not found"), so a person
-- that exists in more than one diocese (or parish) is never signed in to a guess. When CFR does name the entity, the id is given and the procedures behave exactly as in script 159.
--   Diocese.usp_Authentication_FindLaunchUser  @Email, @DioceseId = NULL
--   Parish.usp_Authentication_FindLaunchUser   @Email, @ParishId  = NULL
-- Identity is by ids and flags only: a deleted account, diocese or parish is not found; HasDiocesePortalAccess / HasParishPortalAccess must be 1. A locked or deactivated account IS found
-- (the API reads IsActive and IsLocked afterwards and answers 403). No new object and no new ActionId. Depends on: 159_Diocese_Parish_Authentication_CfrLaunch.sql.
-- Idempotent. Run with sqlcmd -C -I -b.
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_Authentication_FindLaunchUser
    @Email     nvarchar(255),
    @DioceseId int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @DioceseId IS NOT NULL
    BEGIN
        SELECT TOP (1) u.Id AS UserId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
        WHERE u.Email = @Email AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.HasDiocesePortalAccess = 1
        ORDER BY u.Id;
    END
    ELSE
    BEGIN
        -- CFR named no diocese: only a single account with this e-mail is unambiguous.
        SELECT MAX(u.Id) AS UserId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Diocese AS d ON d.Id = u.DioceseId AND d.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.HasDiocesePortalAccess = 1
        HAVING COUNT(*) = 1;
    END
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Authentication_FindLaunchUser
    @Email    nvarchar(255),
    @ParishId int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ParishId IS NOT NULL
    BEGIN
        SELECT TOP (1) u.Id AS UserId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        WHERE u.Email = @Email AND u.ParishId = @ParishId AND u.IsDeleted = 0 AND u.HasParishPortalAccess = 1
        ORDER BY u.Id;
    END
    ELSE
    BEGIN
        -- CFR named no parish: only a single account with this e-mail is unambiguous.
        SELECT MAX(u.Id) AS UserId
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.HasParishPortalAccess = 1
        HAVING COUNT(*) = 1;
    END
END
GO
