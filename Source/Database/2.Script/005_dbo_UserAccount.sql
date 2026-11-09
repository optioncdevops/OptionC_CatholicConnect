-- dbo.UserAccount and dbo.UserRole: the sign-in accounts of every portal (priests, religious, staff, administrators), common to all
-- services. Replaces the sign-in part of the legacy dbo.UserDetails (119 columns); the profile columns of members (address, photo,
-- ordination ...) are added with the Members phase. Email is the login and is unique among accounts that are not deleted.
-- PasswordHash holds CatholicConnect.Unified.HashEncryption.HashPassword output (PBKDF2-SHA256), never a reversible value; NULL means
-- the account has no password yet and cannot sign in. No trigger: the legacy EDV / SSO sync triggers are deferred (decision D4).
-- Also adds the foreign keys of dbo.Diocese to dbo.UserAccount (bishop, secretary, vicar general, administrator).
-- Depends on: 004_dbo_Role.sql. Safe to run more than once. Run against the CatholicConnect database.

IF OBJECT_ID(N'dbo.UserAccount', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserAccount
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        DioceseId     int           NULL,
        ParishId      int           NULL,
        Email         nvarchar(255) NOT NULL,
        PasswordHash  varchar(200)  NULL,
        FirstName     nvarchar(100) NOT NULL,
        LastName      nvarchar(100) NULL,
        PrimaryRoleId int           NOT NULL,
        IsActive      bit           NOT NULL CONSTRAINT DF_UserAccount_IsActive DEFAULT (1),
        IsLocked      bit           NOT NULL CONSTRAINT DF_UserAccount_IsLocked DEFAULT (0),
        IsDeleted     bit           NOT NULL CONSTRAINT DF_UserAccount_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_UserAccount_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_UserAccount PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_UserAccount_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_UserAccount_Role FOREIGN KEY (PrimaryRoleId) REFERENCES dbo.Role (Id)
    );
    CREATE UNIQUE INDEX UX_UserAccount_Email ON dbo.UserAccount (Email) INCLUDE (PasswordHash, DioceseId, PrimaryRoleId, IsActive, IsLocked) WHERE IsDeleted = 0;
    CREATE INDEX IX_UserAccount_DioceseId_PrimaryRoleId ON dbo.UserAccount (DioceseId, PrimaryRoleId) INCLUDE (FirstName, LastName, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_UserAccount_PrimaryRoleId ON dbo.UserAccount (PrimaryRoleId);
END
GO

IF OBJECT_ID(N'dbo.UserRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserRole
    (
        UserId    int          NOT NULL,
        RoleId    int          NOT NULL,
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_UserRole_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_UserRole PRIMARY KEY CLUSTERED (UserId, RoleId),
        CONSTRAINT FK_UserRole_UserAccount FOREIGN KEY (UserId) REFERENCES dbo.UserAccount (Id),
        CONSTRAINT FK_UserRole_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id)
    );
    CREATE INDEX IX_UserRole_RoleId ON dbo.UserRole (RoleId) INCLUDE (UserId);
END
GO

IF OBJECT_ID(N'dbo.FK_Diocese_Bishop', N'F') IS NULL
    ALTER TABLE dbo.Diocese ADD CONSTRAINT FK_Diocese_Bishop FOREIGN KEY (BishopId) REFERENCES dbo.UserAccount (Id);
GO
IF OBJECT_ID(N'dbo.FK_Diocese_BishopSecretary', N'F') IS NULL
    ALTER TABLE dbo.Diocese ADD CONSTRAINT FK_Diocese_BishopSecretary FOREIGN KEY (BishopSecretaryId) REFERENCES dbo.UserAccount (Id);
GO
IF OBJECT_ID(N'dbo.FK_Diocese_VicarGeneral', N'F') IS NULL
    ALTER TABLE dbo.Diocese ADD CONSTRAINT FK_Diocese_VicarGeneral FOREIGN KEY (VicarGeneralId) REFERENCES dbo.UserAccount (Id);
GO
IF OBJECT_ID(N'dbo.FK_Diocese_Administrator', N'F') IS NULL
    ALTER TABLE dbo.Diocese ADD CONSTRAINT FK_Diocese_Administrator FOREIGN KEY (AdministratorId) REFERENCES dbo.UserAccount (Id);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_BishopId' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_BishopId ON dbo.Diocese (BishopId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_BishopSecretaryId' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_BishopSecretaryId ON dbo.Diocese (BishopSecretaryId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_VicarGeneralId' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_VicarGeneralId ON dbo.Diocese (VicarGeneralId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_AdministratorId' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_AdministratorId ON dbo.Diocese (AdministratorId);
GO
