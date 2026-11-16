-- Copy of 071_dbo_ReligiousLookups.sql of branch origin/rea_diocese (Parish Portal phase 4), kept under this branch's next free number so that a fresh database built from this
-- branch alone has the same four shared lookups (dbo.Designation, dbo.FormationStage, dbo.EducationLevel, dbo.EducationProgram, re-seeded with the legacy ids). Every statement is
-- guarded (IF OBJECT_ID ... IS NULL, MERGE), so running this and the original in either order, or twice, is safe. At the merge of the two branches one of the two files is dropped.
-- The lookups of the religious women, religious men and seminarian forms (Doc/Migration/ParishPortal/MAPPING.md rows 4.5 to 4.7, Doc/Migration/DiocesePortal
-- MAPPING.md rows 3.3 to 3.5, phase 4 step B; decisions P21 and P22 of the Parish Portal README). The records are shared by the Diocese and Parish portals
-- through the DPCommon library, so their lookups are dbo tables. Re-seeded with the legacy ids of optionccom_chms (decision D3: the lookup lists keep
-- their ids, the data does not move); two legacy spellings are corrected ("Vicriate", "Philosphy").
--   dbo.Designation       legacy dbo.UserPosition (ids 1 to 6 and 13, the global rows); IsForReligious = 0 for Bishop, Vicariate and Program, which the
--                         legacy never offered to religious people
--   dbo.FormationStage    legacy dbo.FormationStage (14 rows); IsForWomen = the legacy IsNun (the stages of the sisters' form)
--   dbo.EducationLevel    the 5 global legacy study levels (dbo.StudyLevel with no diocese and no parish)
--   dbo.EducationProgram  the 21 legacy programs of Under Graduation (4) and Post Graduation (5); the legacy form asked for a program only above level 3
-- Depends on: 001_dbo_Schemas.sql. Safe to run more than once. Run with sqlcmd -I.

IF OBJECT_ID(N'dbo.Designation', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Designation
    (
        Id             int          NOT NULL,
        Name           nvarchar(50) NOT NULL,
        IsForReligious bit          NOT NULL CONSTRAINT DF_Designation_IsForReligious DEFAULT (1),
        IsActive       bit          NOT NULL CONSTRAINT DF_Designation_IsActive DEFAULT (1),
        CONSTRAINT PK_Designation PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.FormationStage', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FormationStage
    (
        Id         int           NOT NULL,
        Name       nvarchar(100) NOT NULL,
        IsForWomen bit           NOT NULL,
        IsActive   bit           NOT NULL CONSTRAINT DF_FormationStage_IsActive DEFAULT (1),
        CONSTRAINT PK_FormationStage PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.EducationLevel', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EducationLevel
    (
        Id       int          NOT NULL,
        Name     nvarchar(50) NOT NULL,
        IsActive bit          NOT NULL CONSTRAINT DF_EducationLevel_IsActive DEFAULT (1),
        CONSTRAINT PK_EducationLevel PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.EducationProgram', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EducationProgram
    (
        Id               int           NOT NULL,
        EducationLevelId int           NOT NULL,
        Name             nvarchar(100) NOT NULL,
        IsActive         bit           NOT NULL CONSTRAINT DF_EducationProgram_IsActive DEFAULT (1),
        CONSTRAINT PK_EducationProgram PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_EducationProgram_EducationLevel FOREIGN KEY (EducationLevelId) REFERENCES dbo.EducationLevel (Id)
    );
    CREATE INDEX IX_EducationProgram_EducationLevelId ON dbo.EducationProgram (EducationLevelId) INCLUDE (Name, IsActive);
END
GO

MERGE dbo.Designation AS target
USING (VALUES
    (1, N'Bishop', 0), (2, N'Vicariate', 0), (3, N'Professor', 1), (4, N'Student', 1), (5, N'Trainer', 1), (6, N'Warden', 1), (13, N'Program', 0)
) AS source (Id, Name, IsForReligious)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.IsForReligious <> source.IsForReligious) THEN UPDATE SET Name = source.Name, IsForReligious = source.IsForReligious
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, IsForReligious) VALUES (source.Id, source.Name, source.IsForReligious);
GO

MERGE dbo.FormationStage AS target
USING (VALUES
    (1, N'Minor Seminary', 0), (2, N'Philosophy', 0), (3, N'Regency', 0), (4, N'Theology', 0), (5, N'Postulancy', 0), (6, N'Pre-Novitiate', 0), (7, N'Novitiate', 0),
    (8, N'Aspirant', 1), (9, N'Postulant', 1), (10, N'Pre-Novice', 1), (11, N'Novice', 1), (12, N'Professed Sister/Temporary Professed Sister', 1), (13, N'Senior Sister', 1),
    (14, N'Perpetually Professed Sister', 1)
) AS source (Id, Name, IsForWomen)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.IsForWomen <> source.IsForWomen) THEN UPDATE SET Name = source.Name, IsForWomen = source.IsForWomen
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, IsForWomen) VALUES (source.Id, source.Name, source.IsForWomen);
GO

MERGE dbo.EducationLevel AS target
USING (VALUES
    (1, N'Pre Education'), (2, N'Primary Education'), (3, N'Secondary Education'), (4, N'Under Graduation'), (5, N'Post Graduation')
) AS source (Id, Name)
ON target.Id = source.Id
WHEN MATCHED AND target.Name <> source.Name THEN UPDATE SET Name = source.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name) VALUES (source.Id, source.Name);
GO

MERGE dbo.EducationProgram AS target
USING (VALUES
    (1, 4, N'BA Tamil'), (2, 4, N'BA English'), (3, 4, N'BCA'), (4, 4, N'B.Com'), (5, 4, N'BBA'), (6, 4, N'B.Sc Computer'), (7, 4, N'BE'), (8, 4, N'B. Tech'),
    (9, 4, N'B. Arch'), (10, 4, N'Fashion/Interior/Web'), (11, 4, N'Communication/Journalism'), (12, 4, N'Hotel Management'), (13, 4, N'BDS'), (14, 4, N'MBBS'),
    (15, 5, N'Business Administration (MBA)'), (16, 5, N'Master of Arts (MA)'), (17, 5, N'Master Of Science (MSc)'), (18, 5, N'Postgraduate Diploma (PGD)'),
    (19, 5, N'Master of Technology (M.Tech)'), (20, 5, N'PhD'), (21, 5, N'Master of Commerce')
) AS source (Id, EducationLevelId, Name)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.EducationLevelId <> source.EducationLevelId) THEN UPDATE SET Name = source.Name, EducationLevelId = source.EducationLevelId
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, EducationLevelId, Name) VALUES (source.Id, source.EducationLevelId, source.Name);
GO
