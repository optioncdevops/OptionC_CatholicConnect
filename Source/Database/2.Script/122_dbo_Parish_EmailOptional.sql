-- The e-mail of a parish (dbo.Parish.Email) may be empty (owner decision 2026-11-19, legacy data migration: no generated e-mail anywhere;
-- a parish whose legacy record has no e-mail, or whose e-mail an earlier parish already holds, keeps it empty). Follows 121, which did the
-- same for dbo.UserDetails.Email and dbo.Vicariate.Email.
-- dbo.Parish.Email nvarchar(255) NOT NULL -> NULL. UX_Parish_Email (the only index that carries the column) is dropped for the ALTER COLUMN
-- and re-created filtered on "Email IS NOT NULL AND IsDeleted = 0" (a unique index counts NULL as a value, so two empty e-mails would collide
-- without the filter); its name is unchanged, so the procedures that map a duplicate-key error on it (ParishAcutis.usp_Parish_Manage: -2)
-- keep working. No procedure forces this index with a hint. The edit screens still require an e-mail when a parish is saved.
-- Depends on: 013_dbo_Parish.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF COLUMNPROPERTY(OBJECT_ID(N'dbo.Parish'), N'Email', 'AllowsNull') = 0
BEGIN
    DROP INDEX IF EXISTS UX_Parish_Email ON dbo.Parish;
    ALTER TABLE dbo.Parish ALTER COLUMN Email nvarchar(255) NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Parish') AND name = N'UX_Parish_Email')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Parish_Email ON dbo.Parish (Email)
        WHERE Email IS NOT NULL AND IsDeleted = 0;
GO
