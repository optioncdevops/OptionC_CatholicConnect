-- =============================================================================================================
-- Script      : 725_Institution_Invitation_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN2 (Doc/Migration/Institution/README.md decisions IN8, IN10, IN19, section 6): Institution.usp_Invitation_Manage, the account and
--               the access of a staff member of an institution. Phase IN2 uses it for the institution's first Admin: right after dbo.usp_Institution_Manage action 1
--               commits an institution with an Admin (the staff row with IsPortalAdmin = 1 and no account, script 699 / 726), the DPCommon InstitutionService of the
--               Diocese, Parish or Congregation API calls it with the new institution id (from the insert, never from the request). Phase IN3 (Can Sign In on a staff
--               row) calls it with @StaffId.
--               In one transaction:
--                 1. the account: an e-mail that already has a live dbo.UserDetails row keeps that account and gets HasInstitutionPortalAccess = 1 (IN19: never a
--                    second account; its password is not touched and no token is made); otherwise a new account is inserted (no diocese, no parish, PrimaryRoleId 7
--                    Staff, HasInstitutionPortalAccess 1, the random password @Password that nobody knows, encrypted with dbo.usp_Password_Encrypt) with the names
--                    and e-mail of the staff row;
--                 2. Institution.InstitutionUser: the row of the account in the institution is inserted, or reactivated (IsActive 1, the role and the staff row of
--                    this invitation) when it exists (an Admin invited again after a reopen, IN21);
--                 3. dbo.InstitutionStaff.AccountUserId = the account;
--                 4. a new account only: the invitation token (@TokenHash, valid @ExpiryMinutes) in Institution.PasswordReset, consumed by the Set Password page
--                    (Institution.usp_PasswordReset_Manage action 2).
--               The role is 1 Institution Admin for a staff row with IsPortalAdmin = 1, else 2 Staff.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = invite (One)    @InstitutionId with @StaffId NULL: the earliest current staff row with IsPortalAdmin = 1; with @StaffId: that staff row of the institution. The row must
--                       be live, current (DateTo NULL), have an e-mail and no account yet, in an institution that is live, active and open. One row: UserId, StaffId,
--                       FirstName, Email, InstitutionName, IsNewAccount (1 = a set-password token was stored; 0 = an existing account got the access). No row: nothing to
--                       invite (no Admin, no e-mail, already invited, closed or deleted institution).
--   2 = revoke (Two)    owner side: @InstitutionId with @StaffId NULL: every current staff row with IsPortalAdmin = 1 that has an account; with @StaffId: that staff row of
--                       the institution (current or not) when it has an account. In one transaction: the Institution.InstitutionUser row of each account in this institution
--                       IsActive = 0, every unused Institution.PasswordReset row of each account marked used (UsedAt), dbo.InstitutionStaff.AccountUserId = NULL, and
--                       dbo.UserDetails.HasInstitutionPortalAccess = 0 on each account left with no active Institution.InstitutionUser row. The account itself is kept
--                       (IN19: it may be a staff account of another portal). One row Result: the number of staff rows revoked (> 0); 0 = no live institution the caller
--                       reads; -3 = the caller does not own it; -12 = nothing to revoke (no such row, or it has no account).
--   3 = replace the Admin (Three) owner side: @InstitutionId and the new Admin (@AdminFirstName, @AdminLastName, @AdminEmail). In one transaction: the access of every
--                       current Admin row is revoked as in action 2, every current Admin row is ended (DateTo = today, IsActive = 0), and a new current staff row with
--                       IsPortalAdmin = 1 is inserted (the job role of the earliest current Admin row, else the first live leadership role (RoleCategoryId 1) as in 726
--                       action 1). The API then runs action 1 for the institution, which invites that row. One row Result: the new staff id (> 0); 0 and -3 as action 2;
--                       -9 = the institution is closed or inactive; -10 = a name or the e-mail is missing; -13 = the person already holds that job role there
--                       (UX_InstitutionStaff_Current).
--               Owner scope of actions 2 and 3: the same caller parameters (@DioceseId, @ParishId, @CongregationId, @ProvinceId, @HouseId, from the token) and the same
--               read and write rule as dbo.usp_Institution_Manage v3 (726) actions 2, 3, 8 and 9, checked inside this procedure so the check and the write are one call.
--   Any other @ActionId: THROW 50001.
-- Indexes     : PK_Institution, IX_InstitutionStaff_List (InstitutionId ...), PK_InstitutionStaff, UX_UserDetails_Email, UX_InstitutionUser_UserId_InstitutionId,
--               IX_PasswordReset_UserId_CreatedAt (actions 2 and 3: the unused tokens of an account), the scope indexes of 726 (dbo.Parish, dbo.InstitutionParish,
--               Congregation.fn_PortalScope).
--               A unique violation (two invitations of the same e-mail at the same moment) is rethrown and logged by the API; the institution itself is already saved.
-- Depends on  : 117_dbo_PasswordEncryption_Passphrase.sql, 622 (dbo.InstitutionStaff), 718, 717.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-01, NOT applied (no database in the session).
-- Changes to this unapplied script (security review, IN2):
--   - New action 2 (revoke the access of the portal Admin or of a staff row) and action 3 (replace the Admin), both owner side with the scope rule of 726, so an
--     owner can take the access back (finding: an adopted account kept the Institution portal for ever). New parameters @DioceseId, @ParishId, @CongregationId,
--     @ProvinceId, @HouseId (caller scope), @AdminFirstName, @AdminLastName, @AdminEmail (action 3) and @UpdatedBy; action 1 is unchanged.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_Invitation_Manage
    @ActionId       int,
    @InstitutionId  int,
    @StaffId        int           = NULL,
    @Password       nvarchar(40)  = NULL,
    @TokenHash      char(64)      = NULL,
    @ExpiryMinutes  int           = 10080,
    @CreatedBy      int           = NULL,
    @DioceseId      int           = NULL,
    @ParishId       int           = NULL,
    @CongregationId int           = NULL,
    @ProvinceId     int           = NULL,
    @HouseId        int           = NULL,
    @AdminFirstName nvarchar(100) = NULL,
    @AdminLastName  nvarchar(100) = NULL,
    @AdminEmail     nvarchar(255) = NULL,
    @UpdatedBy      int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 3
        THROW 50001, N'Unknown ActionId.', 1;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    IF @ActionId IN (2, 3)  -- revoke / replace the Admin (owner side)
    BEGIN
        -- The portal of the caller (from the token) and the read and write rule of dbo.usp_Institution_Manage v3 (726).
        DECLARE @Caller tinyint = CASE WHEN @CongregationId > 0 THEN 3 WHEN @ParishId > 0 THEN 2 ELSE 1 END;
        DECLARE @Parishes TABLE (Id int NOT NULL PRIMARY KEY);
        DECLARE @Presences TABLE (Id int NOT NULL PRIMARY KEY);
        DECLARE @RowOwned bit, @RowOpen bit, @Today date = CAST(@Now AS date), @Result int, @AdminJobRoleId int;
        DECLARE @Revoke TABLE (StaffId int NOT NULL PRIMARY KEY, UserId int NOT NULL);

        IF @Caller = 2
            INSERT INTO @Parishes (Id)
            SELECT Id FROM dbo.Parish WHERE DioceseId = @DioceseId AND IsDeleted = 0 AND (Id = @ParishId OR MainParishId = @ParishId);
        ELSE IF @Caller = 3
            INSERT INTO @Presences (Id)
            SELECT s.PresenceId FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s;

        SELECT @RowOwned = CASE WHEN (@Caller = 1 AND i.SponsorKind IN (1, 4))
                                  OR (@Caller = 2 AND i.SponsorKind = 2 AND EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId))
                                  OR @Caller = 3 THEN 1 ELSE 0 END,
               @RowOpen = CASE WHEN i.IsActive = 1 AND i.ClosedOn IS NULL THEN 1 ELSE 0 END
        FROM dbo.Institution AS i
        WHERE i.Id = @InstitutionId AND i.IsDeleted = 0
          AND (   (@Caller = 1 AND i.DioceseId = @DioceseId)
               OR (@Caller = 2 AND i.DioceseId = @DioceseId
                   AND (EXISTS (SELECT 1 FROM @Parishes AS x WHERE x.Id = i.SponsorParishId OR x.Id = i.LocatedInParishId)
                        OR EXISTS (SELECT 1 FROM dbo.InstitutionParish AS ip INNER JOIN @Parishes AS x ON x.Id = ip.ParishId
                                   WHERE ip.InstitutionId = i.Id AND ip.IsDeleted = 0 AND ip.EndedOn IS NULL)))
               OR (@Caller = 3 AND i.SponsorKind = 3 AND EXISTS (SELECT 1 FROM @Presences AS x WHERE x.Id = i.SponsorPresenceId)));

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @RowOwned = 0
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @ActionId = 3
        BEGIN
            IF @RowOpen = 0
            BEGIN
                SELECT -9 AS Result;
                RETURN;
            END

            IF NULLIF(LTRIM(RTRIM(@AdminFirstName)), N'') IS NULL OR NULLIF(LTRIM(RTRIM(@AdminLastName)), N'') IS NULL OR NULLIF(LTRIM(RTRIM(@AdminEmail)), N'') IS NULL
            BEGIN
                SELECT -10 AS Result;
                RETURN;
            END

            -- The new Admin takes the job role of the Admin replaced, else the first live leadership role (as 726 action 1).
            SELECT TOP (1) @AdminJobRoleId = s.JobRoleId
            FROM dbo.InstitutionStaff AS s
            INNER JOIN Institution.JobRole AS r ON r.Id = s.JobRoleId AND r.IsDeleted = 0
            WHERE s.InstitutionId = @InstitutionId AND s.IsDeleted = 0 AND s.DateTo IS NULL AND s.IsPortalAdmin = 1
            ORDER BY s.DateFrom, s.Id;

            IF @AdminJobRoleId IS NULL
                SELECT TOP (1) @AdminJobRoleId = r.Id
                FROM Institution.JobRole AS r
                WHERE r.InstitutionId = @InstitutionId AND r.IsDeleted = 0
                ORDER BY CASE WHEN r.RoleCategoryId = 1 THEN 0 ELSE 1 END, r.DisplayOrder, r.Id;

            IF @AdminJobRoleId IS NULL
                THROW 50002, N'The institution has no job role.', 1;
        END

        -- The staff rows whose access goes: action 2 the current Admins or the staff row given; action 3 the current Admins. Only rows with an account.
        INSERT INTO @Revoke (StaffId, UserId)
        SELECT s.Id, s.AccountUserId
        FROM dbo.InstitutionStaff AS s
        WHERE s.InstitutionId = @InstitutionId AND s.IsDeleted = 0 AND s.AccountUserId IS NOT NULL
          AND (   ((@ActionId = 3 OR @StaffId IS NULL) AND s.IsPortalAdmin = 1 AND s.DateTo IS NULL)
               OR (@ActionId = 2 AND s.Id = @StaffId));

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM @Revoke)
        BEGIN
            SELECT -12 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Institution.InstitutionUser
            SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = @Now
            WHERE InstitutionId = @InstitutionId AND IsActive = 1 AND UserId IN (SELECT UserId FROM @Revoke);

            UPDATE Institution.PasswordReset
            SET UsedAt = @Now
            WHERE UsedAt IS NULL AND UserId IN (SELECT UserId FROM @Revoke);

            UPDATE dbo.InstitutionStaff
            SET AccountUserId = NULL, UpdatedBy = @UpdatedBy, UpdatedAt = @Now
            WHERE Id IN (SELECT StaffId FROM @Revoke);

            -- An account with no active login left loses the portal flag (the sign-in, 722, checks the live link as well).
            UPDATE u
            SET u.HasInstitutionPortalAccess = 0, u.UpdatedBy = @UpdatedBy, u.UpdatedAt = @Now
            FROM dbo.UserDetails AS u
            WHERE u.Id IN (SELECT UserId FROM @Revoke) AND u.HasInstitutionPortalAccess = 1
              AND NOT EXISTS (SELECT 1 FROM Institution.InstitutionUser AS iu WHERE iu.UserId = u.Id AND iu.IsActive = 1);

            IF @ActionId = 3
            BEGIN
                UPDATE dbo.InstitutionStaff
                SET DateTo = CASE WHEN @Today < DateFrom THEN DateFrom ELSE @Today END, IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = @Now
                WHERE InstitutionId = @InstitutionId AND IsDeleted = 0 AND DateTo IS NULL AND IsPortalAdmin = 1;

                INSERT INTO dbo.InstitutionStaff (InstitutionId, FirstName, LastName, Email, JobRoleId, DateFrom, IsPortalAdmin, CreatedBy)
                VALUES (@InstitutionId, LTRIM(RTRIM(@AdminFirstName)), LTRIM(RTRIM(@AdminLastName)), LTRIM(RTRIM(@AdminEmail)), @AdminJobRoleId, @Today, 1, @UpdatedBy);

                SET @Result = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
                SELECT @Result = COUNT(1) FROM @Revoke;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF @ActionId = 3 AND ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -13 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH

        SELECT @Result AS Result;
        RETURN;
    END

    -- 1 = invite
    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;

    DECLARE @RowStaffId int, @FirstName nvarchar(100), @LastName nvarchar(100), @Email nvarchar(255), @Role tinyint, @InstitutionName nvarchar(200);

    SELECT TOP (1) @RowStaffId = s.Id, @FirstName = LTRIM(RTRIM(s.FirstName)), @LastName = LTRIM(RTRIM(s.LastName)), @Email = LTRIM(RTRIM(s.Email)),
                   @Role = CASE WHEN s.IsPortalAdmin = 1 THEN 1 ELSE 2 END, @InstitutionName = i.Name
    FROM dbo.InstitutionStaff AS s
    INNER JOIN dbo.Institution AS i ON i.Id = s.InstitutionId AND i.IsDeleted = 0 AND i.IsActive = 1 AND i.ClosedOn IS NULL
    WHERE s.InstitutionId = @InstitutionId AND s.IsDeleted = 0 AND s.DateTo IS NULL AND s.AccountUserId IS NULL
      AND NULLIF(LTRIM(RTRIM(s.Email)), N'') IS NOT NULL
      AND ((@StaffId IS NULL AND s.IsPortalAdmin = 1) OR s.Id = @StaffId)
    ORDER BY s.DateFrom, s.Id;

    IF @RowStaffId IS NULL
    BEGIN
        SELECT CAST(NULL AS int) AS UserId, CAST(NULL AS int) AS StaffId, CAST(NULL AS nvarchar(100)) AS FirstName, CAST(NULL AS nvarchar(255)) AS Email,
               CAST(NULL AS nvarchar(200)) AS InstitutionName, CAST(NULL AS bit) AS IsNewAccount
        WHERE 1 = 0;
        RETURN;
    END;

    DECLARE @UserId int, @IsNew bit = 0, @PasswordEncrypted varbinary(512);
    SELECT @UserId = u.Id FROM dbo.UserDetails AS u WHERE u.Email = @Email AND u.IsDeleted = 0;

    IF @UserId IS NULL
    BEGIN
        SET @IsNew = 1;
        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @IsNew = 1
        BEGIN
            INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, HasInstitutionPortalAccess, CreatedBy)
            VALUES (NULL, NULL, @Email, @PasswordEncrypted, ISNULL(@FirstName, N''), @LastName, 7, 1, 1, @CreatedBy);
            SET @UserId = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
            UPDATE dbo.UserDetails
            SET HasInstitutionPortalAccess = 1, UpdatedBy = @CreatedBy, UpdatedAt = @Now
            WHERE Id = @UserId AND HasInstitutionPortalAccess = 0;

        IF EXISTS (SELECT 1 FROM Institution.InstitutionUser WHERE UserId = @UserId AND InstitutionId = @InstitutionId)
            UPDATE Institution.InstitutionUser
            SET IsActive = 1, PortalRole = @Role, StaffId = @RowStaffId, UpdatedBy = @CreatedBy, UpdatedAt = @Now
            WHERE UserId = @UserId AND InstitutionId = @InstitutionId;
        ELSE
            INSERT INTO Institution.InstitutionUser (UserId, InstitutionId, StaffId, PortalRole, IsActive, CreatedBy)
            VALUES (@UserId, @InstitutionId, @RowStaffId, @Role, 1, @CreatedBy);

        UPDATE dbo.InstitutionStaff
        SET AccountUserId = @UserId, UpdatedBy = @CreatedBy, UpdatedAt = @Now
        WHERE Id = @RowStaffId;

        IF @IsNew = 1 AND @TokenHash IS NOT NULL
            INSERT INTO Institution.PasswordReset (UserId, TokenHash, ExpiresAt) VALUES (@UserId, @TokenHash, DATEADD(MINUTE, @ExpiryMinutes, @Now));

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH

    SELECT @UserId AS UserId, @RowStaffId AS StaffId, ISNULL(@FirstName, N'') AS FirstName, @Email AS Email, @InstitutionName AS InstitutionName, @IsNew AS IsNewAccount;
END
GO
