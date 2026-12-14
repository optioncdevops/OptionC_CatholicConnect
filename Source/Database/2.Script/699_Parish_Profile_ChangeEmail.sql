-- My Profile / Communication Center: the signed-in user changes their own sign-in e-mail (dbo.UserDetails.Email).
-- New procedure Parish.usp_Profile_ChangeEmail (Parish.usp_Profile_Manage is unchanged):
--   the current password is checked in SQL Server (dbo.fn_PasswordMatches, as Parish.usp_Authentication_ChangePassword does), so a left-open session cannot take the account over;
--   the e-mail must not belong to another account that is not deleted (UX_UserDetails_Email, script 005);
--   the account rules are those of the change password procedure: not deleted, of a live parish, with Parish portal access or the parish administrator.
-- CFR: nothing to do here. The CFR user worker (script 606) compares a hash of dbo.UserDetails.Email with the last pushed one and pushes the new e-mail on its next round.
-- Result: 1 changed, 2 unchanged (same e-mail), 0 user not found, -1 current password wrong, -2 e-mail used by another account.
-- Depends on: 005_dbo_UserDetails.sql, 055_Parish_Authentication.sql (dbo.fn_PasswordMatches). Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Parish.usp_Profile_ChangeEmail
    @UserId          int,
    @Email           nvarchar(255),
    @CurrentPassword nvarchar(40),
    @UpdatedBy       int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewEmail nvarchar(255) = LTRIM(RTRIM(@Email)), @Stored varbinary(512), @OldEmail nvarchar(255);

    SELECT @Stored = u.PasswordEncrypted, @OldEmail = u.Email
    FROM dbo.UserDetails AS u
         INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.IsDeleted = 0
    WHERE u.Id = @UserId AND u.IsDeleted = 0 AND (u.HasParishPortalAccess = 1 OR p.AdminUserId = u.Id);

    IF @@ROWCOUNT = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    -- ISNULL: an account without a stored password (or a NULL answer) must never pass.
    IF ISNULL(dbo.fn_PasswordMatches(@Stored, @CurrentPassword), 0) <> 1
    BEGIN
        SELECT -1 AS Result;
        RETURN;
    END

    IF @OldEmail = @NewEmail
    BEGIN
        SELECT 2 AS Result;
        RETURN;
    END

    BEGIN TRANSACTION;

    IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @NewEmail AND IsDeleted = 0 AND Id <> @UserId)
    BEGIN
        ROLLBACK TRANSACTION;
        SELECT -2 AS Result;
        RETURN;
    END

    UPDATE dbo.UserDetails SET Email = @NewEmail, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @UserId;

    COMMIT TRANSACTION;
    SELECT 1 AS Result;
END
GO
