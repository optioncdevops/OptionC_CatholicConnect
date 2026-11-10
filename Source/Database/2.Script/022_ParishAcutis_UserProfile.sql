-- ParishAcutis.UserProfile: the contact, address and photo of an Acutis user, 1:1 with dbo.UserAccount (Doc/Migration/ParishAcutis,
-- phase 1, items 1.1 to 1.4). The sign-in columns (e-mail, password hash, first and last name, role, gender, status, audit) stay in
-- dbo.UserAccount; only what the Acutis user form adds lives here. A row exists once the form has saved the user: the administrator
-- created by 1.GoLiveScript/002 has none until it is edited (the screens read the profile with a LEFT JOIN).
-- Column types follow the form, not the legacy table (dbo.AcutisUserDetails: varchar(15) phones, varchar(50) address and city, varchar(2) state
-- that held a state id, varchar(25) country, free varchar(max) photo name): nvarchar everywhere, phones 20, address lines 150, city 50,
-- zip 20, state and country are real foreign keys to dbo.State / dbo.Country.
-- Not created on purpose (dead in the legacy): Fax, Disabled, IsEnforcePassword, IsSystemUser, LastPasswordChange, LastLoginDate, RoleName.
-- PhotoFileName: the server-chosen file name of the photo under ApplicationFilePath:Doc_BasePath (relative folder Users/Photos); NULL = no photo.
--
-- Also adds the filtered indexes of the Acutis user list on dbo.UserAccount (accounts with the Acutis flag that are not deleted):
--   IX_UserAccount_AcutisName      (LastName, FirstName, Id)  sort "name" (default) and the prefix search of the last name
--   IX_UserAccount_AcutisFirstName (FirstName, Id)            the prefix search of the first name
--   IX_UserAccount_AcutisEmail     (Email)                    sort "email" and the prefix search of the e-mail
-- each INCLUDEs the displayed columns, so a list page is read from the index without a key look-up.
-- Depends on: 002_dbo_Reference.sql, 005_dbo_UserAccount.sql, 019_dbo_Role_Acutis.sql. Safe to run more than once. Run against the CatholicConnect
-- database with sqlcmd -I (QUOTED_IDENTIFIER ON is required by the filtered indexes).

IF OBJECT_ID(N'ParishAcutis.UserProfile', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.UserProfile
    (
        UserId        int           NOT NULL,
        MiddleName    nvarchar(50)  NULL,
        HomePhone     nvarchar(20)  NULL,
        CellPhone     nvarchar(20)  NOT NULL,
        OfficePhone   nvarchar(20)  NOT NULL,
        Address1      nvarchar(150) NOT NULL,
        Address2      nvarchar(150) NULL,
        City          nvarchar(50)  NOT NULL,
        StateId       int           NULL,
        CountryId     int           NOT NULL,
        ZipCode       nvarchar(20)  NOT NULL,
        PhotoFileName nvarchar(255) NULL,
        CONSTRAINT PK_UserProfile PRIMARY KEY CLUSTERED (UserId),
        CONSTRAINT FK_UserProfile_UserAccount FOREIGN KEY (UserId) REFERENCES dbo.UserAccount (Id),
        CONSTRAINT FK_UserProfile_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_UserProfile_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserProfile_StateId' AND object_id = OBJECT_ID(N'ParishAcutis.UserProfile'))
    CREATE INDEX IX_UserProfile_StateId ON ParishAcutis.UserProfile (StateId) WHERE StateId IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserProfile_CountryId' AND object_id = OBJECT_ID(N'ParishAcutis.UserProfile'))
    CREATE INDEX IX_UserProfile_CountryId ON ParishAcutis.UserProfile (CountryId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_AcutisName' AND object_id = OBJECT_ID(N'dbo.UserAccount'))
    CREATE INDEX IX_UserAccount_AcutisName ON dbo.UserAccount (LastName, FirstName, Id) INCLUDE (Email, PrimaryRoleId, IsActive) WHERE HasAcutisPortalAccess = 1 AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_AcutisFirstName' AND object_id = OBJECT_ID(N'dbo.UserAccount'))
    CREATE INDEX IX_UserAccount_AcutisFirstName ON dbo.UserAccount (FirstName, Id) INCLUDE (LastName, Email, PrimaryRoleId, IsActive) WHERE HasAcutisPortalAccess = 1 AND IsDeleted = 0;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UserAccount_AcutisEmail' AND object_id = OBJECT_ID(N'dbo.UserAccount'))
    CREATE INDEX IX_UserAccount_AcutisEmail ON dbo.UserAccount (Email, Id) INCLUDE (FirstName, LastName, PrimaryRoleId, IsActive) WHERE HasAcutisPortalAccess = 1 AND IsDeleted = 0;
GO
