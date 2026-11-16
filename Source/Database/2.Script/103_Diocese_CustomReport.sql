-- The custom reports of the Diocese portal (Doc/Migration/DiocesePortal/MAPPING.md row 6.5, phase 9, decision D19). Replace the legacy dbo.CustomReportDetails / dbo.CustomReportDetailsRef /
-- dbo.CustomReportColumns (183 catalogue rows for five report types) with [Parish].[CustomReportDetailsById], [Parish].[SaveCustomReportDetails] and the four dynamic-SQL procedures
-- [Parish].[GetPastorCustomDetails], [GetStaffCustomDetails], [GetFamilyCustomDetails], [GetFamilyandMemberCustomDetails] (sp_executesql over column names read from the catalogue table). The legacy
-- defects are not reproduced: a read by report id without any diocese check (IDOR) and an update / delete of ANY report id that overwrote DioceseId (now every action is limited to the diocese of
-- the token; another diocese's id is "not found"); a cross-tenant export of blood group, addresses, birth dates and sacrament data (the diocese comes from the token); a catalogue join that was not
-- filtered by the report type, so a foreign column id produced an "invalid column" error that was swallowed and an empty set (now such an id is refused before anything is read); dynamic SQL and
-- a whole-table result for the browser (now one typed procedure per run, fixed projection, paged, searched and sorted in SQL); the code built from a COUNT, race-prone (now built from the identity);
-- the name limit of the client (50) and the column (200) that disagreed (now one limit of 100).
-- The report types offered are 4 Pastor, 5 Staff, 6 Religious Men and 7 Religious Women (the legacy Family, Member and Family And Member types belong to the Parish portal: Parish.CustomReport).
-- Tables (schema Diocese: only the Diocese service uses them, rule 0.25):
--   Diocese.CustomReportColumnCatalog  the fixed, server-owned whitelist of columns a report may show, per type: Id (stable, never reused or renumbered: type * 100 + a number), TypeId, Category,
--                                      CategoryOrder, Label, SortOrder, ValueKind (0 text, 1 date, 2 number: how a page right-aligns or formats a cell), IsActive (a column whose data goes away is
--                                      deactivated by a later script, never deleted). Seeded below from the columns the new Diocese.Person / dbo.UserDetails / Diocese.PersonSacrament /
--                                      Diocese.PersonEducation / Diocese.PersonFormation / Diocese.Staff / dbo.ReligiousPerson tables really hold: 55 Pastor columns, 28 Staff columns, 56 columns for each
--                                      of Religious Men and Religious Women.
--   Diocese.CustomReport               Id, DioceseId, TypeId (4 to 7, never changed by an update), Code (computed from the identity, persisted: CR/{PR|SR|RMR|RWR}/DIO-{DioceseId}/{Id}; unique
--                                      per diocese among live rows), Name (100, unique per diocese and type among live rows), Description (500), soft delete, audit columns.
--   Diocese.CustomReportColumn         ReportId, ColumnId (FK to the catalogue), SortOrder; primary key (ReportId, ColumnId).
-- Diocese.usp_CustomReport_Manage (rule 0.25.3): @DioceseId and the audit users always come from the token. @ActionId in ascending order with no gaps:
--   1 = insert (One)       @TypeId (4 to 7), @Name, @Description, @Columns (a JSON array of catalogue column ids, in display order, 1 to 40, each active and of the type, none twice). Result: the new Id,
--                          or -2 a column is not valid, -3 the type is not offered, -99 the name exists for the type in the diocese
--   2 = update (Two)       @Id, @Name, @Description, @Columns. The type never changes. Result: 1, 0 not a live report of the diocese, -2, -99 (the row itself excluded). The columns are replaced
--   3 = delete (Three)     @Id; soft delete. Result: 1, 0
--   4 = get by id (Four)   @Id; two result sets: the row (Id, Code, TypeId, TypeName, Name, Description), then its column ids in display order (ColumnId); both empty when not a live report of the diocese
--   5 = list (Five)        one page (search: prefix of the name or of the code; sort code, name, type, description; Id is the tie-breaker; default code) of Id, Code, TypeId, TypeName, Name,
--                          Description, then TotalCount
--   6 = column catalogue (Six)  @TypeId: the ACTIVE columns of the type (Id, Category, Label, ValueKind) by category and position (a bounded list, returned whole)
-- Diocese.usp_CustomReport_Run (a distinct job, no @ActionId): @DioceseId from the token, @TypeId (4 to 7), @Columns (the JSON array of ids to show, in display order), paging, @Search (prefix of
-- the first or last name), @SortBy (lastName, the default, firstName, email) and @SortDescending. Two result sets: the cells of the page (RowNo, ColumnId, Value: one row per person and chosen column,
-- by RowNo and the position of the column; values are text, dates as yyyy-MM-dd) and TotalCount. A column id that is not an active catalogue column of the type is never read (the service has already
-- refused it; the procedure ignores it again). The people: type 4 the live accounts of the diocese with role 4, 6, 11 or 12; type 5 the live Diocese.Staff rows; types 6 and 7 the live
-- dbo.ReligiousPerson rows of role 8 / 9. No dynamic SQL: every projection is written out and the chosen ids only select among its cells.
-- Depends on: 004_dbo_Role.sql, 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 080_Diocese_Institute.sql, 081_dbo_ReligiousLookups.sql, 082_Diocese_Person.sql, 086_Diocese_Staff.sql, and the Parish portal's
-- dbo.ReligiousPerson (+ Sacrament / Education / Formation, script 072 of origin/rea_diocese; the script stops at the top when it is missing), dbo.Prefix and dbo.BloodGroup (063).
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- Plan check (2026-11-16, shared development database, rolled back; db-plan-101-103.sql, 100,000 custom reports with 300,000 columns, 100,000 pastors, staff and religious people; ms of one
-- steady-state call, scripts through 108): list page 1 41 (version 1 of this script: 307, a scan and sort of 100,000 reports because the default order by the persisted Code was wrapped
-- in a CASE, then still scanned with a second sort key: fixed by scripts 107 and 108), deep page by name 57, sort type 135, search 31, get by id and catalogue under 1. Runs (page of 100,
-- 8 to 10 columns): Pastor 390, Pastor deep page 900 by first name 578, by e-mail 391, search prefix 203; Staff 516 and 593; Religious Men 77; Religious Women deep page 400 266. These
-- are the two reads of the 100,000 accounts of one diocese (the sorted page cut and the count: 3,594 reads each) plus about 20 ms for the cells of the 100 rows; a real diocese has hundreds
-- of pastors and staff. Not improved further: an index of the last name over a role list would be a second index on dbo.UserDetails for one report. No dynamic SQL, no whole-table result.

IF OBJECT_ID(N'dbo.ReligiousPerson', N'U') IS NULL
    THROW 50000, 'dbo.ReligiousPerson is missing: apply script 072_dbo_ReligiousPerson.sql of branch origin/rea_diocese first.', 1;
GO

IF OBJECT_ID(N'Diocese.CustomReportColumnCatalog', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.CustomReportColumnCatalog
    (
        Id            int           NOT NULL,
        TypeId        tinyint       NOT NULL,
        Category      nvarchar(50)  NOT NULL,
        CategoryOrder tinyint       NOT NULL,
        Label         nvarchar(100) NOT NULL,
        SortOrder     smallint      NOT NULL,
        ValueKind     tinyint       NOT NULL CONSTRAINT DF_CustomReportColumnCatalog_ValueKind DEFAULT (0),
        IsActive      bit           NOT NULL CONSTRAINT DF_CustomReportColumnCatalog_IsActive DEFAULT (1),
        CONSTRAINT PK_CustomReportColumnCatalog PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CustomReportColumnCatalog_TypeId CHECK (TypeId BETWEEN 4 AND 7),
        CONSTRAINT CK_CustomReportColumnCatalog_ValueKind CHECK (ValueKind BETWEEN 0 AND 2)
    );
    CREATE UNIQUE INDEX UX_CustomReportColumnCatalog_TypeId_Label ON Diocese.CustomReportColumnCatalog (TypeId, Label);
    CREATE INDEX IX_CustomReportColumnCatalog_TypeId_Active ON Diocese.CustomReportColumnCatalog (TypeId, CategoryOrder, SortOrder) INCLUDE (Category, Label, ValueKind) WHERE IsActive = 1;
END
GO

IF OBJECT_ID(N'Diocese.CustomReport', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.CustomReport
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        DioceseId   int           NOT NULL,
        TypeId      tinyint       NOT NULL,
        Code        AS CONVERT(nvarchar(40), N'CR/' + CASE TypeId WHEN 4 THEN N'PR' WHEN 5 THEN N'SR' WHEN 6 THEN N'RMR' ELSE N'RWR' END + N'/DIO-' + CONVERT(nvarchar(10), DioceseId) + N'/' + CONVERT(nvarchar(10), Id)) PERSISTED,
        Name        nvarchar(100) NOT NULL,
        Description nvarchar(500) NULL,
        IsDeleted   bit           NOT NULL CONSTRAINT DF_CustomReport_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_CustomReport_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_CustomReport PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CustomReport_Diocese FOREIGN KEY (DioceseId) REFERENCES dbo.Diocese (Id),
        CONSTRAINT CK_CustomReport_TypeId CHECK (TypeId BETWEEN 4 AND 7)
    );
    CREATE UNIQUE INDEX UX_CustomReport_DioceseId_Code ON Diocese.CustomReport (DioceseId, Code) INCLUDE (TypeId, Name, Description) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_CustomReport_DioceseId_TypeId_Name ON Diocese.CustomReport (DioceseId, TypeId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_CustomReport_DioceseId_Name ON Diocese.CustomReport (DioceseId, Name) INCLUDE (Code, TypeId, Description) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Diocese.CustomReportColumn', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.CustomReportColumn
    (
        ReportId  int      NOT NULL,
        ColumnId  int      NOT NULL,
        SortOrder smallint NOT NULL,
        CONSTRAINT PK_CustomReportColumn PRIMARY KEY CLUSTERED (ReportId, ColumnId),
        CONSTRAINT FK_CustomReportColumn_CustomReport FOREIGN KEY (ReportId) REFERENCES Diocese.CustomReport (Id),
        CONSTRAINT FK_CustomReportColumn_Catalog FOREIGN KEY (ColumnId) REFERENCES Diocese.CustomReportColumnCatalog (Id)
    );
    CREATE INDEX IX_CustomReportColumn_ColumnId ON Diocese.CustomReportColumn (ColumnId);
END
GO

-- The catalogue seed: an id is TypeId * 100 + N and is never reused. Religious Women (7) is Religious Men (6) with its own ids. A re-run adds only the missing ids.
DECLARE @Def TABLE (TypeId tinyint NOT NULL, N smallint NOT NULL, Category nvarchar(50) NOT NULL, CategoryOrder tinyint NOT NULL, Label nvarchar(100) NOT NULL, ValueKind tinyint NOT NULL);

INSERT INTO @Def (TypeId, N, Category, CategoryOrder, Label, ValueKind)
VALUES (4, 1, N'Personal Details', 1, N'Prefix', 0), (4, 2, N'Personal Details', 1, N'First Name', 0), (4, 3, N'Personal Details', 1, N'Middle Name', 0), (4, 4, N'Personal Details', 1, N'Last Name', 0),
       (4, 5, N'Personal Details', 1, N'Role', 0), (4, 6, N'Personal Details', 1, N'Designation', 0), (4, 7, N'Personal Details', 1, N'Date Of Birth', 1), (4, 8, N'Personal Details', 1, N'Age', 2),
       (4, 9, N'Personal Details', 1, N'Blood Group', 0), (4, 10, N'Personal Details', 1, N'Parish', 0), (4, 11, N'Personal Details', 1, N'Mission Parish', 0), (4, 12, N'Personal Details', 1, N'Institute', 0),
       (4, 13, N'Personal Details', 1, N'Consecrators', 0), (4, 14, N'Personal Details', 1, N'Status', 0),
       (4, 15, N'Contact Information', 2, N'Login Email', 0), (4, 16, N'Contact Information', 2, N'Contact Email', 0), (4, 17, N'Contact Information', 2, N'Mobile Number', 0),
       (4, 18, N'Physical Address', 3, N'Address Line 1', 0), (4, 19, N'Physical Address', 3, N'Address Line 2', 0), (4, 20, N'Physical Address', 3, N'City', 0), (4, 21, N'Physical Address', 3, N'State', 0),
       (4, 22, N'Physical Address', 3, N'Zip Code', 0), (4, 23, N'Physical Address', 3, N'Country', 0),
       (4, 24, N'Mailing Address', 4, N'Mailing Address Line 1', 0), (4, 25, N'Mailing Address', 4, N'Mailing Address Line 2', 0), (4, 26, N'Mailing Address', 4, N'Mailing City', 0),
       (4, 27, N'Mailing Address', 4, N'Mailing State', 0), (4, 28, N'Mailing Address', 4, N'Mailing Zip Code', 0), (4, 29, N'Mailing Address', 4, N'Mailing Country', 0),
       (4, 30, N'Baptism', 5, N'Baptism Date', 1), (4, 31, N'Baptism', 5, N'Baptism Place', 0), (4, 32, N'Baptism', 5, N'Baptism Parish', 0), (4, 33, N'Baptism', 5, N'Baptism Pastor', 0),
       (4, 34, N'Baptism', 5, N'Baptism Godfather', 0), (4, 35, N'Baptism', 5, N'Baptism Godmother', 0),
       (4, 36, N'Holy Eucharist', 6, N'Holy Eucharist Date', 1), (4, 37, N'Holy Eucharist', 6, N'Holy Eucharist Parish', 0), (4, 38, N'Holy Eucharist', 6, N'Holy Eucharist Place', 0),
       (4, 39, N'Holy Eucharist', 6, N'Holy Eucharist Pastor', 0),
       (4, 40, N'Confirmation', 7, N'Confirmation Date', 1), (4, 41, N'Confirmation', 7, N'Confirmation Parish', 0), (4, 42, N'Confirmation', 7, N'Confirmation Place', 0),
       (4, 43, N'Confirmation', 7, N'Confirmation Pastor', 0),
       (4, 44, N'Holy Orders', 8, N'Ordination Date', 1), (4, 45, N'Holy Orders', 8, N'Ordination Parish', 0), (4, 46, N'Holy Orders', 8, N'Ordination Place', 0), (4, 47, N'Holy Orders', 8, N'Ordination Bishop', 0),
       (4, 48, N'Anointing Of The Sick', 9, N'Anointing Date', 1), (4, 49, N'Anointing Of The Sick', 9, N'Anointing Place', 0), (4, 50, N'Anointing Of The Sick', 9, N'Anointing Parish', 0),
       (4, 51, N'Anointing Of The Sick', 9, N'Anointing Pastor', 0),
       (4, 52, N'Burial', 10, N'Burial Place', 0), (4, 53, N'Burial', 10, N'Burial Rites', 0),
       (4, 54, N'Education And Formation', 11, N'Education', 0), (4, 55, N'Education And Formation', 11, N'Formation', 0);

INSERT INTO @Def (TypeId, N, Category, CategoryOrder, Label, ValueKind)
VALUES (5, 1, N'Personal Details', 1, N'Staff Id', 0), (5, 2, N'Personal Details', 1, N'Prefix', 0), (5, 3, N'Personal Details', 1, N'First Name', 0), (5, 4, N'Personal Details', 1, N'Middle Name', 0),
       (5, 5, N'Personal Details', 1, N'Last Name', 0), (5, 6, N'Personal Details', 1, N'Role', 0), (5, 7, N'Personal Details', 1, N'Date Of Birth', 1), (5, 8, N'Personal Details', 1, N'Age', 2),
       (5, 9, N'Personal Details', 1, N'Blood Group', 0), (5, 10, N'Personal Details', 1, N'Parish', 0), (5, 11, N'Personal Details', 1, N'Mission Parish', 0), (5, 12, N'Personal Details', 1, N'Status', 0),
       (5, 13, N'Personal Details', 1, N'Added Date', 1),
       (5, 14, N'Contact Information', 2, N'Login Email', 0), (5, 15, N'Contact Information', 2, N'Contact Email', 0), (5, 16, N'Contact Information', 2, N'Mobile Number', 0),
       (5, 17, N'Physical Address', 3, N'Address Line 1', 0), (5, 18, N'Physical Address', 3, N'Address Line 2', 0), (5, 19, N'Physical Address', 3, N'City', 0), (5, 20, N'Physical Address', 3, N'State', 0),
       (5, 21, N'Physical Address', 3, N'Zip Code', 0), (5, 22, N'Physical Address', 3, N'Country', 0),
       (5, 23, N'Mailing Address', 4, N'Mailing Address Line 1', 0), (5, 24, N'Mailing Address', 4, N'Mailing Address Line 2', 0), (5, 25, N'Mailing Address', 4, N'Mailing City', 0),
       (5, 26, N'Mailing Address', 4, N'Mailing State', 0), (5, 27, N'Mailing Address', 4, N'Mailing Zip Code', 0), (5, 28, N'Mailing Address', 4, N'Mailing Country', 0);

INSERT INTO @Def (TypeId, N, Category, CategoryOrder, Label, ValueKind)
VALUES (6, 1, N'Personal Details', 1, N'Prefix', 0), (6, 2, N'Personal Details', 1, N'First Name', 0), (6, 3, N'Personal Details', 1, N'Middle Name', 0), (6, 4, N'Personal Details', 1, N'Last Name', 0),
       (6, 5, N'Personal Details', 1, N'Designation', 0), (6, 6, N'Personal Details', 1, N'Date Of Birth', 1), (6, 7, N'Personal Details', 1, N'Age', 2), (6, 8, N'Personal Details', 1, N'Blood Group', 0),
       (6, 9, N'Personal Details', 1, N'Parish', 0), (6, 10, N'Personal Details', 1, N'Mission Parish', 0), (6, 11, N'Personal Details', 1, N'Consecrators', 0),
       (6, 12, N'Contact Information', 2, N'Mobile Number', 0), (6, 13, N'Contact Information', 2, N'Email', 0), (6, 14, N'Contact Information', 2, N'Fax', 0),
       (6, 15, N'Physical Address', 3, N'Address Line 1', 0), (6, 16, N'Physical Address', 3, N'Address Line 2', 0), (6, 17, N'Physical Address', 3, N'City', 0), (6, 18, N'Physical Address', 3, N'State', 0),
       (6, 19, N'Physical Address', 3, N'Zip Code', 0), (6, 20, N'Physical Address', 3, N'Country', 0),
       (6, 21, N'Mailing Address', 4, N'Mailing Address Line 1', 0), (6, 22, N'Mailing Address', 4, N'Mailing Address Line 2', 0), (6, 23, N'Mailing Address', 4, N'Mailing City', 0),
       (6, 24, N'Mailing Address', 4, N'Mailing State', 0), (6, 25, N'Mailing Address', 4, N'Mailing Zip Code', 0), (6, 26, N'Mailing Address', 4, N'Mailing Country', 0),
       (6, 27, N'Mailing Address', 4, N'Mailing Fax', 0),
       (6, 28, N'Baptism', 5, N'Baptism Date', 1), (6, 29, N'Baptism', 5, N'Baptism Place', 0), (6, 30, N'Baptism', 5, N'Baptism Parish', 0), (6, 31, N'Baptism', 5, N'Baptism Pastor', 0),
       (6, 32, N'Baptism', 5, N'Baptism Godfather', 0), (6, 33, N'Baptism', 5, N'Baptism Godmother', 0),
       (6, 34, N'Holy Eucharist', 6, N'Holy Eucharist Date', 1), (6, 35, N'Holy Eucharist', 6, N'Reconciliation Date', 1), (6, 36, N'Holy Eucharist', 6, N'Holy Eucharist Parish', 0),
       (6, 37, N'Holy Eucharist', 6, N'Holy Eucharist Place', 0), (6, 38, N'Holy Eucharist', 6, N'Holy Eucharist Pastor', 0),
       (6, 39, N'Confirmation', 7, N'Confirmation Date', 1), (6, 40, N'Confirmation', 7, N'Confirmation Parish', 0), (6, 41, N'Confirmation', 7, N'Confirmation Place', 0),
       (6, 42, N'Confirmation', 7, N'Confirmation Pastor', 0),
       (6, 43, N'Holy Orders', 8, N'Ordination Date', 1), (6, 44, N'Holy Orders', 8, N'Ordination Parish', 0), (6, 45, N'Holy Orders', 8, N'Ordination Place', 0), (6, 46, N'Holy Orders', 8, N'Ordination Bishop', 0),
       (6, 47, N'Holy Orders', 8, N'Ordination Witness 1', 0), (6, 48, N'Holy Orders', 8, N'Ordination Witness 2', 0),
       (6, 49, N'Anointing Of The Sick', 9, N'Anointing Date', 1), (6, 50, N'Anointing Of The Sick', 9, N'Anointing Place', 0), (6, 51, N'Anointing Of The Sick', 9, N'Anointing Parish', 0),
       (6, 52, N'Anointing Of The Sick', 9, N'Anointing Pastor', 0),
       (6, 53, N'Burial', 10, N'Burial Place', 0), (6, 54, N'Burial', 10, N'Burial Rites', 0),
       (6, 55, N'Education And Formation', 11, N'Education', 0), (6, 56, N'Education And Formation', 11, N'Formation', 0);

INSERT INTO @Def (TypeId, N, Category, CategoryOrder, Label, ValueKind)
SELECT 7, d.N, d.Category, d.CategoryOrder, d.Label, d.ValueKind FROM @Def AS d WHERE d.TypeId = 6;

INSERT INTO Diocese.CustomReportColumnCatalog (Id, TypeId, Category, CategoryOrder, Label, SortOrder, ValueKind)
SELECT d.TypeId * 100 + d.N, d.TypeId, d.Category, d.CategoryOrder, d.Label, d.N, d.ValueKind
FROM @Def AS d
WHERE NOT EXISTS (SELECT 1 FROM Diocese.CustomReportColumnCatalog AS c WHERE c.Id = d.TypeId * 100 + d.N);
GO

CREATE OR ALTER PROCEDURE Diocese.usp_CustomReport_Manage
    @ActionId       int,
    @DioceseId      int,
    @Id             int            = NULL,
    @TypeId         tinyint        = NULL,
    @Name           nvarchar(100)  = NULL,
    @Description    nvarchar(500)  = NULL,
    @Columns        nvarchar(max)  = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 6
        THROW 50001, 'Unknown ActionId.', 1;

    IF @Columns IS NOT NULL AND (ISJSON(@Columns) = 0 OR LEFT(LTRIM(@Columns), 1) <> N'[')
        THROW 50003, 'Columns is not a JSON array.', 1;

    DECLARE @MaxColumns int = 40, @MinType tinyint = 4, @MaxType tinyint = 7;

    IF @ActionId = 6        -- the column catalogue of a type
    BEGIN
        SELECT c.Id, c.Category, c.Label, c.ValueKind
        FROM Diocese.CustomReportColumnCatalog AS c
        WHERE c.TypeId = @TypeId AND c.IsActive = 1
        ORDER BY c.CategoryOrder, c.SortOrder, c.Id;
        RETURN;
    END

    IF @ActionId = 5        -- list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Diocese.CustomReport AS r
        WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN r.TypeId END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN r.TypeId END DESC,
                 CASE WHEN @SortBy = N'description' AND @SortDescending = 0 THEN r.Description END ASC,
                 CASE WHEN @SortBy = N'description' AND @SortDescending = 1 THEN r.Description END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'name', N'type', N'description')) AND @SortDescending = 1 THEN r.Code END DESC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'name', N'type', N'description') THEN r.Code END ASC,
                 r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Code, r.TypeId, CASE r.TypeId WHEN 4 THEN N'Pastor' WHEN 5 THEN N'Staff' WHEN 6 THEN N'Religious Men' ELSE N'Religious Women' END AS TypeName, r.Name, r.Description
        FROM @Page AS pg
        INNER JOIN Diocese.CustomReport AS r ON r.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.CustomReport AS r
        WHERE r.DioceseId = @DioceseId AND r.IsDeleted = 0 AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4        -- get by id: the row, then its column ids in display order
    BEGIN
        SELECT r.Id, r.Code, r.TypeId, CASE r.TypeId WHEN 4 THEN N'Pastor' WHEN 5 THEN N'Staff' WHEN 6 THEN N'Religious Men' ELSE N'Religious Women' END AS TypeName, r.Name, r.Description
        FROM Diocese.CustomReport AS r
        WHERE r.Id = @Id AND r.DioceseId = @DioceseId AND r.IsDeleted = 0;

        SELECT cc.ColumnId
        FROM Diocese.CustomReportColumn AS cc
        INNER JOIN Diocese.CustomReport AS r ON r.Id = cc.ReportId AND r.DioceseId = @DioceseId AND r.IsDeleted = 0
        WHERE cc.ReportId = @Id
        ORDER BY cc.SortOrder, cc.ColumnId;
        RETURN;
    END

    IF @ActionId = 3        -- delete (soft)
    BEGIN
        UPDATE Diocese.CustomReport SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- Insert (1) and update (2).
    IF @ActionId = 2
    BEGIN
        SELECT @TypeId = r.TypeId FROM Diocese.CustomReport AS r WHERE r.Id = @Id AND r.DioceseId = @DioceseId AND r.IsDeleted = 0;

        IF @TypeId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END
    END
    ELSE IF @TypeId IS NULL OR @TypeId NOT BETWEEN @MinType AND @MaxType
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    SET @Name = LTRIM(RTRIM(@Name));

    -- The columns: 1 to @MaxColumns distinct ids, each an active catalogue column of the type; the display order is the order of the array.
    DECLARE @Chosen TABLE (ColumnId int NOT NULL PRIMARY KEY, SortOrder smallint NOT NULL);
    DECLARE @Given int = (SELECT COUNT(1) FROM OPENJSON(ISNULL(@Columns, N'[]')));

    INSERT INTO @Chosen (ColumnId, SortOrder)
    SELECT c.Id, MIN(CAST(j.[key] AS smallint))
    FROM OPENJSON(ISNULL(@Columns, N'[]')) AS j
    INNER JOIN Diocese.CustomReportColumnCatalog AS c ON c.Id = TRY_CAST(j.value AS int) AND c.TypeId = @TypeId AND c.IsActive = 1
    GROUP BY c.Id;

    IF @Given NOT BETWEEN 1 AND @MaxColumns OR (SELECT COUNT(1) FROM @Chosen) <> @Given
    BEGIN
        SELECT -2 AS Result;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM Diocese.CustomReport WHERE DioceseId = @DioceseId AND TypeId = @TypeId AND Name = @Name AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
    BEGIN
        SELECT -99 AS Result;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @ActionId = 1
        BEGIN
            INSERT INTO Diocese.CustomReport (DioceseId, TypeId, Name, Description, CreatedBy) VALUES (@DioceseId, @TypeId, @Name, @Description, @CreatedBy);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
        END
        ELSE
        BEGIN
            UPDATE Diocese.CustomReport SET Name = @Name, Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;
            DELETE FROM Diocese.CustomReportColumn WHERE ReportId = @Id;
        END

        INSERT INTO Diocese.CustomReportColumn (ReportId, ColumnId, SortOrder) SELECT @Id, x.ColumnId, x.SortOrder FROM @Chosen AS x;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        -- A unique index refused a row that appeared after the check (a parallel writer): report it, nothing is saved.
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END;

        THROW;
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE Diocese.usp_CustomReport_Run
    @DioceseId      int,
    @TypeId         tinyint,
    @Columns        nvarchar(max),
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF ISJSON(@Columns) = 0 OR LEFT(LTRIM(@Columns), 1) <> N'['
        THROW 50003, 'Columns is not a JSON array.', 1;

    DECLARE @BishopRoleId int = 4, @PastorRoleId int = 6, @AssociatePastorRoleId int = 11, @AssistantPastorRoleId int = 12, @ReligiousMenRoleId int = 8, @ReligiousWomenRoleId int = 9;
    DECLARE @Date date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @Prefix nvarchar(101) = CASE WHEN @Search IS NULL THEN NULL ELSE @Search + N'%' END;

    -- The chosen columns: only the active catalogue columns of the type, in the order of the array, each once.
    DECLARE @Chosen TABLE (Position int IDENTITY (1, 1) PRIMARY KEY, ColumnId int NOT NULL UNIQUE);
    INSERT INTO @Chosen (ColumnId)
    SELECT c.Id
    FROM OPENJSON(@Columns) AS j
    INNER JOIN Diocese.CustomReportColumnCatalog AS c ON c.Id = TRY_CAST(j.value AS int) AND c.TypeId = @TypeId AND c.IsActive = 1
    GROUP BY c.Id
    ORDER BY MIN(CAST(j.[key] AS int));

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
    DECLARE @EducationId int = @TypeId * 100 + CASE WHEN @TypeId = 4 THEN 54 ELSE 55 END;
    DECLARE @FormationId int = @EducationId + 1;
    DECLARE @NeedEducation bit = CASE WHEN EXISTS (SELECT 1 FROM @Chosen WHERE ColumnId = @EducationId) THEN 1 ELSE 0 END;
    DECLARE @NeedFormation bit = CASE WHEN EXISTS (SELECT 1 FROM @Chosen WHERE ColumnId = @FormationId) THEN 1 ELSE 0 END;

    IF NOT EXISTS (SELECT 1 FROM @Chosen) OR @TypeId NOT BETWEEN 4 AND 7
    BEGIN
        SELECT CAST(NULL AS int) AS RowNo, CAST(NULL AS int) AS ColumnId, CAST(NULL AS nvarchar(4000)) AS Value WHERE 1 = 0;
        SELECT 0 AS TotalCount;
        RETURN;
    END

    IF @TypeId = 4          -- Pastor: the live accounts of the diocese with a pastor role
    BEGIN
        INSERT INTO @Page (Id)
        SELECT u.Id
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
          AND (@Prefix IS NULL OR u.FirstName LIKE @Prefix OR u.LastName LIKE @Prefix)
        ORDER BY CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email')) AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email')) AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email') THEN u.LastName END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email') THEN u.FirstName END ASC,
                 u.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT pg.RowNo, v.ColumnId, v.Value
        FROM @Page AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        LEFT JOIN Diocese.PersonSacrament AS ps ON ps.UserId = u.Id
        LEFT JOIN dbo.Prefix AS pf ON pf.Id = pe.PrefixId
        LEFT JOIN dbo.Designation AS dn ON dn.Id = pe.DesignationId
        LEFT JOIN dbo.BloodGroup AS bg ON bg.Id = pe.BloodGroupId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = u.ParishId AND pa.IsDeleted = 0
        LEFT JOIN dbo.Parish AS mp ON mp.Id = pe.MissionParishId
        LEFT JOIN Diocese.Institute AS ins ON ins.Id = pe.InstituteId
        LEFT JOIN dbo.State AS st ON st.Id = pe.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = pe.CountryId
        LEFT JOIN dbo.State AS mst ON mst.Id = CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.StateId ELSE pe.MailingStateId END
        LEFT JOIN dbo.Country AS mco ON mco.Id = CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.CountryId ELSE pe.MailingCountryId END
        CROSS APPLY (VALUES
            (401, CAST(pf.Name AS nvarchar(4000))), (402, CAST(u.FirstName AS nvarchar(4000))), (403, CAST(pe.MiddleName AS nvarchar(4000))), (404, CAST(u.LastName AS nvarchar(4000))),
            (405, CAST(r.Name AS nvarchar(4000))), (406, CAST(dn.Name AS nvarchar(4000))), (407, CONVERT(nvarchar(4000), pe.BirthDate, 23)),
            (408, CAST(DATEDIFF(year, pe.BirthDate, @Date) - CASE WHEN DATEADD(year, DATEDIFF(year, pe.BirthDate, @Date), pe.BirthDate) > @Date THEN 1 ELSE 0 END AS nvarchar(4000))),
            (409, CAST(bg.Name AS nvarchar(4000))), (410, CAST(CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END AS nvarchar(4000))),
            (411, CAST(CASE WHEN mp.Id IS NULL THEN NULL ELSE mp.Name + N', ' + mp.City END AS nvarchar(4000))), (412, CAST(ins.Name AS nvarchar(4000))), (413, CAST(pe.Consecrators AS nvarchar(4000))),
            (414, CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END),
            (415, CAST(u.Email AS nvarchar(4000))), (416, CAST(pe.ContactEmail AS nvarchar(4000))), (417, CAST(pe.Mobile AS nvarchar(4000))),
            (418, CAST(pe.AddressLine1 AS nvarchar(4000))), (419, CAST(pe.AddressLine2 AS nvarchar(4000))), (420, CAST(pe.City AS nvarchar(4000))), (421, CAST(st.Name AS nvarchar(4000))),
            (422, CAST(pe.ZipCode AS nvarchar(4000))), (423, CAST(co.Name AS nvarchar(4000))),
            (424, CAST(CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.AddressLine1 ELSE pe.MailingAddressLine1 END AS nvarchar(4000))),
            (425, CAST(CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.AddressLine2 ELSE pe.MailingAddressLine2 END AS nvarchar(4000))),
            (426, CAST(CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.City ELSE pe.MailingCity END AS nvarchar(4000))), (427, CAST(mst.Name AS nvarchar(4000))),
            (428, CAST(CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.ZipCode ELSE pe.MailingZipCode END AS nvarchar(4000))), (429, CAST(mco.Name AS nvarchar(4000))),
            (430, CONVERT(nvarchar(4000), ps.BaptismDate, 23)), (431, CAST(ps.BaptismPlace AS nvarchar(4000))), (432, CAST(ps.BaptismParish AS nvarchar(4000))), (433, CAST(ps.BaptismPastor AS nvarchar(4000))),
            (434, CAST(ps.BaptismGodFather AS nvarchar(4000))), (435, CAST(ps.BaptismGodMother AS nvarchar(4000))),
            (436, CONVERT(nvarchar(4000), ps.EucharistDate, 23)), (437, CAST(ps.EucharistParish AS nvarchar(4000))), (438, CAST(ps.EucharistPlace AS nvarchar(4000))), (439, CAST(ps.EucharistPastor AS nvarchar(4000))),
            (440, CONVERT(nvarchar(4000), ps.ConfirmationDate, 23)), (441, CAST(ps.ConfirmationParish AS nvarchar(4000))), (442, CAST(ps.ConfirmationPlace AS nvarchar(4000))),
            (443, CAST(ps.ConfirmationPastor AS nvarchar(4000))),
            (444, CONVERT(nvarchar(4000), ps.OrdinationDate, 23)), (445, CAST(ps.OrdinationParish AS nvarchar(4000))), (446, CAST(ps.OrdinationPlace AS nvarchar(4000))), (447, CAST(ps.OrdinationBishop AS nvarchar(4000))),
            (448, CONVERT(nvarchar(4000), ps.AnointingDate, 23)), (449, CAST(ps.AnointingPlace AS nvarchar(4000))), (450, CAST(ps.AnointingParish AS nvarchar(4000))), (451, CAST(ps.AnointingPastor AS nvarchar(4000))),
            (452, CAST(ps.BurialPlace AS nvarchar(4000))), (453, CAST(ps.BurialRites AS nvarchar(4000))),
            (454, CASE WHEN @NeedEducation = 1
                       THEN LEFT((SELECT STRING_AGG(CAST(el.Name + CASE WHEN ep.Name IS NULL THEN N'' ELSE N' - ' + ep.Name END + N' (' + e.Institution + N', ' + CAST(e.YearOfPassing AS nvarchar(4)) + N')' AS nvarchar(max)), N'; ')
                                         WITHIN GROUP (ORDER BY e.YearOfPassing, e.Id)
                                  FROM Diocese.PersonEducation AS e
                                  INNER JOIN dbo.EducationLevel AS el ON el.Id = e.EducationLevelId
                                  LEFT JOIN dbo.EducationProgram AS ep ON ep.Id = e.EducationProgramId
                                  WHERE e.UserId = u.Id), 4000) END),
            (455, CASE WHEN @NeedFormation = 1
                       THEN LEFT((SELECT STRING_AGG(CAST(fs.Name + N' (' + f.Institution + N', ' + CONVERT(nvarchar(10), f.DateFrom, 23) + N' To ' + CONVERT(nvarchar(10), f.DateTo, 23) + N')' AS nvarchar(max)), N'; ')
                                         WITHIN GROUP (ORDER BY f.DateFrom, f.Id)
                                  FROM Diocese.PersonFormation AS f
                                  INNER JOIN dbo.FormationStage AS fs ON fs.Id = f.FormationStageId
                                  WHERE f.UserId = u.Id), 4000) END)
        ) AS v (ColumnId, Value)
        INNER JOIN @Chosen AS c ON c.ColumnId = v.ColumnId
        ORDER BY pg.RowNo, c.Position;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IN (@BishopRoleId, @PastorRoleId, @AssociatePastorRoleId, @AssistantPastorRoleId)
          AND (@Prefix IS NULL OR u.FirstName LIKE @Prefix OR u.LastName LIKE @Prefix)
        OPTION (RECOMPILE);
    END
    ELSE IF @TypeId = 5     -- Staff: the live Diocese.Staff rows
    BEGIN
        INSERT INTO @Page (Id)
        SELECT u.Id
        FROM Diocese.Staff AS s
        INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.IsDeleted = 0
        WHERE s.DioceseId = @DioceseId AND s.IsDeleted = 0 AND (@Prefix IS NULL OR u.FirstName LIKE @Prefix OR u.LastName LIKE @Prefix)
        ORDER BY CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email')) AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email')) AND @SortDescending = 1 THEN u.FirstName END DESC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email') THEN u.LastName END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email') THEN u.FirstName END ASC,
                 u.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT pg.RowNo, v.ColumnId, v.Value
        FROM @Page AS pg
        INNER JOIN dbo.UserDetails AS u ON u.Id = pg.Id
        INNER JOIN Diocese.Staff AS s ON s.UserId = u.Id
        INNER JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
        LEFT JOIN Diocese.Person AS pe ON pe.UserId = u.Id
        LEFT JOIN dbo.Prefix AS pf ON pf.Id = pe.PrefixId
        LEFT JOIN dbo.BloodGroup AS bg ON bg.Id = pe.BloodGroupId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = s.ParishId AND pa.IsDeleted = 0
        LEFT JOIN dbo.Parish AS mp ON mp.Id = pe.MissionParishId
        LEFT JOIN dbo.State AS st ON st.Id = pe.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = pe.CountryId
        LEFT JOIN dbo.State AS mst ON mst.Id = CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.StateId ELSE pe.MailingStateId END
        LEFT JOIN dbo.Country AS mco ON mco.Id = CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.CountryId ELSE pe.MailingCountryId END
        CROSS APPLY (VALUES
            (501, CAST(s.Code AS nvarchar(4000))), (502, CAST(pf.Name AS nvarchar(4000))), (503, CAST(u.FirstName AS nvarchar(4000))), (504, CAST(pe.MiddleName AS nvarchar(4000))),
            (505, CAST(u.LastName AS nvarchar(4000))), (506, CAST(r.Name AS nvarchar(4000))), (507, CONVERT(nvarchar(4000), pe.BirthDate, 23)),
            (508, CAST(DATEDIFF(year, pe.BirthDate, @Date) - CASE WHEN DATEADD(year, DATEDIFF(year, pe.BirthDate, @Date), pe.BirthDate) > @Date THEN 1 ELSE 0 END AS nvarchar(4000))),
            (509, CAST(bg.Name AS nvarchar(4000))), (510, CAST(CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END AS nvarchar(4000))),
            (511, CAST(CASE WHEN mp.Id IS NULL THEN NULL ELSE mp.Name + N', ' + mp.City END AS nvarchar(4000))), (512, CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END),
            (513, CONVERT(nvarchar(4000), s.CreatedAt, 23)),
            (514, CAST(u.Email AS nvarchar(4000))), (515, CAST(pe.ContactEmail AS nvarchar(4000))), (516, CAST(pe.Mobile AS nvarchar(4000))),
            (517, CAST(pe.AddressLine1 AS nvarchar(4000))), (518, CAST(pe.AddressLine2 AS nvarchar(4000))), (519, CAST(pe.City AS nvarchar(4000))), (520, CAST(st.Name AS nvarchar(4000))),
            (521, CAST(pe.ZipCode AS nvarchar(4000))), (522, CAST(co.Name AS nvarchar(4000))),
            (523, CAST(CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.AddressLine1 ELSE pe.MailingAddressLine1 END AS nvarchar(4000))),
            (524, CAST(CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.AddressLine2 ELSE pe.MailingAddressLine2 END AS nvarchar(4000))),
            (525, CAST(CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.City ELSE pe.MailingCity END AS nvarchar(4000))), (526, CAST(mst.Name AS nvarchar(4000))),
            (527, CAST(CASE WHEN pe.MailingSameAsAddress = 1 THEN pe.ZipCode ELSE pe.MailingZipCode END AS nvarchar(4000))), (528, CAST(mco.Name AS nvarchar(4000)))
        ) AS v (ColumnId, Value)
        INNER JOIN @Chosen AS c ON c.ColumnId = v.ColumnId
        ORDER BY pg.RowNo, c.Position;

        SELECT COUNT(1) AS TotalCount
        FROM Diocese.Staff AS s
        INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.IsDeleted = 0
        WHERE s.DioceseId = @DioceseId AND s.IsDeleted = 0 AND (@Prefix IS NULL OR u.FirstName LIKE @Prefix OR u.LastName LIKE @Prefix)
        OPTION (RECOMPILE);
    END
    ELSE                    -- Religious Men (6) and Religious Women (7): the live dbo.ReligiousPerson rows of the type's role
    BEGIN
        DECLARE @ReligiousRoleId int = CASE WHEN @TypeId = 6 THEN @ReligiousMenRoleId ELSE @ReligiousWomenRoleId END;
        DECLARE @Base int = @TypeId * 100;

        INSERT INTO @Page (Id)
        SELECT rp.Id
        FROM dbo.ReligiousPerson AS rp
        WHERE rp.DioceseId = @DioceseId AND rp.RoleId = @ReligiousRoleId AND rp.IsDeleted = 0 AND (@Prefix IS NULL OR rp.FirstName LIKE @Prefix OR rp.LastName LIKE @Prefix)
        ORDER BY CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN rp.FirstName END ASC,
                 CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN rp.FirstName END DESC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN rp.Email END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN rp.Email END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email')) AND @SortDescending = 1 THEN rp.LastName END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email')) AND @SortDescending = 1 THEN rp.FirstName END DESC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email') THEN rp.LastName END ASC,
                 CASE WHEN @SortBy IS NULL OR @SortBy NOT IN (N'firstName', N'email') THEN rp.FirstName END ASC,
                 rp.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT pg.RowNo, v.ColumnId, v.Value
        FROM @Page AS pg
        INNER JOIN dbo.ReligiousPerson AS rp ON rp.Id = pg.Id
        LEFT JOIN dbo.ReligiousPersonSacrament AS ps ON ps.PersonId = rp.Id
        LEFT JOIN dbo.Prefix AS pf ON pf.Id = rp.PrefixId
        LEFT JOIN dbo.Designation AS dn ON dn.Id = rp.DesignationId
        LEFT JOIN dbo.BloodGroup AS bg ON bg.Id = rp.BloodGroupId
        LEFT JOIN dbo.Parish AS pa ON pa.Id = rp.ParishId AND pa.IsDeleted = 0
        LEFT JOIN dbo.Parish AS mp ON mp.Id = rp.MissionParishId
        LEFT JOIN dbo.State AS st ON st.Id = rp.StateId
        LEFT JOIN dbo.Country AS co ON co.Id = rp.CountryId
        LEFT JOIN dbo.State AS mst ON mst.Id = CASE WHEN rp.IsMailingSameAsPhysical = 1 THEN rp.StateId ELSE rp.MailingStateId END
        LEFT JOIN dbo.Country AS mco ON mco.Id = CASE WHEN rp.IsMailingSameAsPhysical = 1 THEN rp.CountryId ELSE rp.MailingCountryId END
        CROSS APPLY (VALUES
            (@Base + 1, CAST(pf.Name AS nvarchar(4000))), (@Base + 2, CAST(rp.FirstName AS nvarchar(4000))), (@Base + 3, CAST(rp.MiddleName AS nvarchar(4000))), (@Base + 4, CAST(rp.LastName AS nvarchar(4000))),
            (@Base + 5, CAST(dn.Name AS nvarchar(4000))), (@Base + 6, CONVERT(nvarchar(4000), rp.DateOfBirth, 23)),
            (@Base + 7, CAST(DATEDIFF(year, rp.DateOfBirth, @Date) - CASE WHEN DATEADD(year, DATEDIFF(year, rp.DateOfBirth, @Date), rp.DateOfBirth) > @Date THEN 1 ELSE 0 END AS nvarchar(4000))),
            (@Base + 8, CAST(bg.Name AS nvarchar(4000))), (@Base + 9, CAST(CASE WHEN pa.Id IS NULL THEN NULL ELSE pa.Name + N', ' + pa.City END AS nvarchar(4000))),
            (@Base + 10, CAST(CASE WHEN mp.Id IS NULL THEN NULL ELSE mp.Name + N', ' + mp.City END AS nvarchar(4000))), (@Base + 11, CAST(rp.Consecrators AS nvarchar(4000))),
            (@Base + 12, CAST(rp.Mobile AS nvarchar(4000))), (@Base + 13, CAST(rp.Email AS nvarchar(4000))), (@Base + 14, CAST(rp.Fax AS nvarchar(4000))),
            (@Base + 15, CAST(rp.AddressLine1 AS nvarchar(4000))), (@Base + 16, CAST(rp.AddressLine2 AS nvarchar(4000))), (@Base + 17, CAST(rp.City AS nvarchar(4000))), (@Base + 18, CAST(st.Name AS nvarchar(4000))),
            (@Base + 19, CAST(rp.ZipCode AS nvarchar(4000))), (@Base + 20, CAST(co.Name AS nvarchar(4000))),
            (@Base + 21, CAST(CASE WHEN rp.IsMailingSameAsPhysical = 1 THEN rp.AddressLine1 ELSE rp.MailingAddressLine1 END AS nvarchar(4000))),
            (@Base + 22, CAST(CASE WHEN rp.IsMailingSameAsPhysical = 1 THEN rp.AddressLine2 ELSE rp.MailingAddressLine2 END AS nvarchar(4000))),
            (@Base + 23, CAST(CASE WHEN rp.IsMailingSameAsPhysical = 1 THEN rp.City ELSE rp.MailingCity END AS nvarchar(4000))), (@Base + 24, CAST(mst.Name AS nvarchar(4000))),
            (@Base + 25, CAST(CASE WHEN rp.IsMailingSameAsPhysical = 1 THEN rp.ZipCode ELSE rp.MailingZipCode END AS nvarchar(4000))), (@Base + 26, CAST(mco.Name AS nvarchar(4000))),
            (@Base + 27, CAST(CASE WHEN rp.IsMailingSameAsPhysical = 1 THEN rp.Fax ELSE rp.MailingFax END AS nvarchar(4000))),
            (@Base + 28, CONVERT(nvarchar(4000), ps.BaptismDate, 23)), (@Base + 29, CAST(ps.BaptismPlace AS nvarchar(4000))), (@Base + 30, CAST(ps.BaptismParish AS nvarchar(4000))),
            (@Base + 31, CAST(ps.BaptismPastor AS nvarchar(4000))), (@Base + 32, CAST(ps.BaptismGodfather AS nvarchar(4000))), (@Base + 33, CAST(ps.BaptismGodmother AS nvarchar(4000))),
            (@Base + 34, CONVERT(nvarchar(4000), ps.EucharistDate, 23)), (@Base + 35, CONVERT(nvarchar(4000), ps.ReconciliationDate, 23)), (@Base + 36, CAST(ps.EucharistParish AS nvarchar(4000))),
            (@Base + 37, CAST(ps.EucharistPlace AS nvarchar(4000))), (@Base + 38, CAST(ps.EucharistPastor AS nvarchar(4000))),
            (@Base + 39, CONVERT(nvarchar(4000), ps.ConfirmationDate, 23)), (@Base + 40, CAST(ps.ConfirmationParish AS nvarchar(4000))), (@Base + 41, CAST(ps.ConfirmationPlace AS nvarchar(4000))),
            (@Base + 42, CAST(ps.ConfirmationPastor AS nvarchar(4000))),
            (@Base + 43, CONVERT(nvarchar(4000), ps.OrdinationDate, 23)), (@Base + 44, CAST(ps.OrdinationParish AS nvarchar(4000))), (@Base + 45, CAST(ps.OrdinationPlace AS nvarchar(4000))),
            (@Base + 46, CAST(ps.OrdinationBishop AS nvarchar(4000))), (@Base + 47, CAST(ps.OrdinationWitness1 AS nvarchar(4000))), (@Base + 48, CAST(ps.OrdinationWitness2 AS nvarchar(4000))),
            (@Base + 49, CONVERT(nvarchar(4000), ps.AnointingDate, 23)), (@Base + 50, CAST(ps.AnointingPlace AS nvarchar(4000))), (@Base + 51, CAST(ps.AnointingParish AS nvarchar(4000))),
            (@Base + 52, CAST(ps.AnointingPastor AS nvarchar(4000))),
            (@Base + 53, CAST(ps.BurialPlace AS nvarchar(4000))), (@Base + 54, CAST(ps.BurialRites AS nvarchar(4000))),
            (@Base + 55, CASE WHEN @NeedEducation = 1
                              THEN LEFT((SELECT STRING_AGG(CAST(el.Name + CASE WHEN ep.Name IS NULL THEN N'' ELSE N' - ' + ep.Name END + N' (' + e.Institution + N', ' + CAST(e.YearOfPassing AS nvarchar(4)) + N')' AS nvarchar(max)), N'; ')
                                                WITHIN GROUP (ORDER BY e.SortOrder, e.Id)
                                         FROM dbo.ReligiousPersonEducation AS e
                                         INNER JOIN dbo.EducationLevel AS el ON el.Id = e.EducationLevelId
                                         LEFT JOIN dbo.EducationProgram AS ep ON ep.Id = e.EducationProgramId
                                         WHERE e.PersonId = rp.Id), 4000) END),
            (@Base + 56, CASE WHEN @NeedFormation = 1
                              THEN LEFT((SELECT STRING_AGG(CAST(fs.Name + N' (' + f.Institution + N', ' + CONVERT(nvarchar(10), f.DateFrom, 23) + N' To ' + CONVERT(nvarchar(10), f.DateTo, 23) + N')' AS nvarchar(max)), N'; ')
                                                WITHIN GROUP (ORDER BY f.SortOrder, f.Id)
                                         FROM dbo.ReligiousPersonFormation AS f
                                         INNER JOIN dbo.FormationStage AS fs ON fs.Id = f.FormationStageId
                                         WHERE f.PersonId = rp.Id), 4000) END)
        ) AS v (ColumnId, Value)
        INNER JOIN @Chosen AS c ON c.ColumnId = v.ColumnId
        ORDER BY pg.RowNo, c.Position;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.ReligiousPerson AS rp
        WHERE rp.DioceseId = @DioceseId AND rp.RoleId = @ReligiousRoleId AND rp.IsDeleted = 0 AND (@Prefix IS NULL OR rp.FirstName LIKE @Prefix OR rp.LastName LIKE @Prefix)
        OPTION (RECOMPILE);
    END
END
GO
