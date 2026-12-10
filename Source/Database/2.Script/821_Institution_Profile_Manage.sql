-- =============================================================================================================
-- Script      : 821_Institution_Profile_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN2 (decision IN20): Institution.usp_Profile_Manage, My Profile of the Institution portal. The account and the institution come from the
--               token (the API passes UserContextData.UserId / InstitutionId), never from the request. The account is shared by every portal the e-mail uses (IN19), so a
--               name change shows everywhere. The e-mail is the login (and the identity CFR proves) and is not changed here. The staff record of the person is kept by
--               the Admin (IN30) and is not changed here either.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = get (One)       one row, none when the account has no row in the institution: UserId, FirstName, LastName, Email, PortalRole, RoleName, InstitutionId, InstitutionName,
--                       JobRoleName (the current job role of the staff row the access comes from, or NULL), LastSignInAt.
--   2 = update (Two)    FirstName, LastName of @UserId (UpdatedBy = @UserId). RowsAffected: 1 updated, 0 not found (deleted account or no portal access).
--   Any other @ActionId: THROW 50001.
-- Indexes     : PK_UserDetails, UX_InstitutionUser_UserId_InstitutionId, PK_Institution, PK_InstitutionStaff, PK_JobRole. No list.
-- Depends on  : 815, 816, 621 (Institution.JobRole), 622 (dbo.InstitutionStaff).
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-01, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_Profile_Manage
    @ActionId      int,
    @UserId        int,
    @InstitutionId int           = NULL,
    @FirstName     nvarchar(100) = NULL,
    @LastName      nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1        -- get
    BEGIN
        SELECT u.Id AS UserId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email, iu.PortalRole,
               CASE iu.PortalRole WHEN 1 THEN N'Institution Admin' ELSE N'Staff' END AS RoleName,
               i.Id AS InstitutionId, i.Name AS InstitutionName, r.Name AS JobRoleName, iu.LastSignInAt
        FROM Institution.InstitutionUser AS iu
        INNER JOIN dbo.UserDetails AS u ON u.Id = iu.UserId AND u.IsDeleted = 0 AND u.HasInstitutionPortalAccess = 1
        INNER JOIN dbo.Institution AS i ON i.Id = iu.InstitutionId AND i.IsDeleted = 0
        LEFT JOIN dbo.InstitutionStaff AS s ON s.Id = iu.StaffId AND s.IsDeleted = 0
        LEFT JOIN Institution.JobRole AS r ON r.Id = s.JobRoleId
        WHERE iu.UserId = @UserId AND iu.InstitutionId = @InstitutionId;
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        UPDATE dbo.UserDetails
        SET FirstName = LTRIM(RTRIM(@FirstName)), LastName = LTRIM(RTRIM(@LastName)), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @UserId AND IsDeleted = 0 AND HasInstitutionPortalAccess = 1;

        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
