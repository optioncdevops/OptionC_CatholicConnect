-- AIAssistant knowledge catalog: plan and timing check at realistic volume (backend-api-standards 0.28 item 8), scripts 016 and 017.
--   AIAssistant.usp_Knowledge_Manage @ActionId = 9   the HOT READ (the Published pack of one route), the call the chat makes before every model call
--   AIAssistant.usp_Knowledge_Manage @ActionId = 11  the review list of the pages of a version (paged, sorted, searched, with the total count)
--   AIAssistant.usp_Knowledge_RenderPacks            rendering the packs of a whole version (the publish step, informational)
-- Seeded inside one transaction and ROLLED BACK at the end: 5 versions of the donor portal (4 Archived of 25,000 pages and the Published one of 100,000 pages), 3 fields
-- per page (so 200,000 pages and 600,000 field rows), packs of about 600 characters. A real portal has a few hundred pages: this is a 300 to 1000 times margin.
-- Run ONLY on a scratch database:  sqlcmd -S .\SQLEXPRESS -E -C -I -b -d aiassistant_scratch -i db-plan-knowledge.sql
-- Read: the STATISTICS lines (logical reads, elapsed ms) and the STATISTICS PROFILE operator lines (the plan as rows: Index Seek, Clustered Index Seek, no Scan).
SET NOCOUNT ON;
IF DB_NAME() NOT LIKE N'%[_]scratch' BEGIN RAISERROR (N'Refusing to run: the database name must end in _scratch.', 16, 1); RETURN; END;

BEGIN TRANSACTION;

DECLARE @Published int;
;WITH n AS (SELECT TOP (4) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects)
INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, BuildLabel) SELECT 'donor', i, 3, CONCAT(N'plan check ', i) FROM n;
INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, BuildLabel) VALUES ('donor', 5, 2, N'plan check published');
SET @Published = CAST(SCOPE_IDENTITY() AS int);

-- 100,000 pages in the Published version, 25,000 in each Archived one (routes /p1 ... /p100000 repeat across versions, as real routes do).
;WITH n AS (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.KnowledgePage (VersionId, Code, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, SortOrder, ContentHash, PackText, PackTokenEstimate)
SELECT @Published, CONCAT(N'page-', i), 1, CONCAT(N'/p', i), CONCAT(N'Page Title ', i), CONCAT(N'Titulo ', i), N'Plan check page.', i % 500,
       HASHBYTES('SHA2_256', CONCAT(N'x', i)),
       CONCAT(N'P|/p', i, N'|Page Title ', i, N'|Titulo ', i, N'||Plan check page.', NCHAR(10), REPLICATE(CAST(N'F|Some Field|Text|r|100|0' + NCHAR(10) AS nvarchar(max)), 20)), 150
FROM n;
;WITH n AS (SELECT TOP (25000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b)
INSERT INTO AIAssistant.KnowledgePage (VersionId, Code, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, SortOrder, ContentHash, PackText, PackTokenEstimate)
SELECT v.Id, CONCAT(N'page-', n.i), 1, CONCAT(N'/p', n.i), CONCAT(N'Page Title ', n.i), CONCAT(N'Titulo ', n.i), N'Plan check page.', n.i % 500,
       HASHBYTES('SHA2_256', CONCAT(N'y', n.i)), CONCAT(N'P|/p', n.i, N'|old'), 5
FROM n CROSS JOIN AIAssistant.KnowledgeVersion AS v WHERE v.PortalCode = 'donor' AND v.Status = 3;

INSERT INTO AIAssistant.KnowledgeField (PageId, Code, LabelEn, DataType, IsRequired, MaxLength, Sensitivity, SortOrder)
SELECT p.Id, CONCAT(N'field-', f.n), CONCAT(N'Field ', f.n), N'Text', 1, 100, 0, f.n
FROM AIAssistant.KnowledgePage AS p CROSS JOIN (VALUES (1), (2), (3)) AS f (n)
WHERE p.VersionId IN (SELECT Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = 'donor');

UPDATE STATISTICS AIAssistant.KnowledgeVersion;
UPDATE STATISTICS AIAssistant.KnowledgePage;
UPDATE STATISTICS AIAssistant.KnowledgeField;

SELECT (SELECT COUNT(1) FROM AIAssistant.KnowledgePage) AS PagesSeeded, (SELECT COUNT(1) FROM AIAssistant.KnowledgeField) AS FieldsSeeded;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;
PRINT N'--- HOT READ, a route in the middle of the Published version (plan operators follow)';
SET STATISTICS PROFILE ON;
EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 9, @PortalCode = 'donor', @RoutePath = N'/p73211';
SET STATISTICS PROFILE OFF;
PRINT N'--- HOT READ, again (warm), another route';
EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 9, @PortalCode = 'donor', @RoutePath = N'/p5';
PRINT N'--- HOT READ, a route that does not exist (no row)';
EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 9, @PortalCode = 'donor', @RoutePath = N'/nothing';
PRINT N'--- review list of the pages of the Published version, page 1 (default order), 20 rows';
EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 11, @VersionId = @Published, @PageNumber = 1, @PageSize = 20;
PRINT N'--- review list, route prefix search';
EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 11, @VersionId = @Published, @Search = N'/p7321', @PageNumber = 1, @PageSize = 20;
PRINT N'--- review list, deep page 4000 sorted by title (sorts the whole version: the worst case of a screen that is not used at this size)';
EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 11, @VersionId = @Published, @PageNumber = 4000, @PageSize = 20, @SortBy = N'Title';
PRINT N'--- list of versions';
EXEC AIAssistant.usp_Knowledge_Manage @ActionId = 10, @PortalCode = 'donor', @PageNumber = 1, @PageSize = 20;
SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;

PRINT N'--- render the packs of the 100,000 pages of one version (informational: the publish step, ONE time per build)';
DECLARE @Rendered int, @Started datetime2 = SYSUTCDATETIME();
EXEC AIAssistant.usp_Knowledge_RenderPacks @VersionId = @Published, @RowsRendered = @Rendered OUTPUT;
SELECT @Rendered AS PagesRendered, DATEDIFF(MILLISECOND, @Started, SYSUTCDATETIME()) AS ElapsedMs;

ROLLBACK TRANSACTION;
