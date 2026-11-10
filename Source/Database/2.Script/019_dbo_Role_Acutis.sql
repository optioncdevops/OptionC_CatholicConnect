-- Acutis portal roles and the Acutis portal flag of an account (Doc/Migration/ParishAcutis, decisions D-A1 and D-A2; .claude/phases/ParishAcutis, phase 0).
-- The legacy Acutis users (dbo.AcutisUserDetails, 5 rows) kept five hard-coded roles 1 Admin, 2 Member Service, 3 Developer PM, 4 Developer,
-- 5 Clerical that overlap the ids of dbo.Role (4 = Bishop there). The Acutis roles get their own ids and the role type 4 (Acutis), so
-- one role table, one account table and real foreign keys serve every portal:
--   36 Acutis Admin, 37 Member Service, 38 Developer PM, 39 Developer, 40 Clerical.
-- dbo.UserAccount.HasAcutisPortalAccess: the account may sign in to the Acutis portal (the legacy dbo.AcutisUserDetails row). An Acutis
-- account has no diocese and no parish, so the Diocese sign-in (which needs a diocese) can never find it.
-- Depends on: 004_dbo_Role.sql, 005_dbo_UserAccount.sql. Safe to run more than once. Run against the CatholicConnect database.

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Role_RoleType' AND parent_object_id = OBJECT_ID(N'dbo.Role') AND definition LIKE N'%(4)%')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Role_RoleType' AND parent_object_id = OBJECT_ID(N'dbo.Role'))
        ALTER TABLE dbo.Role DROP CONSTRAINT CK_Role_RoleType;
    ALTER TABLE dbo.Role ADD CONSTRAINT CK_Role_RoleType CHECK (RoleType IN (0, 1, 3, 4));
END
GO

SET IDENTITY_INSERT dbo.Role ON;
MERGE dbo.Role AS target
USING (VALUES
    (36, N'Acutis Admin',   4),
    (37, N'Member Service', 4),
    (38, N'Developer PM',   4),
    (39, N'Developer',      4),
    (40, N'Clerical',       4)
) AS source (Id, Name, RoleType)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.RoleType <> source.RoleType OR target.IsSystem = 0) THEN
    UPDATE SET Name = source.Name, RoleType = source.RoleType, IsSystem = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Name, RoleType, IsSystem) VALUES (source.Id, source.Name, source.RoleType, 1);
SET IDENTITY_INSERT dbo.Role OFF;
GO

IF COL_LENGTH(N'dbo.UserAccount', N'HasAcutisPortalAccess') IS NULL
    ALTER TABLE dbo.UserAccount ADD HasAcutisPortalAccess bit NOT NULL CONSTRAINT DF_UserAccount_HasAcutisPortalAccess DEFAULT (0);
GO
