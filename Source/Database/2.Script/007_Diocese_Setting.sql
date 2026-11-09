-- Diocese.DioceseSetting: the settings of one diocese (General Settings screen, phase 2): automatic code prefixes, Google Calendar,
-- logo and signature file names (files under the service's ApplicationFilePath:Doc_BasePath, never in a web folder).
-- IsAutoCode = 1 means the server generates the codes of vicariates, parishes, mission parishes and staff from the prefixes
-- (the legacy column was called IsManual and meant the opposite of its name). No row = codes are typed by hand.
-- Diocese.CodeCounter: the last number used per diocese and kind of record, so an automatic code is never issued twice
-- (the legacy "count of rows + 1" reissued numbers after a delete). CodeKind: 1 vicariate, 2 parish, 3 mission parish, 4 staff.
-- Depends on: 003_dbo_Diocese.sql. Safe to run more than once. Run against the CatholicConnect database.

IF OBJECT_ID(N'Diocese.DioceseSetting', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.DioceseSetting
    (
        DioceseId           int           NOT NULL,
        IsAutoCode          bit           NOT NULL CONSTRAINT DF_DioceseSetting_IsAutoCode DEFAULT (0),
        VicariatePrefix     nvarchar(15)  NULL,
        ParishPrefix        nvarchar(15)  NULL,
        MissionParishPrefix nvarchar(15)  NULL,
        StaffPrefix         nvarchar(15)  NULL,
        GoogleCalendarId    nvarchar(255) NULL,
        GoogleCalendarUrl   nvarchar(500) NULL,
        LogoFileName        nvarchar(255) NULL,
        SignatureFileName   nvarchar(255) NULL,
        CreatedBy           int           NULL,
        CreatedAt           datetime2(3)  NOT NULL CONSTRAINT DF_DioceseSetting_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy           int           NULL,
        UpdatedAt           datetime2(3)  NULL,
        CONSTRAINT PK_DioceseSetting PRIMARY KEY CLUSTERED (DioceseId),
        CONSTRAINT FK_DioceseSetting_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id)
    );
END
GO

IF OBJECT_ID(N'Diocese.CodeCounter', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.CodeCounter
    (
        DioceseId  int     NOT NULL,
        CodeKind   tinyint NOT NULL,
        LastNumber int     NOT NULL CONSTRAINT DF_CodeCounter_LastNumber DEFAULT (0),
        CONSTRAINT PK_CodeCounter PRIMARY KEY CLUSTERED (DioceseId, CodeKind),
        CONSTRAINT FK_CodeCounter_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_CodeCounter_CodeKind CHECK (CodeKind BETWEEN 1 AND 4)
    );
END
GO
