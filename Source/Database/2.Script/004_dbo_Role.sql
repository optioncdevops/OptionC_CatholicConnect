-- dbo.Role: the roles of user accounts, common to all services. RoleType: 0 = every portal, 1 = diocese portal, 3 = position inside a
-- ministry (council, association, commission, community). A row with a DioceseId is a role that diocese added (User Role screen, phase 5).
-- Seed: the active legacy roles with their legacy ids (the business rules use them: 4 Bishop, 6 Pastor, 11 Associate Pastor,
-- 12 Assistant Pastor ...), the spelling of two names corrected, and 35 Seminarian, which the legacy code used but never created
-- (Doc/Migration/DiocesePortal/MAPPING.md row 3.5). The deleted legacy roles 2, 3 and 23 are not carried over.
-- Depends on: 003_dbo_Diocese.sql. Safe to run more than once. Run against the CatholicConnect database.

IF OBJECT_ID(N'dbo.Role', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Role
    (
        Id        int          IDENTITY (1, 1) NOT NULL,
        Name      nvarchar(50) NOT NULL,
        RoleType  tinyint      NOT NULL CONSTRAINT DF_Role_RoleType DEFAULT (0),
        DioceseId int          NULL,
        IsSystem  bit          NOT NULL CONSTRAINT DF_Role_IsSystem DEFAULT (0),
        IsDeleted bit          NOT NULL CONSTRAINT DF_Role_IsDeleted DEFAULT (0),
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_Role_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy int          NULL,
        UpdatedAt datetime2(3) NULL,
        CONSTRAINT PK_Role PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Role_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_Role_RoleType CHECK (RoleType IN (0, 1, 3))
    );
    CREATE INDEX IX_Role_DioceseId ON dbo.Role (DioceseId) INCLUDE (Name, RoleType) WHERE IsDeleted = 0;
END
GO

SET IDENTITY_INSERT dbo.Role ON;
MERGE dbo.Role AS target
USING (VALUES
    (1,  N'Admin',               0),
    (4,  N'Bishop',              1),
    (5,  N'Vicar General',       1),
    (6,  N'Pastor',              0),
    (7,  N'Staff',               0),
    (8,  N'Religious Men',       0),
    (9,  N'Religious Women',     0),
    (10, N'Member',              0),
    (11, N'Associate Pastor',    0),
    (12, N'Assistant Pastor',    0),
    (15, N'Director',            3),
    (16, N'President',           3),
    (17, N'Vice President',      3),
    (18, N'Coordinator',         3),
    (19, N'Secretary',           3),
    (20, N'Assistant Secretary', 3),
    (21, N'Treasurer',           3),
    (22, N'Member',              3),
    (35, N'Seminarian',          0)
) AS source (Id, Name, RoleType)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.RoleType <> source.RoleType OR target.IsSystem = 0) THEN
    UPDATE SET Name = source.Name, RoleType = source.RoleType, IsSystem = 1
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, Name, RoleType, IsSystem) VALUES (source.Id, source.Name, source.RoleType, 1);
SET IDENTITY_INSERT dbo.Role OFF;
GO
