-- dbo.UserDetails: two columns the parish screens need.
--   HasDiocesePortalAccess: the account may sign in to the Diocese portal (the legacy CHMS dbo.UserDetails.IsFromDiocese). A parish
--   administrator created by the Parish screen has 0, so it cannot sign in to the Diocese portal with the diocese rights of role 1 (Admin).
--   The accounts that exist when the column is added are the diocese accounts created by the go-live script, so they get 1.
--   Gender: the legacy coding is kept: 0 = Male, 1 = Female; NULL = not given.
-- Depends on: 005_dbo_UserDetails.sql. Safe to run more than once. Run against the CatholicConnect database.

IF COL_LENGTH(N'dbo.UserDetails', N'HasDiocesePortalAccess') IS NULL
BEGIN
    ALTER TABLE dbo.UserDetails ADD HasDiocesePortalAccess bit NOT NULL CONSTRAINT DF_UserDetails_HasDiocesePortalAccess DEFAULT (0);
    EXEC (N'UPDATE dbo.UserDetails SET HasDiocesePortalAccess = 1 WHERE ParishId IS NULL AND IsDeleted = 0;');
END
GO

IF COL_LENGTH(N'dbo.UserDetails', N'Gender') IS NULL
    ALTER TABLE dbo.UserDetails ADD Gender tinyint NULL CONSTRAINT CK_UserDetails_Gender CHECK (Gender IN (0, 1));
GO
