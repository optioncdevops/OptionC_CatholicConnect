-- Religious Congregations, phase RC6 (Doc/Migration/ReligiousCongregation/README.md section 10.2, CongregationAuthentication): sign-in, profile, access check, password change and the
-- forgot / reset password flow of the Congregation portal. Passwords as Source/Database/README.md rules 9 to 11: encrypted and compared in SQL Server, never returned; a typed password
-- is copied into a local variable before any query uses it.
-- Who may sign in: a dbo.UserDetails row that is not deleted, has HasCongregationPortalAccess = 1 and a dbo.CongregationUser row of a congregation that is not deleted. The answer tells
-- active (the account and the congregation row both active) and locked apart, so the service can answer them after a correct password only.
--
-- dbo.usp_CongregationAuthentication_Manage, @ActionId in order with no gap (DefaultNumber in C#):
--   1 = get the account (One)      look-up by @UserId when given (profile, access check, password change), otherwise by @Email (sign-in). One row, none when not found: UserId, FirstName,
--                                  LastName, Email, PasswordMatches (1 only when @Password is exactly the account's password; a NULL @Password gives 0), IsActive, IsLocked, Role
--                                  (PortalRole), CongregationId, CongregationName, CongregationType, ProvinceId, ProvinceName, HouseId, HouseName.
--   2 = record a sign-in (Two)     dbo.CongregationUser.LastSignInAt = now for @UserId. Returns RowsAffected.
--   3 = change password (Three)    replaces the password of @UserId only when @CurrentPassword is its present password (dbo.fn_PasswordMatches); the new one through dbo.usp_Password_Encrypt.
--                                  Returns RowsAffected: 1 changed, 0 not changed (the service read the account just before, so 0 = a wrong current password).
--   Any other @ActionId: THROW 50001.
--
-- dbo.usp_CongregationPasswordReset_Manage (a port of Diocese.usp_PasswordReset_Manage, script 097, to the congregation accounts and dbo.CongregationPasswordReset):
--   1 = create a token for an e-mail (One)  UserId, FirstName, Email when the account may sign in (active, not locked) and has fewer than @MaxRequests tokens in the last @WindowMinutes
--                                           minutes; otherwise no row (the API answers the same neutral message). One transaction: earlier unused tokens used, the new row inserted.
--   2 = reset the password (Two)            RowsAffected 1 when the token was consumed (one UPDATE ... OUTPUT, single use under concurrency) and the password replaced, 0 when the token is
--                                           unknown, used, expired or its account may not sign in. Every other unused token of the user is marked used.
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: UX_UserDetails_Email, PK_UserDetails, UX_CongregationUser_UserId, PK_Congregation, PK_CongregationProvince, PK_CongregationHouse, UX_CongregationPasswordReset_TokenHash,
-- IX_CongregationPasswordReset_UserId_CreatedAt. No list, no paging.
-- Depends on: 117_dbo_PasswordEncryption_Passphrase.sql (dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches), 351_dbo_CongregationUser.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE dbo.usp_CongregationAuthentication_Manage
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

CREATE OR ALTER PROCEDURE dbo.usp_CongregationPasswordReset_Manage
    @ActionId      int,
    @Email         nvarchar(255) = NULL,
    @TokenHash     char(64)      = NULL,
    @NewPassword   nvarchar(40)  = NULL,
    @ExpiryMinutes int           = 30,
    @MaxRequests   int           = 3,
    @WindowMinutes int           = 15
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @NewPassword;

    IF @ActionId = 1        -- create a token for an e-mail
    BEGIN
        DECLARE @UserId int, @FirstName nvarchar(100), @UserEmail nvarchar(255);

        SELECT @UserId = u.Id, @FirstName = u.FirstName, @UserEmail = u.Email
        FROM dbo.UserDetails AS u
        INNER JOIN dbo.CongregationUser AS cu ON cu.UserId = u.Id AND cu.IsActive = 1
        INNER JOIN dbo.Congregation AS c ON c.Id = cu.CongregationId AND c.IsDeleted = 0
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasCongregationPortalAccess = 1;

        IF @UserId IS NULL
           OR (SELECT COUNT(*) FROM dbo.CongregationPasswordReset AS r WHERE r.UserId = @UserId AND r.CreatedAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @MaxRequests
        BEGIN
            SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(255)) AS Email WHERE 1 = 0;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE dbo.CongregationPasswordReset SET UsedAt = @Now WHERE UserId = @UserId AND UsedAt IS NULL;

            INSERT INTO dbo.CongregationPasswordReset (UserId, TokenHash, ExpiresAt)
            VALUES (@UserId, @TokenHash, DATEADD(MINUTE, @ExpiryMinutes, @Now));

            COMMIT TRANSACTION;
            SELECT @UserId AS UserId, @FirstName AS FirstName, @UserEmail AS Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- reset the password
    BEGIN
        DECLARE @Used TABLE (UserId int NOT NULL);
        DECLARE @ResetUserId int, @PasswordEncrypted varbinary(512);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE r
            SET r.UsedAt = @Now
            OUTPUT inserted.UserId INTO @Used (UserId)
            FROM dbo.CongregationPasswordReset AS r
            INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
            INNER JOIN dbo.CongregationUser AS cu ON cu.UserId = u.Id AND cu.IsActive = 1
            WHERE r.TokenHash = @TokenHash AND r.UsedAt IS NULL AND r.ExpiresAt > @Now
              AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasCongregationPortalAccess = 1;

            SELECT @ResetUserId = UserId FROM @Used;

            IF @ResetUserId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS RowsAffected;
                RETURN;
            END;

            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            UPDATE dbo.UserDetails
            SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @ResetUserId, UpdatedAt = @Now
            WHERE Id = @ResetUserId;

            UPDATE dbo.CongregationPasswordReset SET UsedAt = @Now WHERE UserId = @ResetUserId AND UsedAt IS NULL;

            COMMIT TRANSACTION;
            SELECT 1 AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
