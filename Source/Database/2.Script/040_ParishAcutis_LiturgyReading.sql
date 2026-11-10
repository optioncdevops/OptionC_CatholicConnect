-- ParishAcutis.LiturgyReading: the daily liturgy readings of the Acutis portal (Doc/Migration/ParishAcutis/MAPPING.md rows 6.1 to 6.5, decisions D-C1, D-C2, D-C6 to D-C8; phase 6).
-- Replaces the legacy optionccom_chms.dbo.LiturgyCalendarDetails: a heap with no key and no index, varchar (not Unicode) text, a smalldatetime date filled from a varchar,
-- no audit columns filled, no duplicate-date check on update. The legacy table has 0 rows: this table starts empty.
--   LiturgyId      int IDENTITY, primary key (PK_LiturgyReading).
--   LiturgyDate    date NOT NULL: the day of the reading (no time part, no time zone); one reading per day among the rows that are not deleted (UX_LiturgyReading_LiturgyDate).
--   LiturgyTitle   nvarchar(500) NOT NULL: free text (the legacy form refused digits and punctuation: not carried).
--   FirstReading, Alleluia, Gospel nvarchar(max) NOT NULL: the mandatory set of the legacy page and template (decision D-C8; the owner may relax Alleluia for Lent later, which is
--                  a one-line ALTER COLUMN ... NULL in a new script and a validator change).
--   Psalms, SecondReading, DayOfSpecial, Notes nvarchar(max) NULL: optional; the procedure stores an empty value as NULL.
--   IsDeleted      bit NOT NULL DEFAULT 0: soft delete (the legacy delete was a stub in the UI); a deleted day can be entered again.
--   CreatedBy, CreatedAt, UpdatedBy, UpdatedAt: audit columns stamped by ParishAcutis.usp_LiturgyReading_Manage from the signed-in user (the legacy stamped none).
-- Dropped legacy columns: IsActive (never read), and the stray CalendarId, ParishId, Obligation, BibleVerses of the look-alike tables.
-- Indexes (all filtered on IsDeleted = 0; the plan check on 100,000 rows is the phase 6 TEST.md case DB-1):
--   UX_LiturgyReading_LiturgyDate (LiturgyDate) INCLUDE (LiturgyTitle)   the unique "one reading per date" rule (also the last line of defence against two concurrent saves), the
--                                                                        calendar window (id, date, title: a range seek that reads nothing else) and the list sorted by date.
--   IX_LiturgyReading_ListTitle   (LiturgyTitle, LiturgyId) INCLUDE (LiturgyDate)   the list sorted by title (stable pages: the identifier is in the key) and the title search by prefix.
-- No other index: a foreign key does not exist (the audit users are plain columns, as in the other ParishAcutis tables), and the long text columns are only read by key.
-- Depends on: 001_dbo_Schemas.sql (the ParishAcutis schema). Safe to run more than once. Run with sqlcmd -I (QUOTED_IDENTIFIER ON is required by the filtered indexes).

IF OBJECT_ID(N'ParishAcutis.LiturgyReading', N'U') IS NULL
BEGIN
    CREATE TABLE ParishAcutis.LiturgyReading
    (
        LiturgyId    int           IDENTITY (1, 1) NOT NULL,
        LiturgyDate  date          NOT NULL,
        LiturgyTitle nvarchar(500) NOT NULL,
        FirstReading nvarchar(max) NOT NULL,
        Psalms       nvarchar(max) NULL,
        SecondReading nvarchar(max) NULL,
        Alleluia     nvarchar(max) NOT NULL,
        Gospel       nvarchar(max) NOT NULL,
        DayOfSpecial nvarchar(max) NULL,
        Notes        nvarchar(max) NULL,
        IsDeleted    bit           NOT NULL CONSTRAINT DF_LiturgyReading_IsDeleted DEFAULT (0),
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_LiturgyReading_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_LiturgyReading PRIMARY KEY CLUSTERED (LiturgyId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_LiturgyReading_LiturgyDate' AND object_id = OBJECT_ID(N'ParishAcutis.LiturgyReading'))
    CREATE UNIQUE INDEX UX_LiturgyReading_LiturgyDate ON ParishAcutis.LiturgyReading (LiturgyDate) INCLUDE (LiturgyTitle) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_LiturgyReading_ListTitle' AND object_id = OBJECT_ID(N'ParishAcutis.LiturgyReading'))
    CREATE INDEX IX_LiturgyReading_ListTitle ON ParishAcutis.LiturgyReading (LiturgyTitle, LiturgyId) INCLUDE (LiturgyDate) WHERE IsDeleted = 0;
GO
