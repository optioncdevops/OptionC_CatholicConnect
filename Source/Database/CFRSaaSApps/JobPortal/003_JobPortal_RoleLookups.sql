-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 003: who may post, and the audience groups, from the CFR (product, role) pairs.
-- Runs on: CFRSaaSApps. Depends on: 002 (schema JobPortal), core.Product.
-- Phase: JP11 step C1. Owner decision 2026-12-17 (C-Q2): posters are SMS Administrator and Staff, OptionC Diocese and
--        OptionC Parish users; the groups are one per SMS role plus Diocese Staff and Parish Staff (role groups only,
--        no Ministry body or Congregation groups any more).
--
-- Objects:
--   JobPortal.PosterRole        (ProductId, RoleId, UnitKind): a user whose CFR product row has this product and role,
--                               at a place of this kind, may post jobs for that place once the place holds an active
--                               Job Portal licence. UnitKind 1 diocese, 2 parish, 3 school (CFR OrgEntityType 2, 3, 1).
--   JobPortal.AudienceGroupKind (Id, Name, TreatAsMinor, IsActive, SortOrder): the groups a poster may narrow a job to.
--                               TreatAsMinor = 1: a member with no date of birth in CFR counts as under 18 (Student).
--   JobPortal.AudienceGroupRole (GroupKindId, ProductId, RoleId): the (product, role) pairs that make a user a member.
-- CFR role ids (CFRPortal core.ProductRole): OptionC SMS 2 Parent, 3 Student, 4 Staff, 5 Volunteer, 9 Administrator;
-- OptionC Diocese and OptionC Parish users carry RoleId 9.
-- Seed rows: insert-only MERGE, a row changed later is not overwritten.
-- =====================================================================================================================
SET NOCOUNT ON;

IF SCHEMA_ID(N'JobPortal') IS NULL
    THROW 50001, N'Run script 002 first: schema JobPortal was not found.', 1;
GO

IF OBJECT_ID(N'JobPortal.PosterRole', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.PosterRole
    (
        Id        int              IDENTITY(1, 1) NOT NULL,
        ProductId uniqueidentifier NOT NULL,
        RoleId    int              NOT NULL,
        UnitKind  tinyint          NOT NULL,
        CONSTRAINT PK_PosterRole PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UX_PosterRole_Product_Role_Unit UNIQUE (ProductId, RoleId, UnitKind),
        CONSTRAINT CK_PosterRole_UnitKind CHECK (UnitKind BETWEEN 1 AND 3)
    );
END;
GO

IF OBJECT_ID(N'JobPortal.AudienceGroupKind', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.AudienceGroupKind
    (
        Id           tinyint       NOT NULL,
        Name         nvarchar(100) NOT NULL,
        TreatAsMinor bit           NOT NULL CONSTRAINT DF_AudienceGroupKind_TreatAsMinor DEFAULT (0),
        IsActive     bit           NOT NULL CONSTRAINT DF_AudienceGroupKind_IsActive DEFAULT (1),
        SortOrder    int           NOT NULL,
        CONSTRAINT PK_AudienceGroupKind PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT UX_AudienceGroupKind_Name UNIQUE (Name)
    );
END;
GO

IF OBJECT_ID(N'JobPortal.AudienceGroupRole', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.AudienceGroupRole
    (
        GroupKindId tinyint          NOT NULL,
        ProductId   uniqueidentifier NOT NULL,
        RoleId      int              NOT NULL,
        CONSTRAINT PK_AudienceGroupRole PRIMARY KEY CLUSTERED (GroupKindId, ProductId, RoleId),
        CONSTRAINT FK_AudienceGroupRole_AudienceGroupKind FOREIGN KEY (GroupKindId) REFERENCES JobPortal.AudienceGroupKind (Id)
    );
    -- membership is looked up from the user's (product, role) pair
    CREATE UNIQUE NONCLUSTERED INDEX UX_AudienceGroupRole_Product_Role ON JobPortal.AudienceGroupRole (ProductId, RoleId, GroupKindId);
END;
GO

DECLARE @Sms     uniqueidentifier = '76A16B35-64BF-46A4-B019-6722319611BA',   -- OptionC SMS
        @Diocese uniqueidentifier = 'AEB14E6D-03CC-4DEE-ADDA-5B0076E124DF',   -- OptionC Diocese
        @Parish  uniqueidentifier = '3AD13BD7-B241-4D78-A49E-5FE7E87854CF';   -- OptionC Parish

MERGE JobPortal.PosterRole AS t
USING (VALUES (@Diocese, 9, CAST(1 AS tinyint)),     -- diocese administrator posts for the diocese
              (@Parish,  9, CAST(2 AS tinyint)),     -- parish administrator posts for the parish
              (@Sms,     9, CAST(3 AS tinyint)),     -- school administrator posts for the school
              (@Sms,     4, CAST(3 AS tinyint)))     -- school staff posts for the school
      AS s (ProductId, RoleId, UnitKind)
   ON t.ProductId = s.ProductId AND t.RoleId = s.RoleId AND t.UnitKind = s.UnitKind
WHEN NOT MATCHED BY TARGET THEN INSERT (ProductId, RoleId, UnitKind) VALUES (s.ProductId, s.RoleId, s.UnitKind);

MERGE JobPortal.AudienceGroupKind AS t
USING (VALUES (CAST(1 AS tinyint), N'Parent',               CAST(0 AS bit), 1),
              (CAST(2 AS tinyint), N'Student',              CAST(1 AS bit), 2),
              (CAST(3 AS tinyint), N'School Staff',         CAST(0 AS bit), 3),
              (CAST(4 AS tinyint), N'Volunteer',            CAST(0 AS bit), 4),
              (CAST(5 AS tinyint), N'School Administrator', CAST(0 AS bit), 5),
              (CAST(6 AS tinyint), N'Diocese Staff',        CAST(0 AS bit), 6),
              (CAST(7 AS tinyint), N'Parish Staff',         CAST(0 AS bit), 7))
      AS s (Id, Name, TreatAsMinor, SortOrder)
   ON t.Id = s.Id
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, TreatAsMinor, SortOrder) VALUES (s.Id, s.Name, s.TreatAsMinor, s.SortOrder);

MERGE JobPortal.AudienceGroupRole AS t
USING (VALUES (CAST(1 AS tinyint), @Sms, 2),
              (CAST(2 AS tinyint), @Sms, 3),
              (CAST(3 AS tinyint), @Sms, 4),
              (CAST(4 AS tinyint), @Sms, 5),
              (CAST(5 AS tinyint), @Sms, 9),
              (CAST(6 AS tinyint), @Diocese, 9),
              (CAST(7 AS tinyint), @Parish, 9))
      AS s (GroupKindId, ProductId, RoleId)
   ON t.GroupKindId = s.GroupKindId AND t.ProductId = s.ProductId AND t.RoleId = s.RoleId
WHEN NOT MATCHED BY TARGET THEN INSERT (GroupKindId, ProductId, RoleId) VALUES (s.GroupKindId, s.ProductId, s.RoleId);
GO

SELECT (SELECT COUNT(*) FROM JobPortal.PosterRole) AS PosterRoles, (SELECT COUNT(*) FROM JobPortal.AudienceGroupKind) AS GroupKinds,
       (SELECT COUNT(*) FROM JobPortal.AudienceGroupRole) AS GroupRoles;
GO
