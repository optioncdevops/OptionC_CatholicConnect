-- The lookups of the people forms (Doc/Migration/ParishPortal/MAPPING.md section 3, phase 3): the name prefixes, blood groups and ethnicities
-- are shared by the member, staff and religious forms of every portal, so they are dbo tables; the relationship of a member to the head of the
-- family is a Parish table. Re-seeded with the legacy ids of dbo.Prefixes, dbo.BloodGroups, dbo.Ethnicity and Parish.FamilyRelationshipTypes
-- of optionccom_chms (decision D3: the lookup lists keep their ids, the data does not move). No identity: the ids are the legacy ones.
-- Depends on: 001_dbo_Schemas.sql. Safe to run more than once. Run with sqlcmd -I.

IF OBJECT_ID(N'dbo.Prefix', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Prefix
    (
        Id       int          NOT NULL,
        Name     nvarchar(50) NOT NULL,
        IsActive bit          NOT NULL CONSTRAINT DF_Prefix_IsActive DEFAULT (1),
        CONSTRAINT PK_Prefix PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.BloodGroup', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BloodGroup
    (
        Id       int          NOT NULL,
        Code     nvarchar(5)  NOT NULL,
        Name     nvarchar(20) NOT NULL,
        IsActive bit          NOT NULL CONSTRAINT DF_BloodGroup_IsActive DEFAULT (1),
        CONSTRAINT PK_BloodGroup PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF OBJECT_ID(N'dbo.Ethnicity', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Ethnicity
    (
        Id       int          NOT NULL,
        Name     nvarchar(50) NOT NULL,
        IsActive bit          NOT NULL CONSTRAINT DF_Ethnicity_IsActive DEFAULT (1),
        CONSTRAINT PK_Ethnicity PRIMARY KEY CLUSTERED (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.RelationshipType', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.RelationshipType
    (
        Id       int          NOT NULL,
        Name     nvarchar(50) NOT NULL,
        IsActive bit          NOT NULL CONSTRAINT DF_RelationshipType_IsActive DEFAULT (1),
        CONSTRAINT PK_RelationshipType PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE dbo.Prefix AS target
USING (VALUES
    (1, N'Miss'), (2, N'Mrs.'), (3, N'Mr.'), (4, N'Fr.'), (5, N'Sr.'), (6, N'Ms.'), (7, N'Dr.'), (8, N'Br.'), (9, N'Dcn.'), (10, N'Col.'),
    (11, N'Lt Col.'), (12, N'Maj.'), (13, N'Capt.'), (14, N'Lt.'), (15, N'Sgt.'), (16, N'Airman'), (17, N'Cpl.'), (18, N'Pas.'), (19, N'Rev.'),
    (20, N'Bisp.'), (21, N'Most Rev.'), (22, N'Very Rev.'), (23, N'Rev Sr.')
) AS source (Id, Name)
ON target.Id = source.Id
WHEN MATCHED AND target.Name <> source.Name THEN UPDATE SET Name = source.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name) VALUES (source.Id, source.Name);
GO

MERGE dbo.BloodGroup AS target
USING (VALUES
    (1, N'A+', N'A Positive'), (2, N'A-', N'A Negative'), (3, N'B+', N'B Positive'), (4, N'B-', N'B Negative'),
    (5, N'AB+', N'AB Positive'), (6, N'AB-', N'AB Negative'), (7, N'O+', N'O Positive'), (8, N'O-', N'O Negative')
) AS source (Id, Code, Name)
ON target.Id = source.Id
WHEN MATCHED AND (target.Code <> source.Code OR target.Name <> source.Name) THEN UPDATE SET Code = source.Code, Name = source.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Code, Name) VALUES (source.Id, source.Code, source.Name);
GO

MERGE dbo.Ethnicity AS target
USING (VALUES
    (1, N'Caucasian'), (2, N'Black'), (3, N'Asian'), (4, N'Hispanic'), (5, N'American Indian/Native Alaskan'), (6, N'Native Hawaiian/Pacific Islander'),
    (7, N'Multi Racial'), (8, N'Native American'), (9, N'African'), (10, N'Chinese'), (11, N'Filipino'), (12, N'Hawaiian'), (13, N'Part Hawaiian'),
    (14, N'Japanese'), (15, N'Korean'), (16, N'Portuguese'), (17, N'Spanish, Cuban, Mex., P.R.'), (18, N'Samoan'), (19, N'Other'), (20, N'Indo-Chinese'),
    (21, N'Tongan'), (22, N'Pacific Islander'), (23, N'Unknown'), (24, N'White'), (25, N'Vietnamese'), (26, N'Nigerian'), (27, N'Middle Eastern')
) AS source (Id, Name)
ON target.Id = source.Id
WHEN MATCHED AND target.Name <> source.Name THEN UPDATE SET Name = source.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name) VALUES (source.Id, source.Name);
GO

MERGE Parish.RelationshipType AS target
USING (VALUES
    (1, N'Father'), (2, N'Mother'), (3, N'Grandfather'), (4, N'Grandmother'), (5, N'Legal Guardian'), (6, N'Stepfather'), (7, N'Stepmother'),
    (8, N'Son'), (9, N'Unknown'), (10, N'Daughter')
) AS source (Id, Name)
ON target.Id = source.Id
WHEN MATCHED AND target.Name <> source.Name THEN UPDATE SET Name = source.Name
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name) VALUES (source.Id, source.Name);
GO
