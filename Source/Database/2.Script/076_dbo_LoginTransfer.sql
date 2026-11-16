-- dbo.LoginTransfer and dbo.usp_LoginTransfer_Manage: "Sign In As" - an Acutis administrator opens the Diocese or the Parish portal as the administrator of one diocese or parish
-- (Doc/Migration/ParishAcutis/MAPPING.md rows 3.5 and 4.5, decision D-A7; audit round 2, phase 9). Replaces the legacy acutis.LoginTransfer (a guid row with the target user, read
-- and DELETED by the portal: no audit trail, no expiry, no check of the target account). The object is common to the ParishAcutis API (creates) and the Diocese and Parish APIs
-- (consume), so it lives in dbo (backend rule 0.25).
--   dbo.LoginTransfer   Id uniqueidentifier (NEWID(): random, so the value is a one-time secret that cannot be guessed), TargetPortal tinyint (2 = Diocese portal, 3 = Parish portal),
--                       TargetUserId (FK to dbo.UserDetails: the administrator account that is signed in), CreatedBy (the id of the ParishAcutis.UserDetails row of the signed-in
--                       Acutis user, a plain audit column: the two tables are in different schemas), CreatedAt, ExpiresAt (created + 2 minutes), UsedAt (NULL = still usable).
--                       A row is never deleted: it is the audit trail of who signed in as whom and when. IX_LoginTransfer_TargetUserId serves the foreign key.
-- @ActionId, in ascending order with no gaps:
--   1 = create for a diocese (DefaultNumber.One)   @TargetId = dbo.Diocese.Id, @CreatedBy, @ExpiryMinutes. One row: TransferId (NULL when refused), StatusCode: 0 created, 1 no such
--                       diocese (unknown or deleted), 2 the diocese is closed, 3 the diocese has no administrator account, 4 the administrator account cannot sign in to the Diocese
--                       portal (deleted, inactive, locked, no portal access, or not of this diocese).
--   2 = create for a parish (DefaultNumber.Two)    @TargetId = dbo.Parish.Id of a main parish (a mission parish has no administrator), same answer. StatusCode 2 is not used (a
--                       parish has no closed flag); 1 no such parish, 3 no administrator account, 4 the administrator cannot sign in to the Parish portal (deleted, inactive, locked,
--                       or not of this parish).
--   3 = consume (DefaultNumber.Three)              @TransferId, @TargetPortal (the portal of the API that asks: a transfer made for the other portal is neither consumed nor burned).
--                       ONE UPDATE ... SET UsedAt = now ... OUTPUT: single use even under two concurrent calls. Rows: TargetUserId when the transfer exists, is for this portal,
--                       is unused and not expired; no row otherwise (the API answers 401 for every reason).
--   Any other @ActionId is raised with THROW 50001.
-- Depends on: 002 (dbo.UserDetails), 053 (HasParishPortalAccess). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: PK_LoginTransfer (ActionId 3: one seek), PK_Diocese / PK_Parish and PK_UserDetails (ActionId 1 and 2: three seeks). No list, no paging.
-- Plan check (backend 0.28 item 8): the table only grows by the number of sign-ins as, tens a year; see the phase 9 TEST.md, case DB-1.
IF OBJECT_ID(N'dbo.LoginTransfer', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LoginTransfer
    (
        Id           uniqueidentifier NOT NULL CONSTRAINT DF_LoginTransfer_Id DEFAULT (NEWID()),
        TargetPortal tinyint          NOT NULL,
        TargetUserId int              NOT NULL,
        CreatedBy    int              NOT NULL,
        CreatedAt    datetime2(3)     NOT NULL CONSTRAINT DF_LoginTransfer_CreatedAt DEFAULT (SYSUTCDATETIME()),
        ExpiresAt    datetime2(3)     NOT NULL,
        UsedAt       datetime2(3)     NULL,
        CONSTRAINT PK_LoginTransfer PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_LoginTransfer_UserDetails FOREIGN KEY (TargetUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_LoginTransfer_TargetPortal CHECK (TargetPortal IN (2, 3))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LoginTransfer_TargetUserId' AND object_id = OBJECT_ID(N'dbo.LoginTransfer'))
    CREATE INDEX IX_LoginTransfer_TargetUserId ON dbo.LoginTransfer (TargetUserId);
GO

CREATE OR ALTER PROCEDURE dbo.usp_LoginTransfer_Manage
    @ActionId      int,
    @TargetId      int              = NULL,
    @TransferId    uniqueidentifier = NULL,
    @TargetPortal  tinyint          = NULL,
    @CreatedBy     int              = NULL,
    @ExpiryMinutes int              = 2
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @Created TABLE (Id uniqueidentifier NOT NULL);
    DECLARE @AdminId int, @IsClosed bit, @Found bit = 0, @Status int = 0;

    IF @ActionId = 1        -- create for a diocese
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
    ELSE IF @ActionId = 2   -- create for a parish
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
    ELSE IF @ActionId = 3   -- consume
    BEGIN
        UPDATE dbo.LoginTransfer
        SET UsedAt = @Now
        OUTPUT inserted.TargetUserId AS TargetUserId
        WHERE Id = @TransferId AND TargetPortal = @TargetPortal AND UsedAt IS NULL AND ExpiresAt > @Now;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
