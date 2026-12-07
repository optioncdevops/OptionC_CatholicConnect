-- =============================================================================================================
-- Script      : 720_Institution_PasswordReset_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN2 (Doc/Migration/Institution/README.md section 6, decisions IN8, IN20): Institution.usp_PasswordReset_Manage, the forgot-password and
--               set-password flow of the Institution portal on Institution.PasswordReset (716). A port of Congregation.usp_PasswordReset_Manage (445, with the fix of 355:
--               a refused token commits its own empty transaction instead of rolling back a caller's). The same set-password page consumes an invitation token
--               (Institution.usp_Invitation_Manage, 722) and a forgot-password token. Only the SHA-256 hash of a token reaches the database; the password is
--               encrypted in SQL Server (DB README rules 9 to 11) and copied into a local variable first.
--               May use the portal: the account is not deleted, active, not locked, has HasInstitutionPortalAccess = 1 and holds at least one active
--               Institution.InstitutionUser row of a live, active, open institution (a person whose only institution was closed gets no link, IN21).
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = create a token for an e-mail (One)  UserId, FirstName, Email when the account may use the portal and has fewer than @MaxRequests tokens in the last @WindowMinutes
--                                           minutes; otherwise no row (the API answers the same neutral message). One transaction: earlier unused tokens used, the new row
--                                           inserted (valid @ExpiryMinutes).
--   2 = set the password (Two)              RowsAffected 1 when the token was consumed (one UPDATE ... OUTPUT, single use under concurrency) and the password replaced, 0 when
--                                           the token is unknown, used, expired or its account may not use the portal. Every other unused token of the user is marked used.
--                                           An invited account has no institution row yet only if the invitation failed half way, which its transaction prevents.
--   Any other @ActionId: THROW 50001.
-- Indexes     : UX_UserDetails_Email, PK_UserDetails, UX_InstitutionUser_UserId_InstitutionId, PK_Institution, UX_PasswordReset_TokenHash, IX_PasswordReset_UserId_CreatedAt.
-- Depends on  : 117_dbo_PasswordEncryption_Passphrase.sql, 715, 716.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-01, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_PasswordReset_Manage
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
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasInstitutionPortalAccess = 1
          AND EXISTS (SELECT 1
                      FROM Institution.InstitutionUser AS iu
                      INNER JOIN dbo.Institution AS i ON i.Id = iu.InstitutionId AND i.IsDeleted = 0 AND i.IsActive = 1 AND i.ClosedOn IS NULL
                      WHERE iu.UserId = u.Id AND iu.IsActive = 1);

        IF @UserId IS NULL
           OR (SELECT COUNT(*) FROM Institution.PasswordReset AS r WHERE r.UserId = @UserId AND r.CreatedAt > DATEADD(MINUTE, -@WindowMinutes, @Now)) >= @MaxRequests
        BEGIN
            SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(255)) AS Email WHERE 1 = 0;
            RETURN;
        END;

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Institution.PasswordReset SET UsedAt = @Now WHERE UserId = @UserId AND UsedAt IS NULL;

            INSERT INTO Institution.PasswordReset (UserId, TokenHash, ExpiresAt)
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
    ELSE IF @ActionId = 2   -- set the password
    BEGIN
        DECLARE @Used TABLE (UserId int NOT NULL);
        DECLARE @ResetUserId int, @PasswordEncrypted varbinary(512);

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE r
            SET r.UsedAt = @Now
            OUTPUT inserted.UserId INTO @Used (UserId)
            FROM Institution.PasswordReset AS r
            INNER JOIN dbo.UserDetails AS u ON u.Id = r.UserId
            WHERE r.TokenHash = @TokenHash AND r.UsedAt IS NULL AND r.ExpiresAt > @Now
              AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasInstitutionPortalAccess = 1
              AND EXISTS (SELECT 1
                          FROM Institution.InstitutionUser AS iu
                          INNER JOIN dbo.Institution AS i ON i.Id = iu.InstitutionId AND i.IsDeleted = 0 AND i.IsActive = 1 AND i.ClosedOn IS NULL
                          WHERE iu.UserId = u.Id AND iu.IsActive = 1);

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

            UPDATE Institution.PasswordReset SET UsedAt = @Now WHERE UserId = @ResetUserId AND UsedAt IS NULL;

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
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
