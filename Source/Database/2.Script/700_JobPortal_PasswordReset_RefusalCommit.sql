-- Job Portal, phase JP0b (2026-12-04): JobPortal.usp_PasswordReset_Manage re-created from the 699 text with one change: ActionId 2 answers a refused token
-- (unknown, used, expired, or its user may no longer sign in) by COMMITTING its own empty transaction instead of ROLLBACK, as every other Job Portal procedure
-- refuses (691 to 697). Nothing was changed by the refused UPDATE, so the result is the same; a ROLLBACK inside the procedure ended a caller's outer
-- transaction and failed under INSERT ... EXEC (Msg 3915, found by db-test-699-password-sign-in.sql). 699 was applied to the development database only and is
-- not edited. ActionIds, parameters, result sets and limits are unchanged (see the 699 header).
-- Depends on: 699_JobPortal_PasswordSignIn.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_PasswordReset_Manage
    @ActionId      int,
    @Email         nvarchar(255) = NULL,
    @TokenHash     char(64)      = NULL,
    @NewPassword   nvarchar(40)  = NULL,
    @ExpiryMinutes int           = 1440,
    @MaxRequests   int           = 3,
    @WindowMinutes int           = 60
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
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

        IF @UserId IS NULL
           OR (SELECT COUNT(*) FROM JobPortal.PasswordReset AS r WHERE r.UserId = @UserId AND r.CreatedAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @MaxRequests
        BEGIN
            SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(255)) AS Email WHERE 1 = 0;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE JobPortal.PasswordReset SET UsedAt = @Now WHERE UserId = @UserId AND UsedAt IS NULL;

            INSERT INTO JobPortal.PasswordReset (UserId, TokenHash, ExpiresAt)
            VALUES (@UserId, @TokenHash, DATEADD(MINUTE, @ExpiryMinutes, @Now));

            COMMIT TRANSACTION;
            SELECT @UserId AS UserId, @FirstName AS FirstName, @UserEmail AS Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;
    END
    ELSE IF @ActionId = 2   -- reset the password
    BEGIN
        DECLARE @Used TABLE (UserId int NOT NULL);
        DECLARE @ResetUserId int, @ResetEmail nvarchar(255), @PasswordEncrypted varbinary(512);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE r
            SET r.UsedAt = @Now
            OUTPUT inserted.UserId INTO @Used (UserId)
            FROM JobPortal.PasswordReset AS r
            INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
            WHERE r.TokenHash = @TokenHash AND r.UsedAt IS NULL AND r.ExpiresAt > @Now
              AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0;

            SELECT @ResetUserId = UserId FROM @Used;

            IF @ResetUserId IS NULL
            BEGIN
                COMMIT TRANSACTION;   -- the refused UPDATE changed nothing
                SELECT 0 AS RowsAffected;
                RETURN;
            END;

            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            UPDATE dbo.UserDetails
            SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @ResetUserId, UpdatedAt = @Now
            WHERE Id = @ResetUserId;

            SELECT @ResetEmail = Email FROM dbo.UserDetails WHERE Id = @ResetUserId;

            UPDATE JobPortal.PasswordReset SET UsedAt = @Now WHERE UserId = @ResetUserId AND UsedAt IS NULL;

            DELETE FROM JobPortal.SignInThrottle
            WHERE EmailHash = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', LOWER(LTRIM(RTRIM(ISNULL(@ResetEmail, N''))))), 2));

            COMMIT TRANSACTION;
            SELECT 1 AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
