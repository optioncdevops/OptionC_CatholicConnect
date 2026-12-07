-- =============================================================================================================
-- Script      : 737_Institution_StaffTrackingLookups.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN5 item IN5-1 (Doc/Migration/Institution/README.md decision IN29, section 5.5, section 9 item 3): the fixed lookups of the staff
--               tracking, read only by the Institution portal (IN11: schema Institution). Ids are fixed and seeded with MERGE.
--   Institution.CredentialType   the types of a licence or certification (5.5) with the kind each belongs to (CredentialKind 1 Licence, 2 Certification,
--                                3 Catechist / Religion Teacher Certification; NULL = Other, offered for every kind):
--                                1 State Teaching Licence (1), 2 Registered Nurse Licence (1), 3 Licensed Practical Nurse (1), 4 CPR / First Aid (2), 5 Food Safety (2),
--                                6 Catechist Basic (3), 7 Catechist Advanced (3), 8 Master Catechist (3), 9 Other (NULL).
--   Institution.ExitReason       1 Resigned, 2 Retired, 3 Contract Ended, 4 Reassigned By Congregation, 5 Dismissed, 6 Deceased, 7 Other (5.5).
--               The training programme of a safe-environment record and the title of a recognition are free text (5.5 has no list for them).
-- Indexes     : the primary keys only (a few rows each).
-- Depends on  : 621_Institution_JobRole.sql (schema Institution).
-- Re-runnable : yes (IF OBJECT_ID ... IS NULL, MERGE). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Institution.CredentialType', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.CredentialType
    (
        Id             int           NOT NULL,
        Name           nvarchar(100) NOT NULL,
        CredentialKind tinyint       NULL,
        SortOrder      int           NOT NULL,
        IsActive       bit           NOT NULL CONSTRAINT DF_CredentialType_IsActive DEFAULT (1),
        CONSTRAINT PK_CredentialType PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CredentialType_CredentialKind CHECK (CredentialKind IS NULL OR CredentialKind IN (1, 2, 3))
    );
END
GO

MERGE Institution.CredentialType AS target
USING (VALUES
    (1, N'State Teaching Licence', 1, 1), (2, N'Registered Nurse Licence', 1, 2), (3, N'Licensed Practical Nurse', 1, 3), (4, N'CPR / First Aid', 2, 4),
    (5, N'Food Safety', 2, 5), (6, N'Catechist Basic', 3, 6), (7, N'Catechist Advanced', 3, 7), (8, N'Master Catechist', 3, 8), (9, N'Other', NULL, 9)
) AS source (Id, Name, CredentialKind, SortOrder)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR ISNULL(target.CredentialKind, 0) <> ISNULL(source.CredentialKind, 0) OR target.SortOrder <> source.SortOrder) THEN
    UPDATE SET Name = source.Name, CredentialKind = source.CredentialKind, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, CredentialKind, SortOrder) VALUES (source.Id, source.Name, source.CredentialKind, source.SortOrder);
GO

IF OBJECT_ID(N'Institution.ExitReason', N'U') IS NULL
BEGIN
    CREATE TABLE Institution.ExitReason
    (
        Id        int           NOT NULL,
        Name      nvarchar(100) NOT NULL,
        SortOrder int           NOT NULL,
        IsActive  bit           NOT NULL CONSTRAINT DF_ExitReason_IsActive DEFAULT (1),
        CONSTRAINT PK_ExitReason PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE Institution.ExitReason AS target
USING (VALUES
    (1, N'Resigned', 1), (2, N'Retired', 2), (3, N'Contract Ended', 3), (4, N'Reassigned By Congregation', 4), (5, N'Dismissed', 5), (6, N'Deceased', 6), (7, N'Other', 7)
) AS source (Id, Name, SortOrder)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.SortOrder <> source.SortOrder) THEN UPDATE SET Name = source.Name, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (source.Id, source.Name, source.SortOrder);
GO
