-- The photo and signature of a pastor (Doc/Migration/DiocesePortal/MAPPING.md row 3.2, phase 3), managed by Diocese.usp_PersonFile_Manage. Diocese.usp_Person_Manage (script 083) saves the
-- profile as JSON and leaves the two file names alone (an update with a NULL name keeps the stored one); the images travel by their own calls, as the logo and the digital signature do
-- in General Settings (script 077). Replaces the legacy multipart save that wrote the files to the public wwwroot with the client's file name and the full disk path in the row
-- (stored XSS): the database keeps only the server-chosen file name, the API keeps the file under ApplicationFilePath:Doc_BasePath.
-- Diocese.usp_PersonFile_Manage: @ActionId, in ascending order with no gaps; every action is limited to @DioceseId (the signed-in user's, from the token) and to a live person whose account
-- role is 4, 6, 11 or 12 (the pastors module):
--   1 = set photo (DefaultNumber.One)      one row Result / PreviousFileName: Result 1 with the file the API removes after the replacement (NULL when there was none), or 0 not found
--   2 = set signature (Two)                the same for the signature
--   3 = clear photo (Three)                the same: Result 1 with the removed file, or 0 not found
--   4 = clear signature (Four)             the same for the signature
--   5 = get names (Five)                   one row PhotoFileName / SignatureFileName (no row when the person is not found), for the image answers
-- @FileName is the stored file name (a GUID plus the extension, chosen by the server). The audit columns are stamped from @UpdatedBy.
-- Depends on: 082_Diocese_Person.sql, 083_Diocese_Person_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: PK_Person (the update by key), PK_UserDetails. Plan check: not needed; every action reads or updates one row by primary key.

CREATE OR ALTER PROCEDURE Diocese.usp_PersonFile_Manage
    @ActionId  int,
    @DioceseId int,
    @Id        int           = NULL,
    @FileName  nvarchar(260) = NULL,
    @UpdatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Previous nvarchar(260), @Rows int;

    IF @ActionId = 1 OR @ActionId = 3
    BEGIN
        UPDATE pe
        SET @Previous = pe.PhotoFileName, pe.PhotoFileName = CASE WHEN @ActionId = 1 THEN @FileName ELSE NULL END, pe.UpdatedBy = @UpdatedBy, pe.UpdatedAt = SYSUTCDATETIME()
        FROM Diocese.Person AS pe
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId
        WHERE pe.UserId = @Id AND pe.IsDeleted = 0 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (4, 6, 11, 12);
        SET @Rows = @@ROWCOUNT;

        SELECT @Rows AS Result, CASE WHEN @Rows = 0 THEN NULL ELSE @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 2 OR @ActionId = 4
    BEGIN
        UPDATE pe
        SET @Previous = pe.SignatureFileName, pe.SignatureFileName = CASE WHEN @ActionId = 2 THEN @FileName ELSE NULL END, pe.UpdatedBy = @UpdatedBy, pe.UpdatedAt = SYSUTCDATETIME()
        FROM Diocese.Person AS pe
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId
        WHERE pe.UserId = @Id AND pe.IsDeleted = 0 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (4, 6, 11, 12);
        SET @Rows = @@ROWCOUNT;

        SELECT @Rows AS Result, CASE WHEN @Rows = 0 THEN NULL ELSE @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 5
    BEGIN
        SELECT pe.PhotoFileName, pe.SignatureFileName
        FROM Diocese.Person AS pe
        INNER JOIN dbo.UserDetails AS u ON u.Id = pe.UserId
        WHERE pe.UserId = @Id AND pe.IsDeleted = 0 AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (4, 6, 11, 12);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
