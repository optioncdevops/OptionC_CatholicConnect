-- dbo.Vicariate: the vicariates (deaneries) of a diocese, master data common to all services (parishes belong to a vicariate).
-- Replaces the legacy Diocese.Vicariate (no primary key there). Only the fields the legacy screen edits are kept: the legacy
-- address, logo and fax columns had no control on the form and were overwritten with defaults on every save.
-- Code, Name and Email are unique among the vicariates of one diocese that are not deleted (the legacy rules, now enforced by indexes).
-- Depends on: 005_dbo_UserAccount.sql. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes used by Diocese.usp_Vicariate_Manage: UX_Vicariate_DioceseId_Code / _Name / _Email (duplicate checks, list sort and search),
-- IX_Vicariate_DioceseId_EstablishedOn (sort by establishment date), IX_Vicariate_VicarId (foreign key).

IF OBJECT_ID(N'dbo.Vicariate', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Vicariate
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        DioceseId     int           NOT NULL,
        Code          nvarchar(20)  NOT NULL,
        Name          nvarchar(100) NOT NULL,
        VicarId       int           NULL,
        StartedOn     date          NOT NULL,
        EstablishedOn date          NOT NULL,
        Mobile        nvarchar(20)  NOT NULL,
        Landline      nvarchar(20)  NULL,
        Email         nvarchar(50)  NOT NULL,
        Notes         nvarchar(max) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_Vicariate_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_Vicariate_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_Vicariate PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Vicariate_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT FK_Vicariate_UserAccount FOREIGN KEY (VicarId) REFERENCES dbo.UserAccount (Id)
    );
    CREATE UNIQUE INDEX UX_Vicariate_DioceseId_Code ON dbo.Vicariate (DioceseId, Code) INCLUDE (Name, VicarId, EstablishedOn, Email) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Vicariate_DioceseId_Name ON dbo.Vicariate (DioceseId, Name) INCLUDE (Code, VicarId, EstablishedOn, Email) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Vicariate_DioceseId_Email ON dbo.Vicariate (DioceseId, Email) INCLUDE (Code, Name, VicarId, EstablishedOn) WHERE IsDeleted = 0;
    CREATE INDEX IX_Vicariate_DioceseId_EstablishedOn ON dbo.Vicariate (DioceseId, EstablishedOn) INCLUDE (Code, Name, VicarId, Email) WHERE IsDeleted = 0;
    CREATE INDEX IX_Vicariate_VicarId ON dbo.Vicariate (VicarId);
END
GO
