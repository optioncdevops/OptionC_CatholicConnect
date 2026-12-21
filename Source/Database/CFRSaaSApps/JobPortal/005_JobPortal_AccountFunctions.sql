-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 005: the account functions, rebuilt on CFR.
-- Runs on: CFRSaaSApps. Depends on: 003 (PosterRole, AudienceGroupKind, AudienceGroupRole), 004 (Account),
--          auth.User, auth.UserProduct, core.Diocese, core.Parish, core.Organization, lic.OrganizationProduct (CFR).
-- Phase: JP11 step C1. Same names and result columns as the optionccom_parish versions (scripts 674 to 762), so the
-- procedures of the later steps keep their shape; Vicariate is gone (no deanery, decision C-D3) and the source is CFR.
--
-- Functions (all inline):
--   fn_UnitLicensed(@UnitKind, @UnitId)   one row when the place holds an active Job Portal licence (lic.OrganizationProduct,
--                                         AssignStatus 1, not deleted, inside its start and end dates). Product
--                                         D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8 (script 001).
--   fn_AccountCurrent()                   the accounts that are live now: active, the source CFR row still active, not
--                                         login-disabled, at the same place with the same role. PortalRole drops to 1
--                                         (Job Seeker) while the place has no live licence.
--   fn_SeekerAccount(@AccountId)          the current Job Seeker account, or none.
--   fn_AccountUnderAge(@AccountId)        the live minor rule: IsAdult 0, or a CFR date of birth under 18.
--   fn_AccountGroup(@AccountId)           the audience groups of the account: every live CFR row of the person at the
--                                         same place whose (product, role) is in AudienceGroupRole. GroupId is always 0.
--   fn_PosterUnit(@AccountId)             the place a current poster posts for (UnitKind 1 diocese, 2 parish, 3 school).
--   fn_UnitPosterAccount(@UnitKind, @UnitId)  the current poster accounts of one place.
-- UnitKind to CFR OrgEntityType: 1 -> 2 (diocese), 2 -> 3 (parish), 3 -> 1 (school).
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'JobPortal.Account', N'U') IS NULL OR OBJECT_ID(N'JobPortal.AudienceGroupRole', N'U') IS NULL
    THROW 50001, N'Run scripts 003 and 004 first.', 1;
GO

CREATE OR ALTER FUNCTION JobPortal.fn_UnitLicensed(@UnitKind tinyint, @UnitId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(1 AS bit) AS IsLicensed
    WHERE EXISTS (SELECT 1
                  FROM lic.OrganizationProduct AS lp
                  WHERE lp.ProductId = 'D81C34C8-17A8-4D77-A5FD-4A69C60D6FD8' AND lp.IsDeleted = 0 AND lp.AssignStatus = 1
                    AND (lp.ActiveStartDate IS NULL OR lp.ActiveStartDate <= SYSUTCDATETIME())
                    AND (lp.ActiveEndDate IS NULL OR lp.ActiveEndDate >= CAST(CAST(SYSUTCDATETIME() AS date) AS datetime))
                    AND (   (@UnitKind = 1 AND lp.OrgEntityType = 2 AND lp.CFRDioceseId = @UnitId)
                         OR (@UnitKind = 2 AND lp.OrgEntityType = 3 AND lp.CFRParishId = @UnitId)
                         OR (@UnitKind = 3 AND lp.OrgEntityType = 1 AND lp.CFROrgId = @UnitId)))
);
GO

