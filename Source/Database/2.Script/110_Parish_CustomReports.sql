-- The custom reports of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 13.14 and 13.15, phase 13 step F, decision P73: whitelisted dynamic
-- SQL, owner decision 2026-11-14). Replaces the legacy dbo.CustomReportColumns (the catalogue, shared with the diocese portal; its DatabaseName was concatenated
-- into the SQL), dbo.CustomReportDetails (the chosen columns as a CSV, the code reused after a delete, no transaction) and dbo.CustomReportDetailsRef,
-- [Parish].[CustomReportDetailsById] (an XML document), [Parish].[SaveCustomReportDetails] and the four [Parish].[Get*CustomDetails] procedures (a fixed
-- sub-select joining every register for every member, so a member with two baptism rows was listed twice, the parish of the browser, dates as text).
--
-- Parish.CodeCounter          the kind check widened to 1..10: 10 custom report
-- Parish.CustomReportColumn   the catalogue (seeded here, fixed ids): per report type (1 Member, 2 Staff, 3 Family, 6 Religious Men, 7 Religious Women, the
--                             legacy type ids; the diocese types 4 and 5 are not the parish's) the selectable columns by category, the label, the column of the
--                             source view and the value kind (0 text, 1 date, 2 number). Member 50, Staff 27, Family 22, Religious Men and Women 23 each.
-- Parish.CustomReport         a saved report of a parish: the code (CR/{MR,SR,FR,RMR,RWR}/{n}, n from Parish.CodeCounter kind 10, never reused), the type, the
--                             name (unique among the parish's live reports, 50), the description (500), soft delete, audit.
-- Parish.CustomReportColumnRef  the chosen columns of a report in their order.
-- Parish.CustomReportColumnType the chosen columns of a save or a preview (ColumnId, SortOrder).
-- The source views (one row per person, every catalogue column of the type, the parish id; the sacraments of a member are its live register entries, the
-- latest marriage as groom or bride): Parish.vw_CustomReportMember (live, not archived members), Parish.vw_CustomReportStaff (live, not archived staff),
-- Parish.vw_CustomReportFamily (live families), Parish.vw_CustomReportReligious (live religious people of a parish, with RoleId 8 men / 9 women).
--
-- Parish.usp_CustomReport_Manage, @ActionId in ascending order with no gaps; @ParishId is the token's:
--   1 = insert (DefaultNumber.One)    @ReportType, @Name, @Description, @Columns: Result the new Id, 0 parish gone, -2 a column is not of the type (or none), -99 the
--                                     name is used by a live report of the parish
--   2 = update (Two)                  @Id, @Name, @Description, @Columns (the type never changes): Result 1, 0 not found, -2, -99
--   3 = delete (Three)                soft delete: Result 1, 0 not found
--   4 = get by id (Four)              two result sets: the report (none when not of the parish), then its columns in order (Id, Category, Label, ColumnName,
--                                     ValueKind)
--   5 = get list (Five)               one page of the live reports (search: the prefix of the name or the code; sort name (default) / code / reportType /
--                                     createdAt), then the count
--   6 = catalogue (Six)               the columns of @ReportType by category order and order (Id, Category, Label, ColumnName, ValueKind)
-- Parish.usp_CustomReport_Run (a distinct job, P73): @ReportType and @Columns, the paging. Result sets: the chosen columns in order (only catalogue columns of the
--   type that exist in the type's view: the whitelist), the page of rows (RowKey, the person's id in the view, then the chosen columns; the column names are
--   the view's, each taken from the catalogue joined to sys.columns
--   and quoted with QUOTENAME; the parish, the role and the paging are sp_executesql parameters; nothing of the request is concatenated), the total count. The
--   order is fixed per type (the name, then the id). An unknown type or no valid column answers no column, no row and a count of 0.
-- Depends on: 002_dbo_Reference.sql, 013_dbo_Parish.sql, 059_Parish_ParishSetting.sql (Parish.CodeCounter), 060_Parish_UserProfile.sql, 063 to 066 (people,
--   families, members), 070_Parish_Staff.sql, 072_dbo_ReligiousPerson.sql, 076 to 078 (the registers), 084_Parish_BaseCommunityProgram.sql. Safe to run more than once
--   (the catalogue is merged by id). Run with sqlcmd -I.
-- Indexes: UX_CustomReportColumn_Type_Column, UX_CustomReport_ParishId_Code, UX_CustomReport_ParishId_Name (live), IX_CustomReport_List; the views use the parish
--   indexes of the people tables and the unique live-member indexes of the registers (one baptism, eucharist and confirmation row per member).
-- Row checks (2026-11-16, check_110 on the development database, rolled back): the catalogue counts per type and every catalogue column present in its view;
--   a save with the code CR/MR/0001, a used name (-99), a staff column in a member report and no column (-2); the report and its columns in the chosen order;
--   a run with the age, the baptism, the latest of two marriages, the mailing address and the head flag (a deleted member left out); the family report with the
--   member count and the mailing address; religious men and women apart; another type's or unknown column ids and an unknown type answer nothing; update,
--   search, delete, update of a deleted report (0); another parish reads nothing.
-- Plan check (2026-11-16, development database, 20,000 families with one member each, rolled back): the member report with all 50 columns page 1 535 ms, the
--   export size (20,000 rows, 50 columns) 3.9 s, the family report's last page 261 ms. A parish has a few thousand members, and the export is a rare action.

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ParishCodeCounter_CodeKind' AND parent_object_id = OBJECT_ID(N'Parish.CodeCounter')
           AND definition NOT LIKE N'%<=(10)%')
BEGIN
    ALTER TABLE Parish.CodeCounter DROP CONSTRAINT CK_ParishCodeCounter_CodeKind;
    ALTER TABLE Parish.CodeCounter ADD CONSTRAINT CK_ParishCodeCounter_CodeKind CHECK (CodeKind BETWEEN 1 AND 10);
END
GO

IF OBJECT_ID(N'Parish.CustomReportColumn', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CustomReportColumn
    (
        Id            int           NOT NULL,
        ReportType    tinyint       NOT NULL,
        Category      nvarchar(50)  NOT NULL,
        CategoryOrder tinyint       NOT NULL,
        Label         nvarchar(100) NOT NULL,
        ColumnName    sysname       NOT NULL,
        SortOrder     smallint      NOT NULL,
        ValueKind     tinyint       NOT NULL,
        CONSTRAINT PK_CustomReportColumn PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_CustomReportColumn_ReportType CHECK (ReportType IN (1, 2, 3, 6, 7)),
        CONSTRAINT CK_CustomReportColumn_ValueKind CHECK (ValueKind IN (0, 1, 2))
    );
    CREATE UNIQUE INDEX UX_CustomReportColumn_Type_Column ON Parish.CustomReportColumn (ReportType, ColumnName);
END
GO

MERGE Parish.CustomReportColumn AS t
USING (VALUES
    (1, 1, N'Family Details', 1, N'Family Id', N'FamilyCode', 1, 0),
    (2, 1, N'Family Details', 1, N'Family Name', N'FamilyName', 2, 0),
    (3, 1, N'Family Details', 1, N'Home Phone', N'FamilyHomePhone', 3, 0),
    (4, 1, N'Family Details', 1, N'Family Email', N'FamilyEmail', 4, 0),
    (5, 1, N'Family Details', 1, N'Family Registered Date', N'FamilyRegisteredOn', 5, 1),
    (6, 1, N'Family Details', 1, N'Mission Parish', N'MissionParishName', 6, 0),
    (7, 1, N'Family Details', 1, N'Base Community', N'BaseCommunityName', 7, 0),
    (8, 1, N'Member Details', 2, N'Member Id', N'MemberCode', 8, 0),
    (9, 1, N'Member Details', 2, N'Prefix', N'Prefix', 9, 0),
    (10, 1, N'Member Details', 2, N'First Name', N'FirstName', 10, 0),
    (11, 1, N'Member Details', 2, N'Middle Name', N'MiddleName', 11, 0),
    (12, 1, N'Member Details', 2, N'Last Name', N'LastName', 12, 0),
    (13, 1, N'Member Details', 2, N'Gender', N'Gender', 13, 0),
    (14, 1, N'Member Details', 2, N'Date Of Birth', N'DateOfBirth', 14, 1),
    (15, 1, N'Member Details', 2, N'Age', N'Age', 15, 2),
    (16, 1, N'Member Details', 2, N'Marital Status', N'MaritalStatus', 16, 0),
    (17, 1, N'Member Details', 2, N'Relationship To Head', N'Relationship', 17, 0),
    (18, 1, N'Member Details', 2, N'Head Of Family', N'IsHeadOfFamily', 18, 0),
    (19, 1, N'Member Details', 2, N'Email', N'Email', 19, 0),
    (20, 1, N'Member Details', 2, N'Mobile Number', N'Mobile', 20, 0),
    (21, 1, N'Member Details', 2, N'Ethnicity', N'Ethnicity', 21, 0),
    (22, 1, N'Member Details', 2, N'Blood Group', N'BloodGroup', 22, 0),
    (23, 1, N'Member Details', 2, N'Occupation', N'Occupation', 23, 0),
    (24, 1, N'Member Details', 2, N'Study Level', N'StudyLevel', 24, 0),
    (25, 1, N'Member Details', 2, N'Status', N'Status', 25, 0),
    (26, 1, N'Member Details', 2, N'Registered Date', N'RegisteredOn', 26, 1),
    (27, 1, N'Physical Address', 3, N'Address Line 1', N'AddressLine1', 27, 0),
    (28, 1, N'Physical Address', 3, N'Address Line 2', N'AddressLine2', 28, 0),
    (29, 1, N'Physical Address', 3, N'City', N'City', 29, 0),
    (30, 1, N'Physical Address', 3, N'State', N'StateName', 30, 0),
    (31, 1, N'Physical Address', 3, N'Zip Code', N'ZipCode', 31, 0),
    (32, 1, N'Physical Address', 3, N'Country', N'CountryName', 32, 0),
    (33, 1, N'Mailing Address', 4, N'Mailing Address Line 1', N'MailingAddressLine1', 33, 0),
    (34, 1, N'Mailing Address', 4, N'Mailing Address Line 2', N'MailingAddressLine2', 34, 0),
    (35, 1, N'Mailing Address', 4, N'Mailing City', N'MailingCity', 35, 0),
    (36, 1, N'Mailing Address', 4, N'Mailing State', N'MailingStateName', 36, 0),
    (37, 1, N'Mailing Address', 4, N'Mailing Zip Code', N'MailingZipCode', 37, 0),
    (38, 1, N'Mailing Address', 4, N'Mailing Country', N'MailingCountryName', 38, 0),
    (39, 1, N'Sacraments', 5, N'Baptism Id', N'BaptismCode', 39, 0),
    (40, 1, N'Sacraments', 5, N'Baptism Date', N'BaptismDate', 40, 1),
    (41, 1, N'Sacraments', 5, N'Baptism Place', N'BaptismPlace', 41, 0),
    (42, 1, N'Sacraments', 5, N'Holy Eucharist Id', N'EucharistCode', 42, 0),
    (43, 1, N'Sacraments', 5, N'Holy Eucharist Date', N'EucharistDate', 43, 1),
    (44, 1, N'Sacraments', 5, N'Holy Eucharist Place', N'EucharistPlace', 44, 0),
    (45, 1, N'Sacraments', 5, N'Confirmation Id', N'ConfirmationCode', 45, 0),
    (46, 1, N'Sacraments', 5, N'Confirmation Date', N'ConfirmationDate', 46, 1),
    (47, 1, N'Sacraments', 5, N'Confirmation Place', N'ConfirmationPlace', 47, 0),
    (48, 1, N'Sacraments', 5, N'Matrimony Id', N'MarriageCode', 48, 0),
    (49, 1, N'Sacraments', 5, N'Marriage Date', N'MarriageDate', 49, 1),
    (50, 1, N'Sacraments', 5, N'Marriage Place', N'MarriagePlace', 50, 0),
    (101, 2, N'Staff Details', 1, N'Staff Id', N'StaffCode', 1, 0),
    (102, 2, N'Staff Details', 1, N'Prefix', N'Prefix', 2, 0),
    (103, 2, N'Staff Details', 1, N'First Name', N'FirstName', 3, 0),
    (104, 2, N'Staff Details', 1, N'Middle Name', N'MiddleName', 4, 0),
    (105, 2, N'Staff Details', 1, N'Last Name', N'LastName', 5, 0),
    (106, 2, N'Staff Details', 1, N'Role', N'RoleName', 6, 0),
    (107, 2, N'Staff Details', 1, N'Date Of Birth', N'DateOfBirth', 7, 1),
    (108, 2, N'Staff Details', 1, N'Age', N'Age', 8, 2),
    (109, 2, N'Staff Details', 1, N'Blood Group', N'BloodGroup', 9, 0),
    (110, 2, N'Staff Details', 1, N'Mission Parish', N'MissionParishName', 10, 0),
    (111, 2, N'Staff Details', 1, N'Status', N'Status', 11, 0),
    (112, 2, N'Staff Details', 1, N'Added Date', N'AddedOn', 12, 1),
    (113, 2, N'Contact Information', 2, N'Login Email', N'Email', 13, 0),
    (114, 2, N'Contact Information', 2, N'Contact Email', N'ContactEmail', 14, 0),
    (115, 2, N'Contact Information', 2, N'Mobile Number', N'Mobile', 15, 0),
    (116, 2, N'Physical Address', 3, N'Address Line 1', N'AddressLine1', 16, 0),
    (117, 2, N'Physical Address', 3, N'Address Line 2', N'AddressLine2', 17, 0),
    (118, 2, N'Physical Address', 3, N'City', N'City', 18, 0),
    (119, 2, N'Physical Address', 3, N'State', N'StateName', 19, 0),
    (120, 2, N'Physical Address', 3, N'Zip Code', N'ZipCode', 20, 0),
    (121, 2, N'Physical Address', 3, N'Country', N'CountryName', 21, 0),
    (122, 2, N'Mailing Address', 4, N'Mailing Address Line 1', N'MailingAddressLine1', 22, 0),
    (123, 2, N'Mailing Address', 4, N'Mailing Address Line 2', N'MailingAddressLine2', 23, 0),
    (124, 2, N'Mailing Address', 4, N'Mailing City', N'MailingCity', 24, 0),
    (125, 2, N'Mailing Address', 4, N'Mailing State', N'MailingStateName', 25, 0),
    (126, 2, N'Mailing Address', 4, N'Mailing Zip Code', N'MailingZipCode', 26, 0),
    (127, 2, N'Mailing Address', 4, N'Mailing Country', N'MailingCountryName', 27, 0),
    (201, 3, N'Family Details', 1, N'Family Id', N'FamilyCode', 1, 0),
    (202, 3, N'Family Details', 1, N'Family Name', N'FamilyName', 2, 0),
    (203, 3, N'Family Details', 1, N'Head Of Family', N'HeadOfFamily', 3, 0),
    (204, 3, N'Family Details', 1, N'Home Phone', N'HomePhone', 4, 0),
    (205, 3, N'Family Details', 1, N'Email', N'Email', 5, 0),
    (206, 3, N'Family Details', 1, N'Registered Date', N'RegisteredOn', 6, 1),
    (207, 3, N'Family Details', 1, N'Status', N'Status', 7, 0),
    (208, 3, N'Family Details', 1, N'Total Members', N'MemberCount', 8, 2),
    (209, 3, N'Family Details', 1, N'Mission Parish', N'MissionParishName', 9, 0),
    (210, 3, N'Family Details', 1, N'Base Community', N'BaseCommunityName', 10, 0),
    (211, 3, N'Physical Address', 2, N'Address Line 1', N'AddressLine1', 11, 0),
    (212, 3, N'Physical Address', 2, N'Address Line 2', N'AddressLine2', 12, 0),
    (213, 3, N'Physical Address', 2, N'City', N'City', 13, 0),
    (214, 3, N'Physical Address', 2, N'State', N'StateName', 14, 0),
    (215, 3, N'Physical Address', 2, N'Zip Code', N'ZipCode', 15, 0),
    (216, 3, N'Physical Address', 2, N'Country', N'CountryName', 16, 0),
    (217, 3, N'Mailing Address', 3, N'Mailing Address Line 1', N'MailingAddressLine1', 17, 0),
    (218, 3, N'Mailing Address', 3, N'Mailing Address Line 2', N'MailingAddressLine2', 18, 0),
    (219, 3, N'Mailing Address', 3, N'Mailing City', N'MailingCity', 19, 0),
    (220, 3, N'Mailing Address', 3, N'Mailing State', N'MailingStateName', 20, 0),
    (221, 3, N'Mailing Address', 3, N'Mailing Zip Code', N'MailingZipCode', 21, 0),
    (222, 3, N'Mailing Address', 3, N'Mailing Country', N'MailingCountryName', 22, 0),
    (301, 6, N'Personal Details', 1, N'Prefix', N'Prefix', 1, 0),
    (302, 6, N'Personal Details', 1, N'First Name', N'FirstName', 2, 0),
    (303, 6, N'Personal Details', 1, N'Middle Name', N'MiddleName', 3, 0),
    (304, 6, N'Personal Details', 1, N'Last Name', N'LastName', 4, 0),
    (305, 6, N'Personal Details', 1, N'Designation', N'Designation', 5, 0),
    (306, 6, N'Personal Details', 1, N'Date Of Birth', N'DateOfBirth', 6, 1),
    (307, 6, N'Personal Details', 1, N'Age', N'Age', 7, 2),
    (308, 6, N'Personal Details', 1, N'Blood Group', N'BloodGroup', 8, 0),
    (309, 6, N'Personal Details', 1, N'Mission Parish', N'MissionParishName', 9, 0),
    (310, 6, N'Contact Information', 2, N'Mobile Number', N'Mobile', 10, 0),
    (311, 6, N'Contact Information', 2, N'Email', N'Email', 11, 0),
    (312, 6, N'Physical Address', 3, N'Address Line 1', N'AddressLine1', 12, 0),
    (313, 6, N'Physical Address', 3, N'Address Line 2', N'AddressLine2', 13, 0),
    (314, 6, N'Physical Address', 3, N'City', N'City', 14, 0),
    (315, 6, N'Physical Address', 3, N'State', N'StateName', 15, 0),
    (316, 6, N'Physical Address', 3, N'Zip Code', N'ZipCode', 16, 0),
    (317, 6, N'Physical Address', 3, N'Country', N'CountryName', 17, 0),
    (318, 6, N'Mailing Address', 4, N'Mailing Address Line 1', N'MailingAddressLine1', 18, 0),
    (319, 6, N'Mailing Address', 4, N'Mailing Address Line 2', N'MailingAddressLine2', 19, 0),
    (320, 6, N'Mailing Address', 4, N'Mailing City', N'MailingCity', 20, 0),
    (321, 6, N'Mailing Address', 4, N'Mailing State', N'MailingStateName', 21, 0),
    (322, 6, N'Mailing Address', 4, N'Mailing Zip Code', N'MailingZipCode', 22, 0),
    (323, 6, N'Mailing Address', 4, N'Mailing Country', N'MailingCountryName', 23, 0),
    (401, 7, N'Personal Details', 1, N'Prefix', N'Prefix', 1, 0),
    (402, 7, N'Personal Details', 1, N'First Name', N'FirstName', 2, 0),
    (403, 7, N'Personal Details', 1, N'Middle Name', N'MiddleName', 3, 0),
    (404, 7, N'Personal Details', 1, N'Last Name', N'LastName', 4, 0),
    (405, 7, N'Personal Details', 1, N'Designation', N'Designation', 5, 0),
    (406, 7, N'Personal Details', 1, N'Date Of Birth', N'DateOfBirth', 6, 1),
    (407, 7, N'Personal Details', 1, N'Age', N'Age', 7, 2),
    (408, 7, N'Personal Details', 1, N'Blood Group', N'BloodGroup', 8, 0),
    (409, 7, N'Personal Details', 1, N'Mission Parish', N'MissionParishName', 9, 0),
    (410, 7, N'Contact Information', 2, N'Mobile Number', N'Mobile', 10, 0),
    (411, 7, N'Contact Information', 2, N'Email', N'Email', 11, 0),
    (412, 7, N'Physical Address', 3, N'Address Line 1', N'AddressLine1', 12, 0),
    (413, 7, N'Physical Address', 3, N'Address Line 2', N'AddressLine2', 13, 0),
    (414, 7, N'Physical Address', 3, N'City', N'City', 14, 0),
    (415, 7, N'Physical Address', 3, N'State', N'StateName', 15, 0),
    (416, 7, N'Physical Address', 3, N'Zip Code', N'ZipCode', 16, 0),
    (417, 7, N'Physical Address', 3, N'Country', N'CountryName', 17, 0),
    (418, 7, N'Mailing Address', 4, N'Mailing Address Line 1', N'MailingAddressLine1', 18, 0),
    (419, 7, N'Mailing Address', 4, N'Mailing Address Line 2', N'MailingAddressLine2', 19, 0),
    (420, 7, N'Mailing Address', 4, N'Mailing City', N'MailingCity', 20, 0),
    (421, 7, N'Mailing Address', 4, N'Mailing State', N'MailingStateName', 21, 0),
    (422, 7, N'Mailing Address', 4, N'Mailing Zip Code', N'MailingZipCode', 22, 0),
    (423, 7, N'Mailing Address', 4, N'Mailing Country', N'MailingCountryName', 23, 0)
) AS s (Id, ReportType, Category, CategoryOrder, Label, ColumnName, SortOrder, ValueKind)
ON t.Id = s.Id
WHEN MATCHED AND (t.ReportType <> s.ReportType OR t.Category <> s.Category OR t.CategoryOrder <> s.CategoryOrder OR t.Label <> s.Label OR t.ColumnName <> s.ColumnName
                  OR t.SortOrder <> s.SortOrder OR t.ValueKind <> s.ValueKind)
    THEN UPDATE SET ReportType = s.ReportType, Category = s.Category, CategoryOrder = s.CategoryOrder, Label = s.Label, ColumnName = s.ColumnName,
                    SortOrder = s.SortOrder, ValueKind = s.ValueKind
WHEN NOT MATCHED BY TARGET
    THEN INSERT (Id, ReportType, Category, CategoryOrder, Label, ColumnName, SortOrder, ValueKind)
         VALUES (s.Id, s.ReportType, s.Category, s.CategoryOrder, s.Label, s.ColumnName, s.SortOrder, s.ValueKind);
GO

IF OBJECT_ID(N'Parish.CustomReport', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CustomReport
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        ParishId    int           NOT NULL,
        Code        nvarchar(30)  NOT NULL,
        ReportType  tinyint       NOT NULL,
        Name        nvarchar(50)  NOT NULL,
        Description nvarchar(500) NULL,
        IsDeleted   bit           NOT NULL CONSTRAINT DF_CustomReport_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_CustomReport_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_CustomReport PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_CustomReport_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_CustomReport_ReportType CHECK (ReportType IN (1, 2, 3, 6, 7))
    );
    CREATE UNIQUE INDEX UX_CustomReport_ParishId_Code ON Parish.CustomReport (ParishId, Code);
    CREATE UNIQUE INDEX UX_CustomReport_ParishId_Name ON Parish.CustomReport (ParishId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_CustomReport_List ON Parish.CustomReport (ParishId, Name, Id) INCLUDE (Code, ReportType, Description, CreatedAt) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.CustomReportColumnRef', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.CustomReportColumnRef
    (
        ReportId  int      NOT NULL,
        ColumnId  int      NOT NULL,
        SortOrder smallint NOT NULL,
        CONSTRAINT PK_CustomReportColumnRef PRIMARY KEY CLUSTERED (ReportId, ColumnId),
        CONSTRAINT FK_CustomReportColumnRef_Report FOREIGN KEY (ReportId) REFERENCES Parish.CustomReport (Id),
        CONSTRAINT FK_CustomReportColumnRef_Column FOREIGN KEY (ColumnId) REFERENCES Parish.CustomReportColumn (Id)
    );
END
GO

IF TYPE_ID(N'Parish.CustomReportColumnType') IS NULL
BEGIN
    CREATE TYPE Parish.CustomReportColumnType AS TABLE
    (
        ColumnId  int      NOT NULL PRIMARY KEY,
        SortOrder smallint NOT NULL
    );
END
GO

CREATE OR ALTER VIEW Parish.vw_CustomReportMember
AS
SELECT m.Id, m.ParishId,
       f.Code AS FamilyCode, f.Name AS FamilyName, f.HomePhone AS FamilyHomePhone, f.Email AS FamilyEmail, f.RegisteredOn AS FamilyRegisteredOn,
       mp.Name AS MissionParishName, bc.Name AS BaseCommunityName,
       m.Code AS MemberCode, px.Name AS Prefix, m.FirstName, m.MiddleName, m.LastName,
       CASE m.Gender WHEN 0 THEN N'Male' WHEN 1 THEN N'Female' END AS Gender, m.DateOfBirth,
       DATEDIFF(YEAR, m.DateOfBirth, CAST(SYSUTCDATETIME() AS date)) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, m.DateOfBirth, CAST(SYSUTCDATETIME() AS date)), m.DateOfBirth) > CAST(SYSUTCDATETIME() AS date) THEN 1 ELSE 0 END AS Age,
       CASE m.MaritalStatus WHEN 1 THEN N'Single' WHEN 2 THEN N'Married' END AS MaritalStatus, rt.Name AS Relationship,
       CASE WHEN f.HeadMemberId = m.Id THEN N'Yes' ELSE N'No' END AS IsHeadOfFamily, m.Email, m.Mobile, et.Name AS Ethnicity, bg.Name AS BloodGroup,
       oc.Name AS Occupation, sl.Name AS StudyLevel, CASE WHEN m.IsActive = 1 THEN N'Active' ELSE N'Inactive' END AS Status, CAST(m.CreatedAt AS date) AS RegisteredOn,
       f.AddressLine1, f.AddressLine2, f.City, ps.Name AS StateName, f.ZipCode, pc.Name AS CountryName,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN f.AddressLine1 ELSE f.MailingAddressLine1 END AS MailingAddressLine1,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN f.AddressLine2 ELSE f.MailingAddressLine2 END AS MailingAddressLine2,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN f.City ELSE f.MailingCity END AS MailingCity,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN ps.Name ELSE ms.Name END AS MailingStateName,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN f.ZipCode ELSE f.MailingZipCode END AS MailingZipCode,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN pc.Name ELSE mc.Name END AS MailingCountryName,
       b.Code AS BaptismCode, b.BaptismDate, b.Place AS BaptismPlace, e.Code AS EucharistCode, e.EucharistDate, e.Place AS EucharistPlace,
       c.Code AS ConfirmationCode, c.ConfirmationDate, c.Place AS ConfirmationPlace, x.Code AS MarriageCode, x.MarriageDate, x.Place AS MarriagePlace
FROM Parish.Member AS m
     INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
     LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
     LEFT JOIN Parish.BaseCommunity AS bc ON bc.Id = f.BaseCommunityId
     LEFT JOIN dbo.Prefix AS px ON px.Id = m.PrefixId
     LEFT JOIN Parish.RelationshipType AS rt ON rt.Id = m.RelationshipTypeId
     LEFT JOIN dbo.Ethnicity AS et ON et.Id = m.EthnicityId
     LEFT JOIN dbo.BloodGroup AS bg ON bg.Id = m.BloodGroupId
     LEFT JOIN Parish.Occupation AS oc ON oc.Id = m.OccupationId
     LEFT JOIN Parish.StudyLevel AS sl ON sl.Id = m.StudyLevelId
     LEFT JOIN dbo.State AS ps ON ps.Id = f.StateId
     LEFT JOIN dbo.Country AS pc ON pc.Id = f.CountryId
     LEFT JOIN dbo.State AS ms ON ms.Id = f.MailingStateId
     LEFT JOIN dbo.Country AS mc ON mc.Id = f.MailingCountryId
     LEFT JOIN Parish.Baptism AS b ON b.MemberId = m.Id AND b.IsDeleted = 0
     LEFT JOIN Parish.Eucharist AS e ON e.MemberId = m.Id AND e.IsDeleted = 0
     LEFT JOIN Parish.Confirmation AS c ON c.MemberId = m.Id AND c.IsDeleted = 0
     OUTER APPLY (SELECT TOP (1) mx.Code, mx.MarriageDate, mx.Place
                  FROM Parish.Matrimony AS mx
                  WHERE mx.IsDeleted = 0 AND (mx.GroomMemberId = m.Id OR mx.BrideMemberId = m.Id)
                  ORDER BY mx.MarriageDate DESC, mx.Id DESC) AS x
WHERE m.IsDeleted = 0 AND m.IsArchived = 0;
GO

CREATE OR ALTER VIEW Parish.vw_CustomReportStaff
AS
SELECT s.UserId AS Id, s.ParishId, s.Code AS StaffCode, px.Name AS Prefix, u.FirstName, s.MiddleName, u.LastName, r.Name AS RoleName, s.DateOfBirth,
       DATEDIFF(YEAR, s.DateOfBirth, CAST(SYSUTCDATETIME() AS date)) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, s.DateOfBirth, CAST(SYSUTCDATETIME() AS date)), s.DateOfBirth) > CAST(SYSUTCDATETIME() AS date) THEN 1 ELSE 0 END AS Age,
       bg.Name AS BloodGroup, mp.Name AS MissionParishName, CASE WHEN u.IsActive = 1 THEN N'Active' ELSE N'Inactive' END AS Status, CAST(s.CreatedAt AS date) AS AddedOn,
       u.Email, s.ContactEmail, up.Mobile,
       CASE WHEN up.IsPhysicalSameAsMailing = 1 THEN up.MailingAddressLine1 ELSE up.PhysicalAddressLine1 END AS AddressLine1,
       CASE WHEN up.IsPhysicalSameAsMailing = 1 THEN up.MailingAddressLine2 ELSE up.PhysicalAddressLine2 END AS AddressLine2,
       CASE WHEN up.IsPhysicalSameAsMailing = 1 THEN up.MailingCity ELSE up.PhysicalCity END AS City,
       CASE WHEN up.IsPhysicalSameAsMailing = 1 THEN ms.Name ELSE ps.Name END AS StateName,
       CASE WHEN up.IsPhysicalSameAsMailing = 1 THEN up.MailingZipCode ELSE up.PhysicalZipCode END AS ZipCode,
       CASE WHEN up.IsPhysicalSameAsMailing = 1 THEN mc.Name ELSE pc.Name END AS CountryName,
       up.MailingAddressLine1, up.MailingAddressLine2, up.MailingCity, ms.Name AS MailingStateName, up.MailingZipCode, mc.Name AS MailingCountryName
