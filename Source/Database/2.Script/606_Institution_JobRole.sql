-- Institutions, phase IN0 (Doc/Migration/Institution/README.md decisions IN11, IN32 and section 5.3): the schema Institution (the portal's own objects) and the job roles each
-- institution keeps for itself.
--   Institution (schema)           created here; the portal service's menu, rights and procedures join it in phase IN2.
--   Institution.JobRoleTemplate    the starter job roles of each institution type (fixed, seeded with MERGE): copied into Institution.JobRole when an institution is created
--                                  (dbo.usp_Institution_Manage action 1, dbo.usp_InstitutionImport_Manage action 2). SystemCode is fixed and survives a rename, so other modules can
--                                  rely on it (for example the head of the institution). Every type also gets Board Chair, Board Member, Finance Officer, Secretary, Staff, Other.
--   Institution.JobRole            an institution's own positions (IN32): name unique per institution among the live rows, a category (dbo.InstitutionRoleCategory), the system code
--                                  of a seeded role (NULL for a role the institution added), display order, active flag. A role held by a current staff row is never deleted, only
--                                  deactivated (the portal procedure, phase IN3).
-- Indexes: the unique name and the unique system code per institution (live rows), the list by institution, the category.
-- Depends on: 604_dbo_InstitutionLookups.sql, 605_dbo_Institution.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF SCHEMA_ID(N'Institution') IS NULL
    EXEC (N'CREATE SCHEMA Institution AUTHORIZATION dbo');
GO

IF OBJECT_ID(N'Institution.JobRoleTemplate', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.JobRoleTemplate
    (
        InstitutionTypeId int           NOT NULL,
        SystemCode        nvarchar(30)  NOT NULL,
        Name              nvarchar(100) NOT NULL,
        RoleCategoryId    int           NOT NULL,
        DisplayOrder      int           NOT NULL,
        CONSTRAINT PK_JobRoleTemplate PRIMARY KEY CLUSTERED (InstitutionTypeId, SystemCode),
        CONSTRAINT FK_JobRoleTemplate_InstitutionType FOREIGN KEY (InstitutionTypeId) REFERENCES dbo.InstitutionType (Id),
        CONSTRAINT FK_JobRoleTemplate_RoleCategory FOREIGN KEY (RoleCategoryId) REFERENCES dbo.InstitutionRoleCategory (Id)
    );
    CREATE INDEX IX_JobRoleTemplate_RoleCategoryId ON Institution.JobRoleTemplate (RoleCategoryId);
END
GO

-- The roles of each type (Code, Name, Category, Order), then the roles every type gets.
DECLARE @Typed TABLE (TypeId int NOT NULL, Code nvarchar(30) NOT NULL, Name nvarchar(100) NOT NULL, CategoryId int NOT NULL, SortOrder int NOT NULL, PRIMARY KEY (TypeId, Code));
INSERT INTO @Typed (TypeId, Code, Name, CategoryId, SortOrder) VALUES
    -- 1 Elementary School, 2 High School
    (1, N'PRINCIPAL', N'Principal', 1, 1), (1, N'VICE_PRINCIPAL', N'Vice Principal', 2, 2), (1, N'TEACHER', N'Teacher', 3, 3), (1, N'CHAPLAIN', N'Chaplain', 5, 4),
    (2, N'PRINCIPAL', N'Principal', 1, 1), (2, N'VICE_PRINCIPAL', N'Vice Principal', 2, 2), (2, N'TEACHER', N'Teacher', 3, 3), (2, N'COUNSELOR', N'Counselor', 3, 4),
    (2, N'CHAPLAIN', N'Chaplain', 5, 5),
    -- 3 College / University
    (3, N'PRESIDENT', N'President', 1, 1), (3, N'VICE_PRESIDENT', N'Vice President', 2, 2), (3, N'DEAN', N'Dean', 3, 3), (3, N'FACULTY', N'Faculty', 3, 4),
    (3, N'CAMPUS_MINISTER', N'Campus Minister', 5, 5),
    -- 4 Hospital, 5 Clinic / Health Center
    (4, N'PRESIDENT', N'President', 1, 1), (4, N'ADMINISTRATOR', N'Administrator', 2, 2), (4, N'PHYSICIAN', N'Physician', 4, 3), (4, N'NURSE', N'Nurse', 4, 4),
    (4, N'CHAPLAIN', N'Chaplain', 5, 5),
    (5, N'DIRECTOR', N'Director', 1, 1), (5, N'PHYSICIAN', N'Physician', 4, 2), (5, N'NURSE', N'Nurse', 4, 3), (5, N'CHAPLAIN', N'Chaplain', 5, 4),
    -- 6 Home For The Aged, 7 Children's Home, 8 Social Service Center
    (6, N'ADMINISTRATOR', N'Administrator', 1, 1), (6, N'NURSE', N'Nurse', 4, 2), (6, N'CAREGIVER', N'Caregiver', 4, 3), (6, N'CHAPLAIN', N'Chaplain', 5, 4),
    (7, N'DIRECTOR', N'Director', 1, 1), (7, N'CAREGIVER', N'Caregiver', 4, 2), (7, N'SOCIAL_WORKER', N'Social Worker', 3, 3), (7, N'CHAPLAIN', N'Chaplain', 5, 4),
    (8, N'DIRECTOR', N'Director', 1, 1), (8, N'PROGRAM_MANAGER', N'Program Manager', 2, 2), (8, N'SOCIAL_WORKER', N'Social Worker', 3, 3),
    -- 9 Retreat House, 10 Campus Ministry
    (9, N'DIRECTOR', N'Director', 1, 1), (9, N'RETREAT_LEADER', N'Retreat Leader', 5, 2), (9, N'CHAPLAIN', N'Chaplain', 5, 3),
    (10, N'DIRECTOR', N'Director', 1, 1), (10, N'CAMPUS_MINISTER', N'Campus Minister', 5, 2), (10, N'CHAPLAIN', N'Chaplain', 5, 3),
    -- 11 Cemetery, 12 Enterprise / Company
    (11, N'DIRECTOR', N'Director', 1, 1), (11, N'GROUNDSKEEPER', N'Groundskeeper', 9, 2),
    (12, N'PRESIDENT', N'President', 1, 1), (12, N'MANAGER', N'Manager', 2, 2),
    -- 13 Religious Education Center, 14 Other
    (13, N'DIRECTOR', N'Director Of Religious Education', 1, 1), (13, N'CATECHIST', N'Catechist', 3, 2),
    (14, N'DIRECTOR', N'Director', 1, 1);

INSERT INTO @Typed (TypeId, Code, Name, CategoryId, SortOrder)
SELECT t.Id, c.Code, c.Name, c.CategoryId, c.SortOrder
FROM dbo.InstitutionType AS t
CROSS JOIN (VALUES (N'BOARD_CHAIR', N'Board Chair', 8, 20), (N'BOARD_MEMBER', N'Board Member', 8, 21), (N'FINANCE_OFFICER', N'Finance Officer', 7, 22),
                   (N'SECRETARY', N'Secretary', 6, 23), (N'STAFF', N'Staff', 9, 24), (N'OTHER', N'Other', 10, 25)) AS c (Code, Name, CategoryId, SortOrder);

MERGE Institution.JobRoleTemplate AS target
USING @Typed AS source
ON target.InstitutionTypeId = source.TypeId AND target.SystemCode = source.Code
WHEN MATCHED AND (target.Name <> source.Name OR target.RoleCategoryId <> source.CategoryId OR target.DisplayOrder <> source.SortOrder) THEN
    UPDATE SET Name = source.Name, RoleCategoryId = source.CategoryId, DisplayOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (InstitutionTypeId, SystemCode, Name, RoleCategoryId, DisplayOrder) VALUES (source.TypeId, source.Code, source.Name, source.CategoryId, source.SortOrder)
WHEN NOT MATCHED BY SOURCE THEN DELETE;
GO

IF OBJECT_ID(N'Institution.JobRole', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.JobRole
    (
        Id             int           IDENTITY (1, 1) NOT NULL,
        InstitutionId  int           NOT NULL,
        Name           nvarchar(100) NOT NULL,
        RoleCategoryId int           NOT NULL,
        SystemCode     nvarchar(30)  NULL,
        DisplayOrder   int           NOT NULL CONSTRAINT DF_JobRole_DisplayOrder DEFAULT (0),
        IsActive       bit           NOT NULL CONSTRAINT DF_JobRole_IsActive DEFAULT (1),
        IsDeleted      bit           NOT NULL CONSTRAINT DF_JobRole_IsDeleted DEFAULT (0),
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_JobRole_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int           NULL,
        UpdatedAt      datetime2(3)  NULL,
        CONSTRAINT PK_JobRole PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_JobRole_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_JobRole_RoleCategory FOREIGN KEY (RoleCategoryId) REFERENCES dbo.InstitutionRoleCategory (Id)
    );
    CREATE UNIQUE INDEX UX_JobRole_InstitutionId_Name ON Institution.JobRole (InstitutionId, Name) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_JobRole_InstitutionId_SystemCode ON Institution.JobRole (InstitutionId, SystemCode) WHERE SystemCode IS NOT NULL AND IsDeleted = 0;
    CREATE INDEX IX_JobRole_List ON Institution.JobRole (InstitutionId, DisplayOrder) INCLUDE (Name, RoleCategoryId, SystemCode, IsActive) WHERE IsDeleted = 0;
    CREATE INDEX IX_JobRole_RoleCategoryId ON Institution.JobRole (RoleCategoryId);
END
GO
