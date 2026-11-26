-- ParishAcutis.usp_PasswordReset_Manage version 2: a request for a reset link can no longer be used to keep killing a victim's valid link, and the request limit cannot be passed by concurrent calls
-- (security audit). Replaces the definition of script 075; only ActionId 1 changes, ActionIds 2 and 3 are the text of script 075.
--   Before: creating a token marked every earlier unused token of the account as used, so anybody who knew an e-mail could invalidate the owner's link by asking for a new one, and the request
--   count was read before the transaction, so parallel calls all saw a count under the limit.
--   Now: ActionId 1 does the account look-up, the request count and the insert in ONE transaction; the count takes UPDLOCK, HOLDLOCK on the user's requests (a range lock on
--   IX_PasswordReset_UserId_CreatedAt), so concurrent calls count one after the other. A throttled call changes nothing. A new token no longer invalidates the earlier ones: they stay valid until they
--   expire (30 minutes) or the password is reset (ActionId 3 marks every token of the user as used), and at most @MaxRequests of them exist inside the window.
-- Depends on: 075_ParishAcutis_PasswordReset.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_PasswordReset_Manage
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

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @UserId = u.Id, @FirstName = u.FirstName, @UserEmail = u.Email
            FROM ParishAcutis.UserDetails AS u
            WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

            IF @UserId IS NULL
               OR (SELECT COUNT(*) FROM ParishAcutis.PasswordReset AS r WITH (UPDLOCK, HOLDLOCK) WHERE r.UserId = @UserId AND r.CreatedAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @MaxRequests
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(255)) AS Email WHERE 1 = 0;
                RETURN;
            END;

            INSERT INTO ParishAcutis.PasswordReset (UserId, TokenHash, ExpiresAt)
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
    ELSE IF @ActionId = 2   -- read a token
    BEGIN
        SELECT u.Id AS UserId, u.FirstName, u.Email
        FROM ParishAcutis.PasswordReset AS r
        INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = r.UserId
        WHERE r.TokenHash = @TokenHash AND r.UsedAt IS NULL AND r.ExpiresAt > @Now
          AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;
    END
    ELSE IF @ActionId = 3   -- reset the password
    BEGIN
        DECLARE @Used TABLE (UserId int NOT NULL);
        DECLARE @ResetUserId int, @PasswordEncrypted varbinary(512);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE r
            SET r.UsedAt = @Now
            OUTPUT inserted.UserId INTO @Used (UserId)
            FROM ParishAcutis.PasswordReset AS r
            INNER JOIN ParishAcutis.UserDetails AS u ON u.Id = r.UserId
            WHERE r.TokenHash = @TokenHash AND r.UsedAt IS NULL AND r.ExpiresAt > @Now
              AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

            SELECT @ResetUserId = UserId FROM @Used;

            IF @ResetUserId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS RowsAffected;
                RETURN;
            END;

            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            UPDATE ParishAcutis.UserDetails
            SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @ResetUserId, UpdatedAt = @Now
            WHERE Id = @ResetUserId;

            UPDATE ParishAcutis.PasswordReset SET UsedAt = @Now WHERE UserId = @ResetUserId AND UsedAt IS NULL;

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
