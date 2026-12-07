-- =============================================================================================================
-- Script      : 658_Institution_Authentication_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN2 (Doc/Migration/Institution/README.md section 6, decisions IN19, IN20, IN21): Institution.usp_Authentication_Manage, the sign-in, the
--               Choose Your Institution list, the account in one institution (session and the access check of every request), the sign-in time, the password change
--               and the CFR launch look-up of the Institution portal. A port of Congregation.usp_Authentication_Manage (444) to Institution.InstitutionUser, with the
--               institution chosen per row (IN19).
--               Passwords as Source/Database/README.md rules 9 to 11: encrypted and compared in SQL Server (dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches), never
--               returned; a typed password is copied into a local variable before any query uses it.
--               Who may sign in: a dbo.UserDetails row that is not deleted, has HasInstitutionPortalAccess = 1 (654) and holds at least one active
--               Institution.InstitutionUser row of an institution that is not deleted, is active and not closed (IN21); the same rows are the institutions it opens. The answers tell an inactive and a locked
--               account apart, so the API answers them only after a correct password.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = get the account (One)          by @UserId when given, otherwise by @Email (sign-in); only an account with a live institution link. One row, none when not
--                                      found (an unknown e-mail does the same password work): UserId, FirstName, LastName, Email, PasswordMatches
--                                      (1 only when @Password is exactly the account's password; a NULL @Password gives 0), IsActive, IsLocked.
--   2 = institutions (Two)             the institutions @UserId may open (Choose Your Institution): InstitutionId, InstitutionName, InstitutionTypeName, City, DioceseName,
--                                      PortalRole, RoleName, ordered by name. A handful per person: not paged.
--   3 = account in an institution (Three) @UserId in @InstitutionId. One row, none when the account or the row does not exist: UserId, FirstName, LastName, Email, IsActive
--                                      (the account, the row and the institution all active, the institution open), IsLocked, PortalRole, InstitutionUserId, StaffId,
--                                      InstitutionId, InstitutionName, InstitutionTypeId, InstitutionTypeName, DioceseName.
--   4 = record a sign-in (Four)        Institution.InstitutionUser.LastSignInAt = now for @UserId in @InstitutionId. Returns RowsAffected.
--   5 = change password (Five)         replaces the password of @UserId only when @CurrentPassword is its present password. Returns RowsAffected: 1 changed, 0 not changed
--                                      (the API read the account just before, so 0 = a wrong current password).
--   6 = CFR launch account (Six)       mirror of 605 (no entity named): the one live account with @Email, HasInstitutionPortalAccess = 1 and a live institution
--                                      link (as action 1), else no row (UX_UserDetails_Email
--                                      already allows one live row per e-mail; HAVING COUNT = 1 keeps the 605 rule). A locked or inactive account IS found (the API answers 403).
--                                      Which institution it opens is checked by action 2 / 3 with the id of the launch.
--   Any other @ActionId: THROW 50001.
-- Indexes     : UX_UserDetails_Email, PK_UserDetails, UX_InstitutionUser_UserId_InstitutionId (also the link check of actions 1 and 6), PK_Institution, PK_InstitutionType, PK_Diocese. No list, no paging.
-- Depends on  : 117_dbo_PasswordEncryption_Passphrase.sql (dbo.usp_Password_Encrypt, dbo.fn_PasswordMatches), 654, 655.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-01, NOT applied (no database in the session).
-- Changes to this unapplied script (security review, IN2):
--   - Actions 1 and 6: an account is found only when, besides HasInstitutionPortalAccess = 1, it holds at least one active Institution.InstitutionUser row of a
--     live, active, open institution (the rule of action 2 and of 659 action 1). An account whose every link was switched off (revoked, closed, deleted institution)
--     is answered exactly as an unknown e-mail (no row), so neither the message nor the flow tells it apart. The flag stays as a cheap first filter; the link decides.
--   - Action 1: when no account is found and a password was typed, dbo.fn_PasswordMatches runs against a dummy encrypted value and the answer is discarded (equal
--     sign-in work, the approach of 572_ParishAcutis_Authentication_EqualSignInWork.sql), so the response time does not tell a known e-mail from an unknown one.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_Authentication_Manage
    @ActionId        int,
    @UserId          int           = NULL,
    @InstitutionId   int           = NULL,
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

        -- Only an account with a live link to an institution (the rule of action 2); any other answers as an unknown e-mail.
        IF @UserId IS NOT NULL
            SELECT @Id = u.Id
            FROM dbo.UserDetails AS u
            WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.HasInstitutionPortalAccess = 1
              AND EXISTS (SELECT 1
                          FROM Institution.InstitutionUser AS iu
                          INNER JOIN dbo.Institution AS i ON i.Id = iu.InstitutionId AND i.IsDeleted = 0 AND i.IsActive = 1 AND i.ClosedOn IS NULL
                          WHERE iu.UserId = u.Id AND iu.IsActive = 1);
        ELSE
            SELECT @Id = u.Id
            FROM dbo.UserDetails AS u
            WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.HasInstitutionPortalAccess = 1
              AND EXISTS (SELECT 1
                          FROM Institution.InstitutionUser AS iu
                          INNER JOIN dbo.Institution AS i ON i.Id = iu.InstitutionId AND i.IsDeleted = 0 AND i.IsActive = 1 AND i.ClosedOn IS NULL
                          WHERE iu.UserId = u.Id AND iu.IsActive = 1);

        -- Equal work for an unknown account (572): the same decrypt-and-compare as for a known one, the answer is discarded.
        IF @Id IS NULL AND @GivenPassword IS NOT NULL
        BEGIN
            DECLARE @Discarded bit = dbo.fn_PasswordMatches(dbo.fn_PasswordEncrypt(N'dummy-password-for-equal-work'), @GivenPassword);
        END;

        SELECT u.Id AS UserId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email,
               CAST(CASE WHEN @GivenPassword IS NOT NULL AND dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) = 1 THEN 1 ELSE 0 END AS bit) AS PasswordMatches,
               u.IsActive, u.IsLocked
        FROM dbo.UserDetails AS u
        WHERE u.Id = @Id;
    END
    ELSE IF @ActionId = 2   -- institutions of the account
    BEGIN
        SELECT i.Id AS InstitutionId, i.Name AS InstitutionName, t.Name AS InstitutionTypeName, i.City, d.Name AS DioceseName, iu.PortalRole,
               CASE iu.PortalRole WHEN 1 THEN N'Institution Admin' ELSE N'Staff' END AS RoleName
        FROM Institution.InstitutionUser AS iu
        INNER JOIN dbo.UserDetails AS u ON u.Id = iu.UserId AND u.IsDeleted = 0 AND u.HasInstitutionPortalAccess = 1
        INNER JOIN dbo.Institution AS i ON i.Id = iu.InstitutionId AND i.IsDeleted = 0 AND i.IsActive = 1 AND i.ClosedOn IS NULL
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        WHERE iu.UserId = @UserId AND iu.IsActive = 1
        ORDER BY i.Name, i.Id;
    END
    ELSE IF @ActionId = 3   -- the account in one institution
    BEGIN
        SELECT u.Id AS UserId, u.FirstName, ISNULL(u.LastName, N'') AS LastName, u.Email,
               CAST(CASE WHEN u.IsActive = 1 AND iu.IsActive = 1 AND i.IsActive = 1 AND i.ClosedOn IS NULL THEN 1 ELSE 0 END AS bit) AS IsActive,
               u.IsLocked, iu.PortalRole, iu.Id AS InstitutionUserId, iu.StaffId, i.Id AS InstitutionId, i.Name AS InstitutionName, i.InstitutionTypeId,
               t.Name AS InstitutionTypeName, d.Name AS DioceseName
        FROM Institution.InstitutionUser AS iu
        INNER JOIN dbo.UserDetails AS u ON u.Id = iu.UserId AND u.IsDeleted = 0 AND u.HasInstitutionPortalAccess = 1
        INNER JOIN dbo.Institution AS i ON i.Id = iu.InstitutionId AND i.IsDeleted = 0
        INNER JOIN dbo.InstitutionType AS t ON t.Id = i.InstitutionTypeId
        INNER JOIN dbo.Diocese AS d ON d.Id = i.DioceseId
        WHERE iu.UserId = @UserId AND iu.InstitutionId = @InstitutionId;
    END
    ELSE IF @ActionId = 4   -- record a sign-in
    BEGIN
        UPDATE Institution.InstitutionUser SET LastSignInAt = SYSUTCDATETIME() WHERE UserId = @UserId AND InstitutionId = @InstitutionId AND IsActive = 1;
        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE IF @ActionId = 5   -- change password
    BEGIN
        DECLARE @PasswordEncrypted varbinary(512);
        EXEC dbo.usp_Password_Encrypt @Password = @GivenNew, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        UPDATE u
        SET PasswordEncrypted = @PasswordEncrypted, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        FROM dbo.UserDetails AS u
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.HasInstitutionPortalAccess = 1
          AND dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenCurrent) = 1;

        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE IF @ActionId = 6   -- the CFR launch account
    BEGIN
        SELECT MAX(u.Id) AS UserId
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email AND u.IsDeleted = 0 AND u.HasInstitutionPortalAccess = 1
          AND EXISTS (SELECT 1
                      FROM Institution.InstitutionUser AS iu
                      INNER JOIN dbo.Institution AS i ON i.Id = iu.InstitutionId AND i.IsDeleted = 0 AND i.IsActive = 1 AND i.ClosedOn IS NULL
                      WHERE iu.UserId = u.Id AND iu.IsActive = 1)
        HAVING COUNT(*) = 1;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
