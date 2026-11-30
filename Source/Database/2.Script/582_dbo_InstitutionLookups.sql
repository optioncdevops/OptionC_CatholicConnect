-- Institutions, phase IN0 (Doc/Migration/Institution/README.md decisions IN7, IN32 and section 5.1): the fixed lookups of the institution register. Every object is in dbo
-- (IN11: the register is read by the Diocese, Parish and Congregation services); ids are fixed and seeded with MERGE.
--   dbo.InstitutionType            the 14 types of IN7 (no Seminary: owner 2026-11-27, IN18 changed; the seminary record belongs to the Seminary module):
--                                  1 Elementary School, 2 High School, 3 College / University, 4 Hospital, 5 Clinic / Health Center, 6 Home For The Aged, 7 Children's Home,
--                                  8 Social Service Center, 9 Retreat House, 10 Campus Ministry, 11 Cemetery, 12 Enterprise / Company, 13 Religious Education Center, 14 Other.
--   dbo.InstitutionRoleCategory    the job role categories of IN32: 1 Head, 2 Deputy Head, 3 Faculty / Professional, 4 Clinical, 5 Pastoral, 6 Administration, 7 Finance,
--                                  8 Board, 9 Support Staff, 10 Other. Each institution's own job roles (Institution.JobRole, script 584) belong to one category.
--   dbo.InstitutionDocumentType    1 Charter / Articles, 2 Bishop's Recognition, 3 Sponsorship Agreement, 4 Licence, 5 Accreditation Certificate, 6 Other (README section 9 default).
-- No procedure, no list: no plan check. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.InstitutionType', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InstitutionType
    (
        Id        int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_InstitutionType_IsActive DEFAULT (1),
        CONSTRAINT PK_InstitutionType PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE dbo.InstitutionType AS target
USING (VALUES
    (1, N'Elementary School', 1), (2, N'High School', 2), (3, N'College / University', 3), (4, N'Hospital', 4), (5, N'Clinic / Health Center', 5),
    (6, N'Home For The Aged', 6), (7, N'Children''s Home', 7), (8, N'Social Service Center', 8), (9, N'Retreat House', 9), (10, N'Campus Ministry', 10),
    (11, N'Cemetery', 11), (12, N'Enterprise / Company', 12), (13, N'Religious Education Center', 13), (14, N'Other', 14)
) AS source (Id, Name, SortOrder)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.SortOrder <> source.SortOrder) THEN UPDATE SET Name = source.Name, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (source.Id, source.Name, source.SortOrder);
GO

IF OBJECT_ID(N'dbo.InstitutionRoleCategory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InstitutionRoleCategory
    (
        Id        int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_InstitutionRoleCategory_IsActive DEFAULT (1),
        CONSTRAINT PK_InstitutionRoleCategory PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE dbo.InstitutionRoleCategory AS target
USING (VALUES
    (1, N'Head', 1), (2, N'Deputy Head', 2), (3, N'Faculty / Professional', 3), (4, N'Clinical', 4), (5, N'Pastoral', 5),
    (6, N'Administration', 6), (7, N'Finance', 7), (8, N'Board', 8), (9, N'Support Staff', 9), (10, N'Other', 10)
) AS source (Id, Name, SortOrder)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.SortOrder <> source.SortOrder) THEN UPDATE SET Name = source.Name, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (source.Id, source.Name, source.SortOrder);
GO

IF OBJECT_ID(N'dbo.InstitutionDocumentType', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InstitutionDocumentType
    (
        Id        int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_InstitutionDocumentType_IsActive DEFAULT (1),
        CONSTRAINT PK_InstitutionDocumentType PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE dbo.InstitutionDocumentType AS target
USING (VALUES
    (1, N'Charter / Articles', 1), (2, N'Bishop''s Recognition', 2), (3, N'Sponsorship Agreement', 3), (4, N'Licence', 4), (5, N'Accreditation Certificate', 5), (6, N'Other', 6)
) AS source (Id, Name, SortOrder)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.SortOrder <> source.SortOrder) THEN UPDATE SET Name = source.Name, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (source.Id, source.Name, source.SortOrder);
GO
