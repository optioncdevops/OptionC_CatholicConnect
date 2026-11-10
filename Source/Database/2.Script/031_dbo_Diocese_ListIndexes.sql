-- dbo.Diocese: the indexes of the cross-diocese list found by the plan check on 100,000 dioceses (ParishAcutis.usp_Diocese_Manage ActionId 5, Doc/Migration/ParishAcutis,
-- phase 3, TEST.md case DB-1). Replaces the three list indexes of script 028 (same names, now covering) and adds the one of the default sort "name".
--   IX_Diocese_ListName          (Name, Id)          INCLUDE (Code, IsClosed)        WHERE IsDeleted = 0   sort "name" (default) and the name search
--   IX_Diocese_ListCode          (Code)              INCLUDE (Name, IsClosed)        WHERE IsDeleted = 0   sort "code" and the code search
--   IX_Diocese_ListStartedOn     (StartedOn)         INCLUDE (Code, Name, IsClosed)  WHERE IsDeleted = 0   sort "startedOn"
--   IX_Diocese_ListEstablishedOn (EstablishedOn)     INCLUDE (Code, Name, IsClosed)  WHERE IsDeleted = 0   sort "establishedOn"
-- Why: (1) UX_Diocese_Name (script 028) is unique, so SQL Server does not put the clustering key Id into its key and cannot deliver the order (Name, Id) that
-- the list needs for stable pages: it scanned the clustered index and sorted all 100,000 rows. IX_Diocese_ListName is non-unique and carries Id in its key.
-- (2) The search is "code or name starts with ..." and the filter is the closed flag: each index INCLUDEs the columns of the other predicates, so a page is
-- read from one narrow index without a key look-up per row (the search on the name took 349 ms with the look-ups). Writes to dbo.Diocese are rare (a
-- diocese is created or renamed by an Acutis administrator), so the extra width costs nothing that matters.
-- The four indexes are re-created with DROP_EXISTING when they exist (script 028 made three of them without the INCLUDE columns).
-- Depends on: 028_dbo_Diocese_AdminUser.sql. Safe to run more than once. Run with sqlcmd -I (QUOTED_IDENTIFIER ON is required by the filtered indexes).

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_ListName' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_ListName ON dbo.Diocese (Name, Id) INCLUDE (Code, IsClosed) WHERE IsDeleted = 0 WITH (DROP_EXISTING = ON);
ELSE
    CREATE INDEX IX_Diocese_ListName ON dbo.Diocese (Name, Id) INCLUDE (Code, IsClosed) WHERE IsDeleted = 0;
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_ListCode' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_ListCode ON dbo.Diocese (Code) INCLUDE (Name, IsClosed) WHERE IsDeleted = 0 WITH (DROP_EXISTING = ON);
ELSE
    CREATE INDEX IX_Diocese_ListCode ON dbo.Diocese (Code) INCLUDE (Name, IsClosed) WHERE IsDeleted = 0;
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_ListStartedOn' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_ListStartedOn ON dbo.Diocese (StartedOn) INCLUDE (Code, Name, IsClosed) WHERE IsDeleted = 0 WITH (DROP_EXISTING = ON);
ELSE
    CREATE INDEX IX_Diocese_ListStartedOn ON dbo.Diocese (StartedOn) INCLUDE (Code, Name, IsClosed) WHERE IsDeleted = 0;
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Diocese_ListEstablishedOn' AND object_id = OBJECT_ID(N'dbo.Diocese'))
    CREATE INDEX IX_Diocese_ListEstablishedOn ON dbo.Diocese (EstablishedOn) INCLUDE (Code, Name, IsClosed) WHERE IsDeleted = 0 WITH (DROP_EXISTING = ON);
ELSE
    CREATE INDEX IX_Diocese_ListEstablishedOn ON dbo.Diocese (EstablishedOn) INCLUDE (Code, Name, IsClosed) WHERE IsDeleted = 0;
GO