CREATE OR ALTER FUNCTION JobPortal.fn_AccountCurrent()
RETURNS TABLE
AS
RETURN
(
    SELECT a.Id AS AccountId, a.CFRUserId, a.Email, a.FirstName, a.LastName, a.ProductId, a.SourceRoleId, a.UnitKind, a.UnitId,
           CAST(CASE WHEN a.PortalRole > 1 AND lic.IsLicensed = 1 THEN a.PortalRole ELSE 1 END AS tinyint) AS PortalRole,
           a.DioceseId, d.DioceseName, a.ParishId, p.ParishName, a.OrganizationId, o.OrgName AS OrganizationName, a.IsAdult,
           (SELECT MAX(s.LastSignInAt) FROM JobPortal.Account AS s WHERE s.CFRUserId = a.CFRUserId) AS SessionStartedAt
    FROM JobPortal.Account AS a
    JOIN auth.UserProduct AS up ON up.CFRUserDetailId = a.SourceId AND up.CFRUserId = a.CFRUserId AND up.ProductId = a.ProductId
                               AND up.IsDeleted = 0 AND up.IsActive = 1 AND up.IsLoginDisabled = 0
                               AND up.OrgEntityType = CASE a.UnitKind WHEN 1 THEN 2 WHEN 2 THEN 3 ELSE 1 END AND up.OrgId = a.UnitId
                               AND (up.RoleId = a.SourceRoleId OR (up.RoleId IS NULL AND a.SourceRoleId IS NULL))
    LEFT JOIN core.Diocese AS d ON d.DioceseId = a.DioceseId
    LEFT JOIN core.Parish AS p ON p.ParishId = a.ParishId
    LEFT JOIN core.Organization AS o ON o.ID = a.OrganizationId
    OUTER APPLY JobPortal.fn_UnitLicensed(a.UnitKind, a.UnitId) AS lic
    WHERE a.IsActive = 1
);
GO

CREATE OR ALTER FUNCTION JobPortal.fn_SeekerAccount(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT a.AccountId, a.IsAdult
    FROM JobPortal.fn_AccountCurrent() AS a
    WHERE a.AccountId = @AccountId AND a.PortalRole = 1
);
GO

CREATE OR ALTER FUNCTION JobPortal.fn_AccountUnderAge(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(CASE WHEN ac.IsAdult = 0
                       OR EXISTS (SELECT 1 FROM auth.[User] AS u
                                  WHERE u.CFRUserId = ac.CFRUserId AND u.DateOfBirth > DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date)))
                     THEN 1 ELSE 0 END AS bit) AS IsUnderAge
    FROM JobPortal.Account AS ac
    WHERE ac.Id = @AccountId
);
GO

CREATE OR ALTER FUNCTION JobPortal.fn_AccountGroup(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT DISTINCT r.GroupKindId AS GroupKind, 0 AS GroupId
    FROM JobPortal.Account AS a
    JOIN auth.UserProduct AS up ON up.CFRUserId = a.CFRUserId AND up.IsDeleted = 0 AND up.IsActive = 1 AND up.IsLoginDisabled = 0
                               AND up.OrgEntityType = CASE a.UnitKind WHEN 1 THEN 2 WHEN 2 THEN 3 ELSE 1 END AND up.OrgId = a.UnitId
    JOIN JobPortal.AudienceGroupRole AS r ON r.ProductId = up.ProductId AND r.RoleId = up.RoleId
    JOIN JobPortal.AudienceGroupKind AS k ON k.Id = r.GroupKindId AND k.IsActive = 1
    WHERE a.Id = @AccountId AND a.IsActive = 1
);
GO

CREATE OR ALTER FUNCTION JobPortal.fn_PosterUnit(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    SELECT a.AccountId, a.UnitKind, a.UnitId,
           CAST(CASE a.UnitKind WHEN 1 THEN a.DioceseName WHEN 2 THEN a.ParishName ELSE a.OrganizationName END AS nvarchar(250)) AS UnitName,
           a.DioceseId
    FROM JobPortal.fn_AccountCurrent() AS a
    WHERE a.AccountId = @AccountId AND a.PortalRole IN (2, 3, 4)
);
GO

CREATE OR ALTER FUNCTION JobPortal.fn_UnitPosterAccount(@UnitKind tinyint, @UnitId int)
RETURNS TABLE
AS
RETURN
(
    SELECT a.AccountId FROM JobPortal.fn_AccountCurrent() AS a WHERE @UnitKind = 1 AND a.DioceseId = @UnitId AND a.UnitKind = 1 AND a.PortalRole = 2
    UNION ALL
    SELECT a.AccountId FROM JobPortal.fn_AccountCurrent() AS a WHERE @UnitKind = 2 AND a.ParishId = @UnitId AND a.UnitKind = 2 AND a.PortalRole = 3
    UNION ALL
    SELECT a.AccountId FROM JobPortal.fn_AccountCurrent() AS a WHERE @UnitKind = 3 AND a.OrganizationId = @UnitId AND a.UnitKind = 3 AND a.PortalRole = 4
);
GO
