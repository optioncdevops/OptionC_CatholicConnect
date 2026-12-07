-- The logo upload of the Diocese portal's Add/Edit Parish form (owner request 2026-12-02): the diocese sets, replaces or removes the logo of one of its parishes.
-- The logo is the one logo of the parish, dbo.Parish.LogoFileName, also written by the Parish portal's Parish Profile (script 615) and the Parish Acutis Parish form; the file is
-- kept in Parishes/Logos under the Diocese/Parish shared file folder (a server-chosen GUID name). The image travels by its own calls after the parish is saved, as the photo and
-- signature of the Priests form do (script 085), so Diocese.usp_Parish_Manage is not changed.
-- Diocese.usp_ParishLogo_Manage: @ActionId, in ascending order with no gaps; every action is limited to a live parish (not a mission parish) of @DioceseId (the signed-in user's,
-- from the token):
--   1 = get file name (DefaultNumber.One)  one row LogoFileName (NULL when the parish has none); no row when the parish is not found
--   2 = set (Two)                          one row Result / PreviousFileName: Result 1 with the file the API removes after the replacement (NULL when there was none), or 0 not found
--   3 = clear (Three)                      the same: Result 1 with the removed file, or 0 not found
-- The audit columns are stamped from @UpdatedBy.
-- Depends on: 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: PK_Parish (every action reads or updates one row by primary key). Plan check: not needed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Diocese.usp_ParishLogo_Manage
    @ActionId  int,
    @DioceseId int,
    @Id        int,
    @FileName  nvarchar(255) = NULL,
    @UpdatedBy int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Previous nvarchar(255), @Rows int;

    IF @ActionId = 1
    BEGIN
        SELECT p.LogoFileName
        FROM dbo.Parish AS p
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 2 OR @ActionId = 3
    BEGIN
        UPDATE p
        SET @Previous = p.LogoFileName,
            p.LogoFileName = CASE WHEN @ActionId = 2 THEN @FileName ELSE NULL END,
            p.UpdatedBy = @UpdatedBy,
            p.UpdatedAt = SYSUTCDATETIME()
        FROM dbo.Parish AS p
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.MainParishId IS NULL AND p.IsDeleted = 0;
        SET @Rows = @@ROWCOUNT;

        SELECT @Rows AS Result, CASE WHEN @Rows = 0 THEN NULL ELSE @Previous END AS PreviousFileName;
        RETURN;
    END;

    THROW 50001, N'Diocese.usp_ParishLogo_Manage: unknown @ActionId.', 1;
END
GO
