-- dbo.Diocese: the link from a diocese to its portal administrator account, the unique name, and the indexes of the cross-diocese list
-- (Doc/Migration/ParishAcutis, phase 3, decision B DEC-4). The Acutis administrators create a diocese together with the account that signs in to
-- the Diocese portal; the Edit form finds that account through the diocese, never by a user id sent by the browser.
--   AdminUserId  int NULL, FK_Diocese_AdminUser -> dbo.UserDetails (the same idea as dbo.Parish.AdminUserId). It is a different thing from
--                dbo.Diocese.AdministratorId, which is the administrator PERSON chosen on the Diocese portal's Diocese Details screen.
--                Dioceses that exist when the column is added (the one made by 1.GoLiveScript/001) get their first active portal account with
--                role 1 (Admin) as AdminUserId; a diocese without such an account keeps NULL and the Edit form asks for a password to create one.
--   UX_Diocese_Name       unique name among dioceses that are not deleted (the legacy had no key at all). The script stops with an error when two
--                         undeleted dioceses already share a name: rename one and run it again. The Diocese portal's own profile update does not
--                         check the name, so a duplicate typed there now fails at the unique index (HTTP 500 in that service) instead of saving.
--   IX_Diocese_AdminUserId  the foreign key.
--   IX_Diocese_ListCode / _ListStartedOn / _ListEstablishedOn  filtered (not deleted) indexes of the sorts "code", "startedOn" and "establishedOn" of
--                         ParishAcutis.usp_Diocese_Manage ActionId 5 (the sort "name" and the name search use UX_Diocese_Name).
--   IX_UserDetails_DioceseUsers  the users of a diocese screen (ActionId 7): accounts of the diocese with portal access and no parish, sorted by
--                         last and first name, covering the displayed columns.
-- Depends on: 003_dbo_Diocese.sql, 005_dbo_UserDetails.sql, 012_dbo_UserDetails_PortalAccess.sql. Safe to run more than once. Run with sqlcmd -I
-- (QUOTED_IDENTIFIER ON is required by the filtered indexes).

IF COL_LENGTH(N'dbo.Diocese', N'AdminUserId') IS NULL
    ALTER TABLE dbo.Diocese ADD AdminUserId int NULL;
GO

IF OBJECT_ID(N'dbo.FK_Diocese_AdminUser', N'F') IS NULL
    ALTER TABLE dbo.Diocese ADD CONSTRAINT FK_Diocese_AdminUser FOREIGN KEY (AdminUserId) REFERENCES dbo.UserDetails (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_AdminUserId' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_AdminUserId ON dbo.Diocese (AdminUserId) WHERE AdminUserId IS NOT NULL;
GO

-- Backfill: the first active portal account with role 1 of each diocese that has no link yet.
UPDATE d
SET d.AdminUserId = (SELECT MIN(u.Id)
                     FROM dbo.UserDetails AS u
                     WHERE u.DioceseId = d.Id AND u.ParishId IS NULL AND u.PrimaryRoleId = 1 AND u.IsDeleted = 0 AND u.IsActive = 1 AND u.HasDiocesePortalAccess = 1)
FROM dbo.Diocese AS d
WHERE d.AdminUserId IS NULL AND d.IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Diocese_Name' AND object_id = OBJECT_ID(N'dbo.Diocese'))
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.Diocese WHERE IsDeleted = 0 GROUP BY Name HAVING COUNT(1) > 1)
        THROW 50028, 'Two dioceses that are not deleted have the same name: rename one of them and run this script again.', 1;

    CREATE UNIQUE INDEX UX_Diocese_Name ON dbo.Diocese (Name) WHERE IsDeleted = 0;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_ListCode' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_ListCode ON dbo.Diocese (Code) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_ListStartedOn' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_ListStartedOn ON dbo.Diocese (StartedOn) WHERE IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_ListEstablishedOn' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_ListEstablishedOn ON dbo.Diocese (EstablishedOn) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserDetails_DioceseUsers' AND object_id = OBJECT_ID(N'dbo.UserDetails'))
    CREATE INDEX IX_UserDetails_DioceseUsers ON dbo.UserDetails (DioceseId, LastName, FirstName, Id) INCLUDE (Email, PrimaryRoleId, IsActive, IsLocked)
        WHERE IsDeleted = 0 AND ParishId IS NULL AND HasDiocesePortalAccess = 1;
GO
