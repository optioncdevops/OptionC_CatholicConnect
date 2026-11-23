-- ED (Event + Donor): the hand-over of a person from one app to the other after a CFR launch. CFR has ONE product (one launch URL) for both apps. The app that
-- receives the launch proves the person with CFR (the one-time code is consumed there) and, when the person signed in to the OTHER app last (043), stores a
-- short-lived, single-use transfer here and sends the browser to the other app with only the transfer token. The other app redeems it and signs the person in.
-- The token is a random value made in SQL Server (CRYPT_GEN_RANDOM, 64 hexadecimal characters); it is valid for 2 minutes and works once.
--
-- Objects:
--   dbo.CfrLaunchTransfer (TransferToken char(64) primary key, Email nvarchar(255), CfrUserId uniqueidentifier, CfrLaunchToken nvarchar(2000),
--       CfrProductId uniqueidentifier, ExpiresAt datetime2(0)), index IX_CfrLaunchTransfer_ExpiresAt for the clean-up.
--   dbo.usp_CfrLaunchTransfer_Manage(@ActionId, @Email, @CfrUserId, @CfrLaunchToken, @CfrProductId, @TransferToken), @ActionId in ascending order with no gap:
--       1 = create (DefaultNumber.One): deletes the expired rows, stores the row and returns one row, TransferToken.
--       2 = redeem (DefaultNumber.Two): deletes the row of @TransferToken in one statement and returns it (Email, CfrUserId, CfrLaunchToken, CfrProductId) only when
--           it has not expired; no row when the token is unknown, used or expired (an expired row is removed by the next create).
--       Any other @ActionId is raised with THROW 50001.
-- No personal data stays: a row lives at most 2 minutes and is deleted when redeemed or by the next create.
-- Indexes relied on: the primary key (a seek by TransferToken) and IX_CfrLaunchTransfer_ExpiresAt (the clean-up). No list, no paging.
-- Plan check: both actions are a seek on the primary key; the clean-up is a range seek on IX_CfrLaunchTransfer_ExpiresAt over a table that holds at most the
-- transfers of the last 2 minutes.
-- Depends on: nothing (no foreign key to dbo.UserDetails: the e-mail is the proven value). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.
-- Run ONLY against optionccom_ed. No secrets.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.CfrLaunchTransfer', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CfrLaunchTransfer
    (
        TransferToken  char(64)         NOT NULL,
        Email          nvarchar(255)    NOT NULL,
        CfrUserId      uniqueidentifier NOT NULL,
        CfrLaunchToken nvarchar(2000)   NOT NULL,
        CfrProductId   uniqueidentifier NOT NULL,
        ExpiresAt      datetime2(0)     NOT NULL,
        CONSTRAINT PK_CfrLaunchTransfer PRIMARY KEY CLUSTERED (TransferToken)
    );
    CREATE INDEX IX_CfrLaunchTransfer_ExpiresAt ON dbo.CfrLaunchTransfer (ExpiresAt);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CfrLaunchTransfer_Manage
    @ActionId       int,
    @Email          nvarchar(255)    = NULL,
    @CfrUserId      uniqueidentifier = NULL,
    @CfrLaunchToken nvarchar(2000)   = NULL,
    @CfrProductId   uniqueidentifier = NULL,
    @TransferToken  char(64)         = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Now datetime2(0) = SYSUTCDATETIME();

    IF @ActionId = 1
    BEGIN
        DELETE FROM dbo.CfrLaunchTransfer WHERE ExpiresAt < @Now;

        DECLARE @NewToken char(64) = LOWER(CONVERT(char(64), CRYPT_GEN_RANDOM(32), 2));

        INSERT INTO dbo.CfrLaunchTransfer (TransferToken, Email, CfrUserId, CfrLaunchToken, CfrProductId, ExpiresAt)
        VALUES (@NewToken, @Email, @CfrUserId, @CfrLaunchToken, @CfrProductId, DATEADD(MINUTE, 2, @Now));

        SELECT @NewToken AS TransferToken;
    END
    ELSE IF @ActionId = 2
    BEGIN
        DELETE FROM dbo.CfrLaunchTransfer
        OUTPUT deleted.Email, deleted.CfrUserId, deleted.CfrLaunchToken, deleted.CfrProductId
        WHERE TransferToken = @TransferToken AND ExpiresAt >= @Now;
    END
    ELSE
        THROW 50001, N'Unknown @ActionId for dbo.usp_CfrLaunchTransfer_Manage.', 1;
END
GO
