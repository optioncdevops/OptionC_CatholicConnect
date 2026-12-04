-- One signature per sign-in account (owner decision 2026-12-02): the signature image of a diocese or parish user, printed wherever that user signs a certificate
-- (today the pastor line of the sacrament certificates, script 695). Members (primary role 10) never have one.
-- 1. dbo.UserDetails.SignatureFileName: the stored file name (a GUID plus the extension, chosen by the server) under the Diocese/Parish shared file folder
--    (ApplicationFilePath:Doc_BasePath of Diocese and Parish, decision P28), relative folder Users/Signatures. It replaces Diocese.Person.SignatureFileName
--    (script 082, the pastor signature of the Diocese Priests form): the stored names are copied here and the old column is cleared (kept, no longer read or written:
--    Diocese.usp_PersonFile_Manage reads and writes this column since script 692). The files move from Priests/Signatures to Users/Signatures with
--    scripts/migrate-logo-signature-files.ps1 (run once per environment, after this script).
-- 2. dbo.usp_UserSignature_Manage (dbo: used by the Diocese and Parish APIs through the shared DPCommon library): @ActionId, in ascending order with no gaps.
--    Every action reads or writes one live account (IsDeleted = 0) whose primary role is not Member (10), limited by the scope the API passes from the token:
--      @ParishId given          the account belongs to that parish (the Parish Staff form)
--      else @DioceseId given    the account belongs to that diocese (DioceseId = @DioceseId, with or without a parish: the Diocese Staff form, whose staff may be
--                               posted to a parish of the diocese)
--      neither                  the account @UserId itself (My Profile: the API passes the signed-in user's id from the token, never a request value)
--   1 = get file name (DefaultNumber.One)   one row SignatureFileName (NULL when the account has none); no row when the account is not found in the scope
--   2 = set (Two)                           one row Result / PreviousFileName: Result 1 with the file the API removes after the replacement (NULL when there was none), or 0 not found
--   3 = clear (Three)                       the same: Result 1 with the removed file, or 0 not found
-- The audit columns are stamped from @UpdatedBy.
-- Depends on: 005_dbo_UserDetails.sql, 082_Diocese_Person.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: PK_UserDetails (every action reads or updates one row by primary key). Plan check: not needed.

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'dbo.UserDetails', N'SignatureFileName') IS NULL
    ALTER TABLE dbo.UserDetails ADD SignatureFileName nvarchar(260) NULL;
GO

-- The pastor signatures of the Diocese Priests form move to the account (only where the account has none yet), then the old column is cleared so a re-run
-- never brings back a signature removed later.
IF COL_LENGTH(N'Diocese.Person', N'SignatureFileName') IS NOT NULL
BEGIN
    UPDATE u
    SET u.SignatureFileName = pe.SignatureFileName
    FROM dbo.UserDetails AS u
         INNER JOIN Diocese.Person AS pe ON pe.UserId = u.Id
    WHERE pe.SignatureFileName IS NOT NULL AND u.SignatureFileName IS NULL;

    UPDATE Diocese.Person SET SignatureFileName = NULL WHERE SignatureFileName IS NOT NULL;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_UserSignature_Manage
    @ActionId  int,
    @UserId    int,
    @DioceseId int           = NULL,
    @ParishId  int           = NULL,
    @FileName  nvarchar(260) = NULL,
    @UpdatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Previous nvarchar(260), @Rows int;

    IF @ActionId = 1
    BEGIN
        SELECT u.SignatureFileName
        FROM dbo.UserDetails AS u
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.PrimaryRoleId <> 10
          AND ((@ParishId IS NOT NULL AND u.ParishId = @ParishId)
            OR (@ParishId IS NULL AND @DioceseId IS NOT NULL AND u.DioceseId = @DioceseId)
            OR (@ParishId IS NULL AND @DioceseId IS NULL));
        RETURN;
    END

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        UPDATE u
        SET @Previous = u.SignatureFileName,
            u.SignatureFileName = CASE WHEN @ActionId = 2 THEN @FileName ELSE NULL END,
            u.UpdatedBy = @UpdatedBy,
            u.UpdatedAt = SYSUTCDATETIME()
        FROM dbo.UserDetails AS u
        WHERE u.Id = @UserId AND u.IsDeleted = 0 AND u.PrimaryRoleId <> 10
          AND ((@ParishId IS NOT NULL AND u.ParishId = @ParishId)
            OR (@ParishId IS NULL AND @DioceseId IS NOT NULL AND u.DioceseId = @DioceseId)
            OR (@ParishId IS NULL AND @DioceseId IS NULL));
        SET @Rows = @@ROWCOUNT;

        SELECT @Rows AS Result, CASE WHEN @Rows = 0 THEN NULL ELSE @Previous END AS PreviousFileName;
        RETURN;
    END;

    THROW 50001, N'dbo.usp_UserSignature_Manage: unknown @ActionId.', 1;
END
GO
