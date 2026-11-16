-- Copy of 073_dbo_ManagementRole.sql of branch origin/rea_diocese (Parish Portal phase 4), kept under this branch's next free number so that a database built from this branch
-- alone has the shared list of office-bearer roles (dbo.ManagementRole, the legacy dbo.ManagementRoles ids). Every statement is guarded (IF OBJECT_ID ... IS NULL, MERGE), so
-- running this and the original in either order, or twice, is safe; on the shared development database it is a no-op. At the merge of the two branches one file is dropped.
-- The office-bearer roles of an institution, council, association or group (Doc/Migration/ParishPortal/MAPPING.md row 4.10, phase 4 step C; decision P27).
-- Re-seeded with the legacy ids of optionccom_chms dbo.ManagementRoles (decision D3: the lookup lists keep their ids, the data does not move). Ids 1 to 8 are the
-- global legacy rows; the legacy row 9 "Coordinator's Role" belonged to one diocese (test data) and is not seeded. Two legacy spellings are corrected
-- ("Tresurer", "Asst.Secretary"). A dbo table because the councils and associations of the Diocese portal use the same list.
-- Depends on: 001_dbo_Schemas.sql. Safe to run more than once. Run with sqlcmd -I.

IF OBJECT_ID(N'dbo.ManagementRole', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ManagementRole
    (
        Id        int          NOT NULL,
        Name      nvarchar(50) NOT NULL,
        SortOrder int          NOT NULL,
        IsActive  bit          NOT NULL CONSTRAINT DF_ManagementRole_IsActive DEFAULT (1),
        CONSTRAINT PK_ManagementRole PRIMARY KEY CLUSTERED (Id)
    );
END
GO

MERGE dbo.ManagementRole AS target
USING (VALUES
    (1, N'Director', 1),
    (2, N'President', 2),
    (3, N'Vice President', 3),
    (4, N'Coordinator', 4),
    (5, N'Secretary', 5),
    (6, N'Assistant Secretary', 6),
    (7, N'Treasurer', 7),
    (8, N'Member', 8)
) AS source (Id, Name, SortOrder)
ON target.Id = source.Id
WHEN MATCHED AND (target.Name <> source.Name OR target.SortOrder <> source.SortOrder) THEN UPDATE SET Name = source.Name, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, SortOrder) VALUES (source.Id, source.Name, source.SortOrder);
GO
