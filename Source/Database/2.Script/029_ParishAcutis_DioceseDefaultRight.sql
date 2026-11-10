-- ParishAcutis.DioceseDefaultRight: the default rights matrix a NEW diocese gets when an Acutis administrator creates it (Doc/Migration/ParishAcutis,
-- phase 3, decision B DEC-3). The legacy copied about 280 template rows with DioceseId = 0 in nine statements; Diocese.ModuleRight cannot hold such a
-- template (its DioceseId is a foreign key), so the template is this small table and ParishAcutis.usp_Diocese_Manage copies it with one
-- set-based INSERT ... SELECT inside the creation transaction.
--   RoleId       dbo.Role.Id (FK). The roles of the legacy template: 1 Admin, 4 Bishop, 5 Vicar General, 6 Pastor (the legacy copied the role-1
--                rights), 7 Staff, 8 Religious Men, 9 Religious Women, 35 Seminarian: Read/Write; 11 Associate Pastor, 12 Assistant Pastor: Read Only.
--                (The legacy inserted the role-35 rights twice, with the values 1 and 11; 11 was an error and is not carried.)
--   FeatureId    Diocese.ModuleFeature.Id (FK): every feature that has a route (34 rows of the seed in 008; sections and groups need no right).
--   AccessRight  1 Read/Write, 2 Read Only (the values of Diocese.ModuleRight.AccessRight; a Deny is "no row").
-- The matrix for role 1 is the one 1.GoLiveScript/001 gives the first diocese administrator (Read/Write on every routed feature). The owner has not
-- confirmed the other roles: they are defaults the diocese administrator changes on the Diocese portal's User Rights screen. A feature added to the
-- Diocese menu later is not in the matrix until a script adds its rows here.
-- Owner: ParishAcutis (the cross-diocese administration writes it; the Diocese service never reads it).
-- Depends on: 004_dbo_Role.sql, 008_Diocese_ModuleFeature.sql, 020_ParishAcutis_ModuleFeature.sql. Safe to run more than once.

IF OBJECT_ID(N'ParishAcutis.DioceseDefaultRight', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.DioceseDefaultRight
    (
        RoleId      int     NOT NULL,
        FeatureId   int     NOT NULL,
        AccessRight tinyint NOT NULL,
        CONSTRAINT PK_DioceseDefaultRight PRIMARY KEY CLUSTERED (RoleId, FeatureId),
        CONSTRAINT FK_DioceseDefaultRight_Role FOREIGN KEY (RoleId) REFERENCES dbo.Role (Id),
        CONSTRAINT FK_DioceseDefaultRight_ModuleFeature FOREIGN KEY (FeatureId) REFERENCES Diocese.ModuleFeature (Id),
        CONSTRAINT CK_DioceseDefaultRight_AccessRight CHECK (AccessRight IN (1, 2))
    );
    CREATE INDEX IX_DioceseDefaultRight_FeatureId ON ParishAcutis.DioceseDefaultRight (FeatureId);
END
GO

INSERT INTO ParishAcutis.DioceseDefaultRight (RoleId, FeatureId, AccessRight)
SELECT r.RoleId, f.Id, r.AccessRight
FROM (VALUES (1, 1), (4, 1), (5, 1), (6, 1), (7, 1), (8, 1), (9, 1), (35, 1), (11, 2), (12, 2)) AS r (RoleId, AccessRight)
CROSS JOIN Diocese.ModuleFeature AS f
WHERE f.RoutePath IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS x WHERE x.RoleId = r.RoleId AND x.FeatureId = f.Id);
GO
