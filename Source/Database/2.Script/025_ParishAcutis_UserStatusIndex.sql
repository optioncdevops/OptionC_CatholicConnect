-- dbo.UserAccount: the narrow filtered index of the Acutis user list that the plan check on 100,000 rows asked for (script 022 has the three
-- name, first name and e-mail indexes; ParishAcutis.usp_User_Manage is script 023).
--   IX_UserAccount_AcutisStatus (IsActive, Id) WHERE HasAcutisPortalAccess = 1 AND IsDeleted = 0
-- Why: the total count of the list and the sort "status" need only IsActive and Id, so they read this 8-byte-wide index (about 300 pages at
-- 100,000 users) instead of the wide covering indexes or the clustered index (about 2,100 pages), and the sort "status" is read in index order.
-- Depends on: 019_dbo_Role_Acutis.sql (HasAcutisPortalAccess), 022_ParishAcutis_UserProfile.sql. Safe to run more than once. Run with sqlcmd -I.

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_AcutisStatus' AND object_id = OBJECT_ID(N'dbo.UserAccount'))
    CREATE INDEX IX_UserAccount_AcutisStatus ON dbo.UserAccount (IsActive, Id) WHERE HasAcutisPortalAccess = 1 AND IsDeleted = 0;
GO
