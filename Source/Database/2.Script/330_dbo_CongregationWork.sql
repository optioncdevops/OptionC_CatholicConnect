-- Religious Congregations, phase RC5 (Doc/Migration/ReligiousCongregation/README.md sections 5.1 and 5.3, decisions RC4 and RC7): the works of a congregation present in a
-- diocese (schools, hospitals, retreat houses, ...) and their lookup, and the foreign key that phase RC4 left open on the assignments of kind 2. Every object is in dbo (RC4);
-- the rows are written by the Diocese portal through DPCommon (procedure in script 331).
--   dbo.CongregationWorkType      lookup (fixed ids, MERGE): 1 Elementary School, 2 High School, 3 College / University, 4 Hospital, 5 Clinic / Health Center, 6 Retreat House,
--                                 7 Home For The Aged, 8 Children's Home, 9 Social Service Center, 10 Campus Ministry, 11 Other.
--   dbo.CongregationWork          a work of a presence: name unique per presence among the live rows, a work type, the parish it is located in (same diocese, checked by the
--                                 procedure), the parish institution it is when the parish already records it (Parish.Institution of a parish of the diocese; procedure), the
--                                 start and end dates (EndedOn not before StartedOn), address, contact, website, notes and the active flag. The head of a work is not stored:
--                                 it is the current assignment of kind 2 to the work with the ministry role Principal or Administrator.
--   FK_CongregationAssignment_CongregationWork  dbo.CongregationAssignment.WorkId (created without a foreign key by script 302, PHASES.md open item 15) now references
--                                 dbo.CongregationWork. Added WITH CHECK (no assignment of kind 2 could exist before: the procedure refused it, -9).
-- Common columns: IsDeleted, CreatedBy, CreatedAt (UTC default), UpdatedBy, UpdatedAt. Indexes: every foreign key, every list filter and sort column, the unique business key
-- (filtered on IsDeleted = 0); IX_CongregationWork_ParishId also serves the Parish read view (RC12, script 334).
-- Depends on: 002_dbo_Reference.sql (dbo.Country, dbo.State), 013_dbo_Parish.sql, the Parish.Institution script (074), 460_dbo_Congregation.sql, 302_dbo_CongregationAssignment.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

IF OBJECT_ID(N'dbo.CongregationWorkType', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationWorkType
    (
        Id       int           NOT NULL,
        Name     nvarchar(100) NOT NULL,
        IsActive bit           NOT NULL CONSTRAINT DF_CongregationWorkType_IsActive DEFAULT (1),
        CONSTRAINT PK_CongregationWorkType PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE dbo.CongregationWorkType AS target
USING (VALUES
    (1, N'Elementary School'), (2, N'High School'), (3, N'College / University'), (4, N'Hospital'), (5, N'Clinic / Health Center'), (6, N'Retreat House'),
    (7, N'Home For The Aged'), (8, N'Children''s Home'), (9, N'Social Service Center'), (10, N'Campus Ministry'), (11, N'Other')
) AS source (Id, Name)
ON target.Id = source.Id
WHEN MATCHED AND target.Name <> source.Name THEN UPDATE SET Name = source.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name) VALUES (source.Id, source.Name);
GO

IF OBJECT_ID(N'dbo.CongregationWork', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CongregationWork
    (
        Id                  int            IDENTITY (1, 1) NOT NULL,
        PresenceId          int            NOT NULL,
        WorkTypeId          int            NOT NULL,
        Name                nvarchar(200)  NOT NULL,
        ParishId            int            NULL,
        ParishInstitutionId int            NULL,
        StartedOn           date           NULL,
        EndedOn             date           NULL,
        AddressLine1        nvarchar(255)  NULL,
        AddressLine2        nvarchar(255)  NULL,
        City                nvarchar(100)  NULL,
        StateId             int            NULL,
        ZipCode             nvarchar(10)   NULL,
        CountryId           int            NULL,
        Phone               nvarchar(20)   NULL,
        Email               nvarchar(255)  NULL,
        Website             nvarchar(255)  NULL,
        Notes               nvarchar(1000) NULL,
        IsActive            bit            NOT NULL CONSTRAINT DF_CongregationWork_IsActive DEFAULT (1),
        IsDeleted           bit            NOT NULL CONSTRAINT DF_CongregationWork_IsDeleted DEFAULT (0),
        CreatedBy           int            NULL,
        CreatedAt           datetime2(3)   NOT NULL CONSTRAINT DF_CongregationWork_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy           int            NULL,
        UpdatedAt           datetime2(3)   NULL,
        CONSTRAINT PK_CongregationWork PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CongregationWork_CongregationPresence FOREIGN KEY (PresenceId) REFERENCES dbo.CongregationPresence (Id),
        CONSTRAINT FK_CongregationWork_CongregationWorkType FOREIGN KEY (WorkTypeId) REFERENCES dbo.CongregationWorkType (Id),
        CONSTRAINT FK_CongregationWork_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_CongregationWork_ParishInstitution FOREIGN KEY (ParishInstitutionId) REFERENCES Parish.Institution (Id),
        CONSTRAINT FK_CongregationWork_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_CongregationWork_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT CK_CongregationWork_EndedOn CHECK (EndedOn IS NULL OR StartedOn IS NULL OR EndedOn >= StartedOn)
    );
    CREATE UNIQUE INDEX UX_CongregationWork_PresenceId_Name ON dbo.CongregationWork (PresenceId, Name) INCLUDE (WorkTypeId, ParishId, City, StartedOn, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_CongregationWork_ParishId ON dbo.CongregationWork (ParishId) INCLUDE (PresenceId, IsDeleted) WHERE ParishId IS NOT NULL;
    CREATE INDEX IX_CongregationWork_ParishInstitutionId ON dbo.CongregationWork (ParishInstitutionId) WHERE ParishInstitutionId IS NOT NULL;
    CREATE INDEX IX_CongregationWork_WorkTypeId ON dbo.CongregationWork (WorkTypeId);
    CREATE INDEX IX_CongregationWork_StateId ON dbo.CongregationWork (StateId);
    CREATE INDEX IX_CongregationWork_CountryId ON dbo.CongregationWork (CountryId);
END
GO

IF OBJECT_ID(N'dbo.FK_CongregationAssignment_CongregationWork', N'F') IS NULL
    ALTER TABLE dbo.CongregationAssignment WITH CHECK ADD CONSTRAINT FK_CongregationAssignment_CongregationWork FOREIGN KEY (WorkId) REFERENCES dbo.CongregationWork (Id);
GO
