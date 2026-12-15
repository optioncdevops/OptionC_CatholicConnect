-- dbo.usp_LoginTransfer_Manage v2: "Sign In As" for every user of a diocese or a parish (owner request 2026-12-14: auto-login from the Acutis portal for all the users of
-- the diocese and the parish, not only the administrator). The Diocese Users and Parish Users pages of the Acutis portal get a Sign In row action; this script adds the two
-- create actions they call. Script 076 made the table and ActionIds 1 to 3, which are re-created here UNCHANGED. The consume side (ActionId 3, the Diocese and Parish APIs)
-- already signs in whatever account the transfer names and re-checks it there (deleted, inactive, locked, no portal access), so it needs no change.
--   dbo.LoginTransfer is unchanged: TargetUserId is now the administrator (ActionId 1, 2) or the chosen user (ActionId 4, 5); CreatedBy stays the Acutis user, so every row is
--                       still the audit trail of who signed in as whom and when.
-- @ActionId, in ascending order with no gaps:
--   1 = create for a diocese (DefaultNumber.One)        unchanged (script 076): @TargetId = dbo.Diocese.Id, the administrator of the diocese. StatusCode 0 created, 1 no such
--                       diocese, 2 closed, 3 no administrator account, 4 the administrator cannot sign in.
--   2 = create for a parish (DefaultNumber.Two)         unchanged (script 076): @TargetId = a main dbo.Parish.Id, the administrator of the parish. StatusCode 0, 1, 3, 4.
--   3 = consume (DefaultNumber.Three)                   unchanged (script 076): @TransferId, @TargetPortal; one UPDATE ... OUTPUT, single use; TargetUserId or no row.
--   4 = create for a diocese user (DefaultNumber.Four)  NEW: @TargetId = dbo.Diocese.Id, @TargetUserId = dbo.UserDetails.Id, @CreatedBy, @ExpiryMinutes. One row: TransferId
--                       (NULL when refused), StatusCode: 0 created, 1 no such diocese (unknown or deleted), 2 the diocese is closed, 5 no such user in this diocese (the rows of
--                       the Diocese Users page: DioceseId = @TargetId, no ParishId, HasDiocesePortalAccess = 1, not deleted), 6 the user cannot sign in (inactive or locked).
--   5 = create for a parish user (DefaultNumber.Five)   NEW: @TargetId = a main dbo.Parish.Id (a mission parish has no users page), @TargetUserId, same answer. StatusCode 2 is
--                       not used (a parish has no closed flag); 1 no such parish, 5 no such user in this parish (the rows of the Parish Users page: ParishId = @TargetId, not
--                       deleted), 6 the user cannot sign in to the Parish portal (inactive, locked, or neither HasParishPortalAccess nor the administrator of the parish:
--                       the rule of Parish.usp_Authentication_Manage, script 906).
--   Any other @ActionId is raised with THROW 50001.
-- Depends on: 076 (dbo.LoginTransfer), 012 (HasDiocesePortalAccess), 053 (HasParishPortalAccess). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: PK_LoginTransfer (ActionId 3: one seek), PK_Diocese / PK_Parish and PK_UserDetails (ActionId 1, 2, 4 and 5: at most three seeks). No list, no paging.
-- Plan check (backend 0.28 item 8): every create is primary-key seeks only; the table grows by the number of sign-ins as (more now that any user can be chosen, still a few
-- per administrator a day). Test: Source/Tests/Database/ParishAcutis/user-sign-in-as/db-test-909-user-sign-in-as.sql.
CREATE OR ALTER PROCEDURE dbo.usp_LoginTransfer_Manage
    @ActionId      int,
    @TargetId      int              = NULL,
    @TransferId    uniqueidentifier = NULL,
    @TargetPortal  tinyint          = NULL,
    @CreatedBy     int              = NULL,
    @ExpiryMinutes int              = 2,
    @TargetUserId  int              = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Created TABLE (Id uniqueidentifier NOT NULL);
    DECLARE @AdminId int, @IsClosed bit, @Found bit = 0, @Status int = 0;

    IF @ActionId = 1        -- create for a diocese (unchanged, script 076)
    BEGIN
        SELECT @Found = 1, @AdminId = d.AdminUserId, @IsClosed = d.IsClosed
        FROM dbo.Diocese AS d
        WHERE d.Id = @TargetId AND d.IsDeleted = 0;

        IF @Found = 0
            SET @Status = 1;
        ELSE IF @IsClosed = 1
            SET @Status = 2;
        ELSE IF @AdminId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Id = @AdminId AND u.IsDeleted = 0)
            SET @Status = 3;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                            WHERE u.Id = @AdminId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1 AND u.DioceseId = @TargetId)
            SET @Status = 4;

        IF @Status = 0
            INSERT INTO dbo.LoginTransfer (TargetPortal, TargetUserId, CreatedBy, ExpiresAt)
            OUTPUT inserted.Id INTO @Created (Id)
            VALUES (2, @AdminId, @CreatedBy, DATEADD(MINUTE, @ExpiryMinutes, @Now));

        SELECT (SELECT TOP (1) Id FROM @Created) AS TransferId, @Status AS StatusCode;
    END
    ELSE IF @ActionId = 2   -- create for a parish (unchanged, script 076)
    BEGIN
        SELECT @Found = 1, @AdminId = p.AdminUserId
        FROM dbo.Parish AS p
        WHERE p.Id = @TargetId AND p.IsDeleted = 0 AND p.MainParishId IS NULL;

        IF @Found = 0
            SET @Status = 1;
        ELSE IF @AdminId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Id = @AdminId AND u.IsDeleted = 0)
            SET @Status = 3;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                            WHERE u.Id = @AdminId AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.ParishId = @TargetId)
            SET @Status = 4;

        IF @Status = 0
            INSERT INTO dbo.LoginTransfer (TargetPortal, TargetUserId, CreatedBy, ExpiresAt)
            OUTPUT inserted.Id INTO @Created (Id)
            VALUES (3, @AdminId, @CreatedBy, DATEADD(MINUTE, @ExpiryMinutes, @Now));

        SELECT (SELECT TOP (1) Id FROM @Created) AS TransferId, @Status AS StatusCode;
    END
    ELSE IF @ActionId = 3   -- consume (unchanged, script 076)
    BEGIN
        UPDATE dbo.LoginTransfer
        SET UsedAt = @Now
        OUTPUT inserted.TargetUserId AS TargetUserId
        WHERE Id = @TransferId AND TargetPortal = @TargetPortal AND UsedAt IS NULL AND ExpiresAt > @Now;
    END
    ELSE IF @ActionId = 4   -- create for a user of a diocese (the rows of the Diocese Users page)
    BEGIN
        SELECT @Found = 1, @IsClosed = d.IsClosed
        FROM dbo.Diocese AS d
        WHERE d.Id = @TargetId AND d.IsDeleted = 0;

        IF @Found = 0
            SET @Status = 1;
        ELSE IF @IsClosed = 1
            SET @Status = 2;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                            WHERE u.Id = @TargetUserId AND u.DioceseId = @TargetId AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0)
            SET @Status = 5;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                            WHERE u.Id = @TargetUserId AND u.IsActive = 1 AND u.IsLocked = 0)
            SET @Status = 6;

        IF @Status = 0
            INSERT INTO dbo.LoginTransfer (TargetPortal, TargetUserId, CreatedBy, ExpiresAt)
            OUTPUT inserted.Id INTO @Created (Id)
            VALUES (2, @TargetUserId, @CreatedBy, DATEADD(MINUTE, @ExpiryMinutes, @Now));

        SELECT (SELECT TOP (1) Id FROM @Created) AS TransferId, @Status AS StatusCode;
    END
    ELSE IF @ActionId = 5   -- create for a user of a parish (the rows of the Parish Users page)
    BEGIN
        SELECT @Found = 1, @AdminId = p.AdminUserId
        FROM dbo.Parish AS p
        WHERE p.Id = @TargetId AND p.IsDeleted = 0 AND p.MainParishId IS NULL;

        IF @Found = 0
            SET @Status = 1;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                            WHERE u.Id = @TargetUserId AND u.ParishId = @TargetId AND u.IsDeleted = 0)
            SET @Status = 5;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                            WHERE u.Id = @TargetUserId AND u.IsActive = 1 AND u.IsLocked = 0 AND (u.HasParishPortalAccess = 1 OR u.Id = @AdminId))
            SET @Status = 6;

        IF @Status = 0
            INSERT INTO dbo.LoginTransfer (TargetPortal, TargetUserId, CreatedBy, ExpiresAt)
            OUTPUT inserted.Id INTO @Created (Id)
            VALUES (3, @TargetUserId, @CreatedBy, DATEADD(MINUTE, @ExpiryMinutes, @Now));

        SELECT (SELECT TOP (1) Id FROM @Created) AS TransferId, @Status AS StatusCode;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