FROM Parish.Staff AS s
     INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.IsDeleted = 0
     LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
     LEFT JOIN dbo.Prefix AS px ON px.Id = s.PrefixId
     LEFT JOIN dbo.BloodGroup AS bg ON bg.Id = s.BloodGroupId
     LEFT JOIN dbo.Parish AS mp ON mp.Id = s.MissionParishId
     LEFT JOIN Parish.UserProfile AS up ON up.UserId = s.UserId
     LEFT JOIN dbo.State AS ps ON ps.Id = up.PhysicalStateId
     LEFT JOIN dbo.Country AS pc ON pc.Id = up.PhysicalCountryId
     LEFT JOIN dbo.State AS ms ON ms.Id = up.MailingStateId
     LEFT JOIN dbo.Country AS mc ON mc.Id = up.MailingCountryId
WHERE s.IsDeleted = 0 AND s.IsArchived = 0;
GO

CREATE OR ALTER VIEW Parish.vw_CustomReportFamily
AS
SELECT f.Id, f.ParishId, f.Code AS FamilyCode, f.Name AS FamilyName, h.FirstName + N' ' + h.LastName AS HeadOfFamily, f.HomePhone, f.Email, f.RegisteredOn,
       CASE WHEN f.IsActive = 1 THEN N'Active' ELSE N'Inactive' END AS Status,
       (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount,
       mp.Name AS MissionParishName, bc.Name AS BaseCommunityName,
       f.AddressLine1, f.AddressLine2, f.City, ps.Name AS StateName, f.ZipCode, pc.Name AS CountryName,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN f.AddressLine1 ELSE f.MailingAddressLine1 END AS MailingAddressLine1,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN f.AddressLine2 ELSE f.MailingAddressLine2 END AS MailingAddressLine2,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN f.City ELSE f.MailingCity END AS MailingCity,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN ps.Name ELSE ms.Name END AS MailingStateName,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN f.ZipCode ELSE f.MailingZipCode END AS MailingZipCode,
       CASE WHEN f.IsMailingSameAsPhysical = 1 THEN pc.Name ELSE mc.Name END AS MailingCountryName
FROM Parish.Family AS f
     LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId AND h.IsDeleted = 0
     LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
     LEFT JOIN Parish.BaseCommunity AS bc ON bc.Id = f.BaseCommunityId
     LEFT JOIN dbo.State AS ps ON ps.Id = f.StateId
     LEFT JOIN dbo.Country AS pc ON pc.Id = f.CountryId
     LEFT JOIN dbo.State AS ms ON ms.Id = f.MailingStateId
     LEFT JOIN dbo.Country AS mc ON mc.Id = f.MailingCountryId
WHERE f.IsDeleted = 0;
GO

CREATE OR ALTER VIEW Parish.vw_CustomReportReligious
AS
SELECT r.Id, r.ParishId, r.RoleId, px.Name AS Prefix, r.FirstName, r.MiddleName, r.LastName, dg.Name AS Designation, r.DateOfBirth,
       DATEDIFF(YEAR, r.DateOfBirth, CAST(SYSUTCDATETIME() AS date)) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, r.DateOfBirth, CAST(SYSUTCDATETIME() AS date)), r.DateOfBirth) > CAST(SYSUTCDATETIME() AS date) THEN 1 ELSE 0 END AS Age,
       bg.Name AS BloodGroup, mp.Name AS MissionParishName, r.Mobile, r.Email,
       r.AddressLine1, r.AddressLine2, r.City, ps.Name AS StateName, r.ZipCode, pc.Name AS CountryName,
       CASE WHEN r.IsMailingSameAsPhysical = 1 THEN r.AddressLine1 ELSE r.MailingAddressLine1 END AS MailingAddressLine1,
       CASE WHEN r.IsMailingSameAsPhysical = 1 THEN r.AddressLine2 ELSE r.MailingAddressLine2 END AS MailingAddressLine2,
       CASE WHEN r.IsMailingSameAsPhysical = 1 THEN r.City ELSE r.MailingCity END AS MailingCity,
       CASE WHEN r.IsMailingSameAsPhysical = 1 THEN ps.Name ELSE ms.Name END AS MailingStateName,
       CASE WHEN r.IsMailingSameAsPhysical = 1 THEN r.ZipCode ELSE r.MailingZipCode END AS MailingZipCode,
       CASE WHEN r.IsMailingSameAsPhysical = 1 THEN pc.Name ELSE mc.Name END AS MailingCountryName
