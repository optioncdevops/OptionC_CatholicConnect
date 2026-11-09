-- dbo.Diocese: one row per diocese, master data common to all services (decision D2 of Doc/Migration/DiocesePortal/README.md).
-- Replaces the legacy dbo.Diocese (no primary key there). The foreign keys to dbo.UserAccount (bishop, secretary, vicar general,
-- administrator) are added by 005_dbo_UserAccount.sql, because user accounts belong to a diocese.
-- Depends on: 002_dbo_Reference.sql. Safe to run more than once. Run against the CatholicConnect database.

IF OBJECT_ID(N'dbo.Diocese', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Diocese
    (
        Id                int            IDENTITY (1, 1) NOT NULL,
        Code              nvarchar(20)   NULL,
        Name              nvarchar(250)  NOT NULL,
        Motto             nvarchar(50)   NULL,
        BishopId          int            NULL,
        BishopSecretaryId int            NULL,
        VicarGeneralId    int            NULL,
        AdministratorId   int            NULL,
        StartedOn         date           NULL,
        EstablishedOn     date           NULL,
        AddressLine1      nvarchar(255)  NULL,
        AddressLine2      nvarchar(255)  NULL,
        City              nvarchar(50)   NULL,
        StateId           int            NULL,
        ZipCode           nvarchar(10)   NULL,
        CountryId         int            NULL,
        Email             nvarchar(255)  NULL,
        Mobile            nvarchar(20)   NULL,
        Phone             nvarchar(20)   NULL,
        Fax               nvarchar(15)   NULL,
        Website           nvarchar(255)  NULL,
        History           nvarchar(max)  NULL,
        Notes             nvarchar(max)  NULL,
        Category          tinyint        NULL,
        IsClosed          bit            NOT NULL CONSTRAINT DF_Diocese_IsClosed DEFAULT (0),
        LogoFileName      nvarchar(255)  NULL,
        IsDeleted         bit            NOT NULL CONSTRAINT DF_Diocese_IsDeleted DEFAULT (0),
        CreatedBy         int            NULL,
        CreatedAt         datetime2(3)   NOT NULL CONSTRAINT DF_Diocese_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int            NULL,
        UpdatedAt         datetime2(3)   NULL,
        CONSTRAINT PK_Diocese PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Diocese_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Diocese_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id)
    );
    CREATE UNIQUE INDEX UX_Diocese_Code ON dbo.Diocese (Code) WHERE Code IS NOT NULL AND IsDeleted = 0;
    CREATE INDEX IX_Diocese_StateId ON dbo.Diocese (StateId);
    CREATE INDEX IX_Diocese_CountryId ON dbo.Diocese (CountryId);
END
GO
