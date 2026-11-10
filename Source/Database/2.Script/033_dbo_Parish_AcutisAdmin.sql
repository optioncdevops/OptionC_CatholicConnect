-- dbo.Parish and dbo.UserAccount: what the cross-diocese parish administration of the Acutis portal needs (Doc/Migration/ParishAcutis, phase 4, decisions
-- B DEC-5 to DEC-7; MAPPING.md rows 4.1 to 4.4).
--   IsMemberRegistrationEnabled  bit NOT NULL DEFAULT 0   the switch "Enable Online Registration Link" of the legacy parish form (dbo.ParishDetails.MemberRegistration).
--                                The Acutis form edits it on create AND on update (the legacy update ignored it, defect F-8). The Diocese service does not touch the
--                                column (its insert and update name their columns, so the default applies).
--   DEC-6  parish code unique per diocese: UX_Parish_DioceseId_Code (script 013) already holds it (unique among the rows that are not deleted, mission parishes included).
--   DEC-7  parish e-mail required and unique: dbo.Parish.Email is NOT NULL and UX_Parish_Email (script 013) is unique among the rows that are not deleted. Nothing to add.
--   The parish administrator account is found through dbo.Parish.AdminUserId (script 013, FK_Parish_AdminUser, IX_Parish_AdminUserId). Nothing to add.
--   Indexes of ParishAcutis.usp_Parish_Manage ActionId 5 (the list of the main parishes of every diocese, MainParishId IS NULL and not deleted). Each is narrow
--   (the sort column, Id as the unique tie-breaker, the other search column and the filter columns), so a page is read from one index and its rows are then read by key:
--     IX_Parish_AcutisListName          (Name, Id)          INCLUDE (Code, DioceseId, MainParishId, IsDeleted)             sort "name" (default) and the name search
--     IX_Parish_AcutisListCode          (Code, Id)          INCLUDE (Name, DioceseId, MainParishId, IsDeleted)             sort "code" and the code search
--     IX_Parish_AcutisListStartedOn     (StartedOn, Id)     INCLUDE (Code, Name, DioceseId, MainParishId, IsDeleted)       sort "startedOn"
--     IX_Parish_AcutisListEstablishedOn (EstablishedOn, Id) INCLUDE (Code, Name, DioceseId, MainParishId, IsDeleted)       sort "establishedOn"
--   The sort "dioceseName" reads IX_Diocese_ListName (Name, Id) and, for each diocese in that order, IX_Parish_List (DioceseId, Name); the diocese filter reads IX_Parish_List
--   (sort name) or UX_Parish_DioceseId_Code (sort code). They are non-unique on purpose: a unique index does not carry the clustering key Id in its key (phase 3, script 031).
--   IX_UserAccount_ParishUsers  (ParishId, LastName, FirstName, Id) INCLUDE (Email, PrimaryRoleId, IsActive, IsLocked) WHERE IsDeleted = 0 AND ParishId IS NOT NULL
--                               the users of a parish screen (ActionId 7), sorted by last and first name, covering the displayed columns.
-- Depends on: 013_dbo_Parish.sql, 018_dbo_Parish_FilteredIndexes.sql. Safe to run more than once. Run with sqlcmd -I (QUOTED_IDENTIFIER ON is required by the filtered indexes).

IF COL_LENGTH(N'dbo.Parish', N'IsMemberRegistrationEnabled') IS NULL
    ALTER TABLE dbo.Parish ADD IsMemberRegistrationEnabled bit NOT NULL CONSTRAINT DF_Parish_IsMemberRegistrationEnabled DEFAULT (0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Parish_AcutisListName' AND object_id = OBJECT_ID(N'dbo.Parish'))
    CREATE INDEX IX_Parish_AcutisListName ON dbo.Parish (Name, Id) INCLUDE (Code, DioceseId, MainParishId, IsDeleted) WHERE MainParishId IS NULL AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Parish_AcutisListCode' AND object_id = OBJECT_ID(N'dbo.Parish'))
    CREATE INDEX IX_Parish_AcutisListCode ON dbo.Parish (Code, Id) INCLUDE (Name, DioceseId, MainParishId, IsDeleted) WHERE MainParishId IS NULL AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Parish_AcutisListStartedOn' AND object_id = OBJECT_ID(N'dbo.Parish'))
    CREATE INDEX IX_Parish_AcutisListStartedOn ON dbo.Parish (StartedOn, Id) INCLUDE (Code, Name, DioceseId, MainParishId, IsDeleted) WHERE MainParishId IS NULL AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Parish_AcutisListEstablishedOn' AND object_id = OBJECT_ID(N'dbo.Parish'))
    CREATE INDEX IX_Parish_AcutisListEstablishedOn ON dbo.Parish (EstablishedOn, Id) INCLUDE (Code, Name, DioceseId, MainParishId, IsDeleted) WHERE MainParishId IS NULL AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_ParishUsers' AND object_id = OBJECT_ID(N'dbo.UserAccount'))
    CREATE INDEX IX_UserAccount_ParishUsers ON dbo.UserAccount (ParishId, LastName, FirstName, Id) INCLUDE (Email, PrimaryRoleId, IsActive, IsLocked)
        WHERE IsDeleted = 0 AND ParishId IS NOT NULL;
GO
