-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.usp_PasswordReset_Manage, moved from dbo.usp_CongregationPasswordReset_Manage because only the Congregation service
-- uses it. The body is the live definition of dbo.usp_CongregationPasswordReset_Manage on 2026-11-23 (last script 355 (v2 of 352)), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql, 443_Congregation_PortalScope.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC6: Congregation.usp_PasswordReset_Manage version 2 (version 1: script 352, applied). Found by the database test: a refused token (unknown, used,
-- expired, or an account that may not sign in) ended version 1 with ROLLBACK TRANSACTION, which also rolls back a caller's open transaction (a test inside BEGIN TRANSACTION, or an
-- INSERT ... EXEC, error 3915). Version 2 commits its own (empty) transaction instead: the single UPDATE ... OUTPUT that consumes the token changed no row, so nothing is undone and the
-- answer is the same (RowsAffected 0). Everything else is version 1 unchanged (see the header of script 352).
-- Depends on: 352_dbo_CongregationAuthentication.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Congregation.usp_PasswordReset_Manage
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
                COMMIT TRANSACTION;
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