FROM dbo.ReligiousPerson AS r
     LEFT JOIN dbo.Prefix AS px ON px.Id = r.PrefixId
     LEFT JOIN dbo.Designation AS dg ON dg.Id = r.DesignationId
     LEFT JOIN dbo.BloodGroup AS bg ON bg.Id = r.BloodGroupId
     LEFT JOIN dbo.Parish AS mp ON mp.Id = r.MissionParishId
     LEFT JOIN dbo.State AS ps ON ps.Id = r.StateId
     LEFT JOIN dbo.Country AS pc ON pc.Id = r.CountryId
     LEFT JOIN dbo.State AS ms ON ms.Id = r.MailingStateId
     LEFT JOIN dbo.Country AS mc ON mc.Id = r.MailingCountryId
WHERE r.IsDeleted = 0 AND r.ParishId IS NOT NULL;
GO

CREATE OR ALTER PROCEDURE Parish.usp_CustomReport_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int                                    = NULL,
    @ReportType     tinyint                                = NULL,
    @Name           nvarchar(50)                           = NULL,
    @Description    nvarchar(500)                          = NULL,
    @Columns        Parish.CustomReportColumnType READONLY,
    @UserId         int                                    = NULL,
    @PageNumber     int                                    = 1,
    @PageSize       int                                    = 10,
    @Search         nvarchar(100)                          = NULL,
    @SortBy         nvarchar(50)                           = NULL,
    @SortDescending bit                                    = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @CustomReportKind tinyint = 10;

    IF @ActionId IN (1, 2)
    BEGIN
        IF @ActionId = 2
            SELECT @ReportType = ReportType FROM Parish.CustomReport WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.CustomReport WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Columns)
           OR EXISTS (SELECT 1 FROM @Columns AS x WHERE NOT EXISTS (SELECT 1 FROM Parish.CustomReportColumn AS c WHERE c.Id = x.ColumnId AND c.ReportType = @ReportType))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.CustomReport WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                DECLARE @NextNumber int;
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @CustomReportKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @CustomReportKind, @NextNumber);
                END

                INSERT INTO Parish.CustomReport (ParishId, Code, ReportType, Name, Description, CreatedBy)
                VALUES (@ParishId,
                        N'CR/' + CASE @ReportType WHEN 1 THEN N'MR' WHEN 2 THEN N'SR' WHEN 3 THEN N'FR' WHEN 6 THEN N'RMR' ELSE N'RWR' END + N'/' + RIGHT(N'000' + CAST(@NextNumber AS nvarchar(10)), 4),
                        @ReportType, @Name, @Description, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.CustomReport
                SET Name = @Name, Description = @Description, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

                DELETE FROM Parish.CustomReportColumnRef WHERE ReportId = @Id;
            END

            INSERT INTO Parish.CustomReportColumnRef (ReportId, ColumnId, SortOrder)
            SELECT @Id, x.ColumnId, ROW_NUMBER() OVER (ORDER BY x.SortOrder, x.ColumnId)
            FROM @Columns AS x;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.CustomReport
        SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.Code, r.ReportType, r.Name, r.Description, r.CreatedAt
        FROM Parish.CustomReport AS r
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0;

        SELECT c.Id, c.Category, c.Label, c.ColumnName, c.ValueKind
        FROM Parish.CustomReportColumnRef AS x
             INNER JOIN Parish.CustomReport AS r ON r.Id = x.ReportId AND r.ParishId = @ParishId AND r.IsDeleted = 0
             INNER JOIN Parish.CustomReportColumn AS c ON c.Id = x.ColumnId
        WHERE x.ReportId = @Id
        ORDER BY x.SortOrder;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.CustomReport AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN r.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN r.Code END DESC,
                 CASE WHEN @SortBy = N'reportType' AND @SortDescending = 0 THEN r.ReportType END ASC,
                 CASE WHEN @SortBy = N'reportType' AND @SortDescending = 1 THEN r.ReportType END DESC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 1 THEN r.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN r.Name END DESC,
                 r.Name ASC,
                 r.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Code, r.ReportType, r.Name, r.Description, r.CreatedAt,
               (SELECT COUNT(1) FROM Parish.CustomReportColumnRef AS x WHERE x.ReportId = r.Id) AS ColumnCount
        FROM @Page AS pg
             INNER JOIN Parish.CustomReport AS r ON r.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.CustomReport AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@Search IS NULL OR r.Name LIKE @Search + N'%' OR r.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id, c.Category, c.Label, c.ColumnName, c.ValueKind
        FROM Parish.CustomReportColumn AS c
        WHERE c.ReportType = @ReportType
        ORDER BY c.CategoryOrder, c.SortOrder;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_CustomReport_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_CustomReport_Run
    @ParishId   int,
    @ReportType tinyint,
    @Columns    Parish.CustomReportColumnType READONLY,
    @PageNumber int = 1,
    @PageSize   int = 10
AS
BEGIN
    SET NOCOUNT ON;

    -- The view and its fixed order per type: constants of this procedure, never values of the request.
    DECLARE @View sysname = CASE @ReportType WHEN 1 THEN N'vw_CustomReportMember' WHEN 2 THEN N'vw_CustomReportStaff' WHEN 3 THEN N'vw_CustomReportFamily'
                                              WHEN 6 THEN N'vw_CustomReportReligious' WHEN 7 THEN N'vw_CustomReportReligious' END;
    DECLARE @OrderBy nvarchar(100) = CASE @ReportType WHEN 3 THEN N'[FamilyName], [Id]' ELSE N'[LastName], [FirstName], [Id]' END;
    DECLARE @RoleId int = CASE @ReportType WHEN 6 THEN 8 WHEN 7 THEN 9 END;
    DECLARE @Chosen TABLE (Position int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL, Category nvarchar(50) NOT NULL, Label nvarchar(100) NOT NULL,
                           ColumnName sysname NOT NULL, ValueKind tinyint NOT NULL);

    -- The whitelist: a chosen column is used only when it is a catalogue column of the type and a column of the type's view.
    INSERT INTO @Chosen (Id, Category, Label, ColumnName, ValueKind)
    SELECT c.Id, c.Category, c.Label, sc.name, c.ValueKind
    FROM @Columns AS x
         INNER JOIN Parish.CustomReportColumn AS c ON c.Id = x.ColumnId AND c.ReportType = @ReportType
         INNER JOIN sys.columns AS sc ON sc.object_id = OBJECT_ID(N'Parish.' + @View) AND sc.name = c.ColumnName
    ORDER BY x.SortOrder, x.ColumnId;

    SELECT Id, Category, Label, ColumnName, ValueKind FROM @Chosen ORDER BY Position;

    IF @View IS NULL OR NOT EXISTS (SELECT 1 FROM @Chosen)
    BEGIN
        SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
        SELECT 0 AS TotalCount;
        RETURN;
    END

    DECLARE @SelectList nvarchar(max) = (SELECT STRING_AGG(CAST(QUOTENAME(ColumnName) AS nvarchar(max)), N', ') WITHIN GROUP (ORDER BY Position) FROM @Chosen);
    DECLARE @Sql nvarchar(max) = N'SELECT [Id] AS [RowKey], ' + @SelectList + N' FROM Parish.' + QUOTENAME(@View) + N' WHERE ParishId = @ParishId'
                                 + CASE WHEN @RoleId IS NULL THEN N'' ELSE N' AND RoleId = @RoleId' END
                                 + N' ORDER BY ' + @OrderBy + N' OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;';
    EXEC sys.sp_executesql @Sql, N'@ParishId int, @RoleId int, @PageNumber int, @PageSize int',
         @ParishId = @ParishId, @RoleId = @RoleId, @PageNumber = @PageNumber, @PageSize = @PageSize;

    IF @ReportType = 1
        SELECT COUNT(1) AS TotalCount FROM Parish.Member AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;
    ELSE IF @ReportType = 2
        SELECT COUNT(1) AS TotalCount FROM Parish.vw_CustomReportStaff AS s WHERE s.ParishId = @ParishId;
    ELSE IF @ReportType = 3
        SELECT COUNT(1) AS TotalCount FROM Parish.Family AS f WHERE f.ParishId = @ParishId AND f.IsDeleted = 0;
    ELSE
        SELECT COUNT(1) AS TotalCount FROM dbo.ReligiousPerson AS r WHERE r.ParishId = @ParishId AND r.RoleId = @RoleId AND r.IsDeleted = 0;
END
GO
