-- The e-mail of an account (dbo.UserDetails.Email) and of a vicariate (dbo.Vicariate.Email) may be empty (owner decision 2026-11-19, legacy
-- data migration: an account or vicariate whose legacy record has no e-mail keeps it empty instead of a generated placeholder).
-- dbo.UserDetails.Email   nvarchar(255) NOT NULL -> NULL; dbo.Vicariate.Email nvarchar(50) NOT NULL -> NULL.
-- The unique indexes skip the empty values: UX_UserDetails_Email and UX_Vicariate_DioceseId_Email are filtered on "Email IS NOT NULL AND
-- IsDeleted = 0" (a unique index counts NULL as a value, so two empty e-mails would collide without the filter). The other indexes that carry
-- the column (IX_UserDetails_DioceseUsers, IX_UserDetails_ParishUsers, UX_Vicariate_DioceseId_Code, UX_Vicariate_DioceseId_Name,
-- IX_Vicariate_DioceseId_EstablishedOn) are dropped for the ALTER COLUMN and re-created exactly as they were.
-- Effect: an account with an empty e-mail cannot sign in or ask for a password reset (both look the account up by the e-mail typed) until an
-- e-mail is entered; the edit screens require one when the account or vicariate is saved. Nothing else changes.
-- Plan check (2026-11-19, with QUOTED_IDENTIFIER ON as every application connection has it): the sign-in look-up "Email = @Email AND
-- IsDeleted = 0" with a variable still seeks UX_UserDetails_Email (an equality on Email implies Email IS NOT NULL); a duplicate live e-mail is
-- refused with error 2601 on UX_UserDetails_Email (the procedures map that name as before); two empty e-mails are accepted.
-- Depends on: 005_dbo_UserDetails.sql, 006_dbo_Vicariate.sql, 053_dbo_UserDetails_ParishPortalAccess.sql (the tables and their indexes). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

-------------------------------------------------------------------------- dbo.UserDetails
IF COLUMNPROPERTY(OBJECT_ID(N'dbo.UserDetails'), N'Email', 'AllowsNull') = 0
BEGIN
    DROP INDEX IF EXISTS UX_UserDetails_Email ON dbo.UserDetails;
    DROP INDEX IF EXISTS IX_UserDetails_DioceseUsers ON dbo.UserDetails;
    DROP INDEX IF EXISTS IX_UserDetails_ParishUsers ON dbo.UserDetails;
    ALTER TABLE dbo.UserDetails ALTER COLUMN Email nvarchar(255) NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.UserDetails') AND name = N'UX_UserDetails_Email')
    CREATE UNIQUE NONCLUSTERED INDEX UX_UserDetails_Email ON dbo.UserDetails (Email)
        INCLUDE (PasswordEncrypted, DioceseId, PrimaryRoleId, IsActive, IsLocked)
        WHERE Email IS NOT NULL AND IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.UserDetails') AND name = N'IX_UserDetails_DioceseUsers')
    CREATE NONCLUSTERED INDEX IX_UserDetails_DioceseUsers ON dbo.UserDetails (DioceseId, LastName, FirstName, Id)
        INCLUDE (Email, PrimaryRoleId, IsActive, IsLocked)
        WHERE IsDeleted = 0 AND ParishId IS NULL AND HasDiocesePortalAccess = 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.UserDetails') AND name = N'IX_UserDetails_ParishUsers')
    CREATE NONCLUSTERED INDEX IX_UserDetails_ParishUsers ON dbo.UserDetails (ParishId, LastName, FirstName, Id)
        INCLUDE (Email, PrimaryRoleId, IsActive, IsLocked)
        WHERE IsDeleted = 0 AND ParishId IS NOT NULL;
GO

-------------------------------------------------------------------------- dbo.Vicariate
IF COLUMNPROPERTY(OBJECT_ID(N'dbo.Vicariate'), N'Email', 'AllowsNull') = 0
BEGIN
    DROP INDEX IF EXISTS UX_Vicariate_DioceseId_Email ON dbo.Vicariate;
    DROP INDEX IF EXISTS UX_Vicariate_DioceseId_Code ON dbo.Vicariate;
    DROP INDEX IF EXISTS UX_Vicariate_DioceseId_Name ON dbo.Vicariate;
    DROP INDEX IF EXISTS IX_Vicariate_DioceseId_EstablishedOn ON dbo.Vicariate;
    ALTER TABLE dbo.Vicariate ALTER COLUMN Email nvarchar(50) NULL;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Vicariate') AND name = N'UX_Vicariate_DioceseId_Email')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Vicariate_DioceseId_Email ON dbo.Vicariate (DioceseId, Email)
        INCLUDE (Code, Name, VicarId, EstablishedOn)
        WHERE Email IS NOT NULL AND IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Vicariate') AND name = N'UX_Vicariate_DioceseId_Code')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Vicariate_DioceseId_Code ON dbo.Vicariate (DioceseId, Code)
        INCLUDE (Name, VicarId, EstablishedOn, Email)
        WHERE IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Vicariate') AND name = N'UX_Vicariate_DioceseId_Name')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Vicariate_DioceseId_Name ON dbo.Vicariate (DioceseId, Name)
        INCLUDE (Code, VicarId, EstablishedOn, Email)
        WHERE IsDeleted = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Vicariate') AND name = N'IX_Vicariate_DioceseId_EstablishedOn')
    CREATE NONCLUSTERED INDEX IX_Vicariate_DioceseId_EstablishedOn ON dbo.Vicariate (DioceseId, EstablishedOn)
        INCLUDE (Code, Name, VicarId, Email)
        WHERE IsDeleted = 0;
GO
