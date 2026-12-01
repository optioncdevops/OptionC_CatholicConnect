-- Parish codes with a doubled hyphen (owner request 2026-12-01: "on the parish code why we are having two -- remove the one -").
-- Evidence on the development database (read only, 2026-12-01): 17,981 of the 18,375 rows of dbo.Parish carry a code of the form MIG--nnnn (for example MIG--17630);
-- they were all loaded in one batch (CreatedAt 2026-11-20 04:43:36.880, CreatedBy NULL). No script, procedure or application code builds the text, so it is data and the fix is a data
-- script. dbo.Diocese has no code with a doubled hyphen (0 of 189), so it is not touched.
-- What it does: every dbo.Parish.Code that holds two hyphens in a row gets one hyphen (MIG--17630 becomes MIG-17630; a run of three or more is reduced to one, in a loop).
--   A row is skipped, and listed in the output, when the new code would equal the code of another parish of the same diocese that is not deleted (UX_Parish_DioceseId_Code is unique per
--   diocese among the rows with IsDeleted = 0); the script never creates a duplicate. Deleted rows are changed without that check (the index does not cover them).
--   UpdatedBy and UpdatedAt are left as they are: this is a text clean-up of an identifier, not a user edit. No other table stores the parish code (the other tables refer to dbo.Parish.Id).
-- Safe to run more than once: a second run finds nothing to change (rows skipped for a conflict stay listed). One transaction. Run with sqlcmd -C -I -b -d optionccom_parish.
-- Preview first: Source/Tests/Database/ParishAcutis/code-cleanup/preview-609-parish-codes.sql.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Changed int = 0;
DECLARE @Pass int = 0;
DECLARE @Rows int = 1;

WHILE @Rows > 0 AND @Pass < 10
BEGIN
    SET @Pass += 1;

    UPDATE p
    SET p.Code = REPLACE(p.Code, N'--', N'-')
    FROM dbo.Parish AS p
    WHERE p.Code LIKE N'%[-][-]%'
      AND (p.IsDeleted = 1
           OR NOT EXISTS (SELECT 1 FROM dbo.Parish AS other
                          WHERE other.Id <> p.Id AND other.DioceseId = p.DioceseId AND other.IsDeleted = 0
                            AND other.Code = REPLACE(p.Code, N'--', N'-')))
      -- two rows of one diocese that would become the same code in this pass: only the lowest id is changed
      AND (p.IsDeleted = 1
           OR NOT EXISTS (SELECT 1 FROM dbo.Parish AS twin
                          WHERE twin.Id < p.Id AND twin.DioceseId = p.DioceseId AND twin.IsDeleted = 0
                            AND twin.Code LIKE N'%[-][-]%'
                            AND REPLACE(twin.Code, N'--', N'-') = REPLACE(p.Code, N'--', N'-')));

    SET @Rows = @@ROWCOUNT;
    SET @Changed += @Rows;
END;

PRINT CONCAT(N'Parish codes changed: ', @Changed);

DECLARE @Left int = (SELECT COUNT(*) FROM dbo.Parish WHERE Code LIKE N'%[-][-]%');
PRINT CONCAT(N'Parish codes still holding two hyphens (skipped because the new code is already used in the diocese): ', @Left);

IF @Left > 0
    SELECT p.Id, p.DioceseId, p.Code AS CurrentCode, REPLACE(p.Code, N'--', N'-') AS WouldBecome
    FROM dbo.Parish AS p
    WHERE p.Code LIKE N'%[-][-]%'
    ORDER BY p.DioceseId, p.Id;

COMMIT TRANSACTION;
GO
