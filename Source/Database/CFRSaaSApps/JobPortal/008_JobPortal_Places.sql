-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 008: the places and the job categories.
-- Runs on: CFRSaaSApps. Depends on: 002; core.Diocese, core.Parish, core.Organization, core.State (CFR, copied from
--          CFRPortal by its triggers; the Job Portal only reads them).
-- Phase: JP11 steps C2 and C4.
--
-- Views (one place list per kind, with the column names every Job Portal procedure uses; plain views over the CFR
-- tables, expanded by the optimizer):
--   JobPortal.PlaceDiocese  Id, Name, City, StateId, IsDeleted                        (core.Diocese)
--   JobPortal.PlaceParish   Id, DioceseId, Name, City, StateId, MainParishId, IsDeleted (core.Parish)
--   JobPortal.PlaceSchool   Id, DioceseId, ParishId, Name, City, StateName, IsDeleted  (core.Organization: schools and
--                           the other CFR organizations, "School" in the portal; DioceseId falls back to the diocese
--                           of the school's parish)
--   JobPortal.PlaceState    Id, Name                                                   (core.State)
-- Place kinds of the portal (JobAudience, PreferencePlace, talent search): 0 Everyone, 1 Diocese, 3 Parish, 4 School;
-- 2 (deanery) is retired (decision C-D3: CFR has no deanery table).
-- Table:
--   JobPortal.JobCategory   Id, Name, SortOrder, IsActive: the categories of a job, seeded with the ids and names of
--                           optionccom_parish dbo.InstitutionRoleCategory so nothing in the API changes (insert-only MERGE).
-- =====================================================================================================================
SET NOCOUNT ON;

IF SCHEMA_ID(N'JobPortal') IS NULL
    THROW 50001, N'Run script 002 first: schema JobPortal was not found.', 1;
GO

CREATE OR ALTER VIEW JobPortal.PlaceDiocese
AS
SELECT d.DioceseId AS Id, d.DioceseName AS Name, d.City, d.StateId, d.IsDeleted
FROM core.Diocese AS d;
GO

CREATE OR ALTER VIEW JobPortal.PlaceParish
AS
SELECT p.ParishId AS Id, p.DioceseId, p.ParishName AS Name, p.City, p.StateId, p.MainParishId, p.IsDeleted
FROM core.Parish AS p;
GO

CREATE OR ALTER VIEW JobPortal.PlaceSchool
AS
SELECT o.ID AS Id, COALESCE(o.DioceseId, p.DioceseId) AS DioceseId, o.ParishId, ISNULL(o.OrgName, N'') AS Name, o.City, o.OrgState AS StateName, o.IsDeleted
FROM core.Organization AS o
LEFT JOIN core.Parish AS p ON p.ParishId = o.ParishId;        -- a school with a parish but no diocese of its own is in its parish's diocese
GO

CREATE OR ALTER VIEW JobPortal.PlaceState
AS
SELECT s.StateId AS Id, s.StateName AS Name
FROM core.State AS s;
GO

IF OBJECT_ID(N'JobPortal.JobCategory', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.JobCategory
    (
        Id        int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_JobCategory_IsActive DEFAULT (1),
        CONSTRAINT PK_JobCategory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UX_JobCategory_Name UNIQUE (Name)
    );
END;
GO

MERGE JobPortal.JobCategory AS t
USING (VALUES
    (1, N'Head', 1, 1),
    (2, N'Deputy Head', 2, 1),
    (3, N'Faculty / Professional', 3, 1),
    (4, N'Clinical', 4, 1),
    (5, N'Pastoral', 5, 1),
    (6, N'Administration', 6, 1),
    (7, N'Finance', 7, 1),
    (8, N'Board', 8, 1),
    (9, N'Support Staff', 9, 1),
    (10, N'Other', 10, 1)
) AS s (Id, Name, SortOrder, IsActive)
   ON t.Id = s.Id
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder, IsActive) VALUES (s.Id, s.Name, s.SortOrder, s.IsActive);
GO

SELECT (SELECT COUNT(*) FROM JobPortal.PlaceDiocese) AS Dioceses, (SELECT COUNT(*) FROM JobPortal.PlaceParish) AS Parishes,
       (SELECT COUNT(*) FROM JobPortal.PlaceSchool) AS Schools, (SELECT COUNT(*) FROM JobPortal.JobCategory) AS JobCategories;
GO
