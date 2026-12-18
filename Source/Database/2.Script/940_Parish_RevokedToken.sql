-- =============================================================================================================
-- Script      : 940_Parish_RevokedToken.sql (was 930 until the merge of dev on 2026-12-17; a database that ran it as 930 needs nothing)
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Sign Out on the server (QA DEF-001): a signed-out access token stayed valid until it expired. This script adds the deny list the Parish API checks on every request.
-- Objects     : Parish.RevokedToken (Jti PK, ExpiresAtUtc, RevokedAtUtc): the id (jti claim) of a token that was signed out. A row is only needed until the token would have
--               expired anyway, so every revoke also deletes the rows whose ExpiresAtUtc has passed. No personal data: a random token id and two times.
--               Parish.usp_RevokedToken_Manage, selected by @ActionId (DefaultNumber One, Two), no gap:
--                 1 revoke  stores the jti once and removes the expired rows. Returns Result 1.
--                 2 check   returns IsRevoked: 1 when the jti is on the list, 0 when not.
-- Indexes     : PK_RevokedToken (the check, a seek on every request), IX_RevokedToken_ExpiresAtUtc (the clean-up).
-- Deploy      : run BEFORE the Parish API that checks the list is deployed; without the procedure that API refuses every signed-in request.
-- Depends on  : 001_dbo_Schemas.sql
-- Re-runnable : yes (the table and index are created once, CREATE OR ALTER replaces the procedure). Run with sqlcmd -C -I -b.
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Parish.RevokedToken', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.RevokedToken
    (
        Jti          nvarchar(64) NOT NULL,
        ExpiresAtUtc datetime2(0) NOT NULL,
        RevokedAtUtc datetime2(0) NOT NULL CONSTRAINT DF_RevokedToken_RevokedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_RevokedToken PRIMARY KEY CLUSTERED (Jti)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.RevokedToken') AND name = N'IX_RevokedToken_ExpiresAtUtc')
    CREATE INDEX IX_RevokedToken_ExpiresAtUtc ON Parish.RevokedToken (ExpiresAtUtc);
GO

CREATE OR ALTER PROCEDURE Parish.usp_RevokedToken_Manage
    @ActionId     int,
    @Jti          nvarchar(64),
    @ExpiresAtUtc datetime2(0) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- revoke
    BEGIN
        DELETE FROM Parish.RevokedToken WHERE ExpiresAtUtc < SYSUTCDATETIME();

        INSERT INTO Parish.RevokedToken (Jti, ExpiresAtUtc)
        SELECT @Jti, ISNULL(@ExpiresAtUtc, DATEADD(DAY, 1, SYSUTCDATETIME()))
        WHERE NOT EXISTS (SELECT 1 FROM Parish.RevokedToken WITH (UPDLOCK, HOLDLOCK) WHERE Jti = @Jti);

        SELECT CAST(1 AS int) AS Result;
    END
    ELSE IF @ActionId = 2   -- check
    BEGIN
        SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.RevokedToken WHERE Jti = @Jti) THEN 1 ELSE 0 END AS int) AS IsRevoked;
    END
    ELSE
        THROW 50001, N'Unknown @ActionId.', 1;
END;
GO
