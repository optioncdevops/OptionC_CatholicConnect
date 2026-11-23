-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.usp_Authentication_Manage, moved from dbo.usp_CongregationAuthentication_Manage because only the Congregation service
-- uses it. The body is the live definition of dbo.usp_CongregationAuthentication_Manage on 2026-11-23 (last script 352), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql, 443_Congregation_PortalScope.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC6 (Doc/Migration/ReligiousCongregation/README.md section 10.2, CongregationAuthentication): sign-in, profile, access check, password change and the
-- forgot / reset password flow of the Congregation portal. Passwords as Source/Database/README.md rules 9 to 11: encrypted and compared in SQL Server, never returned; a typed password
-- is copied into a local variable before any query uses it.
-- Who may sign in: a dbo.UserDetails row that is not deleted, has HasCongregationPortalAccess = 1 and a dbo.CongregationUser row of a congregation that is not deleted. The answer tells
-- active (the account and the congregation row both active) and locked apart, so the service can answer them after a correct password only.
--
-- Congregation.usp_Authentication_Manage, @ActionId in order with no gap (DefaultNumber in C#):
--   1 = get the account (One)      look-up by @UserId when given (profile, access check, password change), otherwise by @Email (sign-in). One row, none when not found: UserId, FirstName,
--                                  LastName, Email, PasswordMatches (1 only when @Password is exactly the account's password; a NULL @Password gives 0), IsActive, IsLocked, Role
--                                  (PortalRole), CongregationId, CongregationName, CongregationType, ProvinceId, ProvinceName, HouseId, HouseName.
--   2 = record a sign-in (Two)     dbo.CongregationUser.LastSignInAt = now for @UserId. Returns RowsAffected.
--   3 = change password (Three)    replaces the password of @UserId only when @CurrentPassword is its present password (dbo.fn_PasswordMatches); the new one through dbo.usp_Password_Encrypt.
--                                  Returns RowsAffected: 1 changed, 0 not changed (the service read the account just before, so 0 = a wrong current password).
--   Any other @ActionId: THROW 50001.
--
-- Congregation.usp_PasswordReset_Manage (a port of Diocese.usp_PasswordReset_Manage, script 097, to the congregation accounts and dbo.CongregationPasswordReset):
--   1 = create a token for an e-mail (One)  UserId, FirstName, Email when the account may sign in (active, not locked) and has fewer than @MaxRequests tokens in the last @WindowMinutes
--                                           minutes; otherwise no row (the API answers the same neutral message). One transaction: earlier unused tokens used, the new row inserted.
--   2 = reset the password (Two)            RowsAffected 1 when the token was consumed (one UPDATE ... OUTPUT, single use under concurrency) and the password replaced, 0 when the token is
--                                           unknown, used, expired or its account may not sign in. Every other unused token of the user is marked used.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: UX_UserDetails_Email, PK_UserDetails, UX_CongregationUser_UserId, PK_Congregation, PK_CongregationProvince, PK_CongregationHouse, UX_CongregationPasswordReset_TokenHash,
-- IX_CongregationPasswordReset_UserId_CreatedAt. No list, no paging.
-- Depends on: 117_dbo_PasswordEncryption_Passphrase.sql (dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches), 351_dbo_CongregationUser.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Congregation.usp_Authentication_Manage
    @ActionId        int,
    @UserId          int           = NULL,
    @Email           nvarchar(255) = NULL,
    @Password        nvarchar(40)  = NULL,
    @CurrentPassword nvarchar(40)  = NULL,
    @NewPassword     nvarchar(40)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40), @GivenCurrent nvarchar(40), @GivenNew nvarchar(40);
    SET @GivenPassword = @Password;
    SET @GivenCurrent = @CurrentPassword;
    SET @GivenNew = @NewPassword;

    IF @ActionId = 1        -- get the account
    BEGIN
        DECLARE @Id int;

        IF @UserId IS NOT NULL
            SELECT @Id = u.Id FROM dbo.UserDetails AS u WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.HasCongregationPortalAccess = 1;
        ELSE
            SELECT @Id = u.Id FROM dbo.UserDetails AS u WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.HasCongregationPortalAccess = 1;

        SELECT u.Id AS UserId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email,
               CAST(CASE WHEN @GivenPassword IS NOT NULL AND dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) = 1 THEN 1 ELSE 0 END AS bit) AS PasswordMatches,
               CAST(CASE WHEN u.IsActive = 1 AND cu.IsActive = 1 THEN 1 ELSE 0 END AS bit) AS IsActive, u.IsLocked,
               cu.PortalRole AS Role, cu.CongregationId, c.Name AS CongregationName, c.CongregationType, cu.ProvinceId, v.Name AS ProvinceName, cu.HouseId, h.Name AS HouseName
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.CongregationUser AS cu ON cu.UserId = u.Id
        INNER JOIN dbo.Congregation AS c ON c.Id = cu.CongregationId AND c.IsDeleted = 0
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = cu.ProvinceId
        LEFT JOIN dbo.CongregationHouse AS h ON h.Id = cu.HouseId
        WHERE u.Id = @Id;
    END
    ELSE IF @ActionId = 2   -- record a sign-in
    BEGIN
        UPDATE dbo.CongregationUser SET LastSignInAt = SYSUTCDATETIME() WHERE UserId = @UserId;
        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE IF @ActionId = 3   -- change password
    BEGIN
        DECLARE @PasswordEncrypted varbinary(512);
        EXEC dbo.usp_Password_Encrypt @Password = @GivenNew, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        UPDATE u
        SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.CongregationUser AS cu ON cu.UserId = u.Id
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.HasCongregationPortalAccess = 1
          AND dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenCurrent) = 1;

        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
