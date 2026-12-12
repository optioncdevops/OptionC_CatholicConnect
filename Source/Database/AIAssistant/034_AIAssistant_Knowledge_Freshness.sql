-- AIAssistant, token savings stage 3: KNOWLEDGE FRESHNESS. The chat answers from the PUBLISHED knowledge catalog; when a menu page of the Diocese or Parish portal is added, removed or moved, the catalog is
-- stale and the chat answers from old knowledge. This read-only procedure compares the LIVE menu table of each active portal (KnowledgePortal.MenuTable: Diocese.ModuleFeature, Parish.ModuleFeature) with the
-- Published version of that portal and reports what staff must work on. It changes nothing. Safe to run more than once (CREATE OR ALTER). Depends on 016 (catalog tables) and 029 (FaqEntry).
-- (The offline check that needs no database is scripts/ai-knowledge/Test-AIKnowledgeDrift.ps1; Doc/Backend/AIKnowledgeExtractor.md, "Keeping the catalog current".)
--
-- AIAssistant.usp_Knowledge_Freshness  @ActionId (first parameter, in order with no gap; an unknown value ends in THROW):
--   1 = summary (One): one row per ACTIVE portal (or the one named by @PortalCode): PortalCode, PortalName, MenuAvailable (0 when the menu table named in KnowledgePortal.MenuTable does not exist or lacks
--       Id, Title, RoutePath or IsActive: nothing is then compared), MenuPageCount (active menu rows with a route), PublishedVersionId / PublishedVersionNumber / PublishedAt / PublishedPageCount (NULL / 0 when the
--       portal has no Published version), HasOpenDraft, DraftVersionId, DraftCreatedAt, DraftAgeDays, UncoveredCount, OrphanedCount, ThinCount, FaqNeedsReviewCount and IsUpToDate (1 only when the menu is
--       readable, a version is Published and all four counts are 0).
--   2 = detail list (Two): one page of the findings, then TotalCount. Filters @PortalCode and @Kind (1 uncovered, 2 orphaned, 3 thin; NULL = all). Columns: RowKey, PortalCode, PortalName, Kind, KindName,
--       PageTitle, RoutePath, Reason, SourceFeatureId. Sort whitelist @SortBy: Portal (default), Kind, Page, Route, Reason; @SortDescending; the unique tie-breaker is (PortalCode, Kind, ItemId).
--
-- The three kinds (the rules reuse what the extractor counts as a page: an ACTIVE menu row with a non-blank RoutePath; a row without a route is a module, not a page):
--   1 UNCOVERED  an active menu row with a route that no Published PAGE covers: matched first on KnowledgePage.SourceFeatureId = menu Id, then on RoutePath. (A menu row whose route moved still has its page by Id:
--                that page is reported as ORPHANED "the menu route changed", so the route change is one finding, not two.)
--   2 ORPHANED   a Published page whose menu row was removed, is switched off, or now has another route; a page with no SourceFeatureId is orphaned when no active menu row has its route.
--   3 THIN       a Published page with no purpose text (PurposeEn empty) or with no action (the extractor writes one action per endpoint of the page's menu feature, so no action = no endpoint).
-- FaqNeedsReviewCount is the same flag the FAQ list computes (script 031): an Active entry (Status 2) of the portal whose KnowledgeVersionNumber is NULL or lower than the Published version number (0 when the
-- portal has no Published version).
-- A portal's menu table name comes only from KnowledgePortal.MenuTable (staff-seeded, one name per portal); it is checked with OBJECT_ID and quoted with QUOTENAME before it reaches the one dynamic statement,
-- which only reads Id, Title, RoutePath and IsActive. PERMISSION: because that statement is dynamic SQL it runs as the CALLER and ownership chaining does not apply to it, so the login that calls this procedure (the API login) needs SELECT on the menu tables of every active portal (Diocese.ModuleFeature, Parish.ModuleFeature) as well as EXECUTE on this procedure; without it the read of that table fails with a permission error, or the menu reads as not available (MenuAvailable = 0) and nothing is compared. PAGING: the procedure applies @PageNumber and @PageSize exactly as given (it does not clamp them): the validator of the staff page is authoritative (page size 1 to 100).
-- The work is set based: the menu rows (a few hundred) and the Published pages (a few hundred) go into temp tables once, every finding is one INSERT.
-- Indexes used: UX_KnowledgeVersion_OnePublished, UX_KnowledgeVersion_OneDraft (one row per portal), UX_KnowledgePage_Version_Code (the Published pages by VersionId), UX_KnowledgeAction_Page_Code (the
-- EXISTS of an action), IX_FaqEntry_PortalStatus (the FAQ count). Run with sqlcmd -C -I -b -f 65001 -d optionccom_parish.
SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Knowledge_Freshness
    @ActionId       int,
    @PortalCode     varchar(30) = NULL,
    @Kind           tinyint     = NULL,
    @PageNumber     int         = 1,
    @PageSize       int         = 10,
    @SortBy         nvarchar(50) = NULL,
    @SortDescending bit         = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;

    -- the portals in scope, with their Published version and open Draft (one row each by the filtered unique indexes)
    CREATE TABLE #Portal
    (
        Code           varchar(30)   NOT NULL PRIMARY KEY,
        Name           nvarchar(100) NOT NULL,
        MenuTable      nvarchar(100) NULL,
        MenuAvailable  bit           NOT NULL,
        PublishedId    int           NULL,
        PublishedNo    int           NULL,
        PublishedAt    datetime2     NULL,
        DraftId        int           NULL,
        DraftCreatedAt datetime2     NULL
    );
    INSERT INTO #Portal (Code, Name, MenuTable, MenuAvailable, PublishedId, PublishedNo, PublishedAt, DraftId, DraftCreatedAt)
    SELECT p.Code, p.Name, p.MenuTable,
           CASE WHEN p.MenuTable IS NOT NULL AND OBJECT_ID(p.MenuTable, N'U') IS NOT NULL
                     AND (SELECT COUNT(1) FROM sys.columns AS c WHERE c.object_id = OBJECT_ID(p.MenuTable, N'U') AND c.name IN (N'Id', N'Title', N'RoutePath', N'IsActive')) = 4 THEN 1 ELSE 0 END,
           pub.Id, pub.VersionNumber, pub.PublishedAt, dr.Id, dr.CreatedAt
    FROM AIAssistant.KnowledgePortal AS p
    LEFT JOIN AIAssistant.KnowledgeVersion AS pub ON pub.PortalCode = p.Code AND pub.Status = 2
    LEFT JOIN AIAssistant.KnowledgeVersion AS dr ON dr.PortalCode = p.Code AND dr.Status = 1
    WHERE p.IsActive = 1 AND (@PortalCode IS NULL OR p.Code = @PortalCode);

    -- the live menu of every portal whose menu table can be read: one dynamic statement, the names checked above and quoted here
    CREATE TABLE #Menu
    (
        PortalCode varchar(30)   NOT NULL,
        Id         int           NOT NULL,
        Title      nvarchar(200) NOT NULL,
        RoutePath  nvarchar(200) NULL,
        IsActive   bit           NOT NULL,
        PRIMARY KEY (PortalCode, Id)
    );
    DECLARE @MenuSql nvarchar(max) =
    (
        SELECT STRING_AGG(CAST(N'SELECT ' + QUOTENAME(p.Code, N'''') + N' AS PortalCode, f.Id, f.Title, f.RoutePath, f.IsActive FROM '
                              + QUOTENAME(PARSENAME(p.MenuTable, 2)) + N'.' + QUOTENAME(PARSENAME(p.MenuTable, 1)) + N' AS f' AS nvarchar(max)), N' UNION ALL ')
        FROM #Portal AS p
        WHERE p.MenuAvailable = 1
    );
    IF @MenuSql IS NOT NULL
    BEGIN
        SET @MenuSql = N'INSERT INTO #Menu (PortalCode, Id, Title, RoutePath, IsActive) ' + @MenuSql + N';';
        EXEC sys.sp_executesql @MenuSql;
    END;

    -- the Published pages (Kind 1) of those portals, with the two facts the thin check needs
    CREATE TABLE #Pub
    (
        PageId          int           NOT NULL PRIMARY KEY,
        PortalCode      varchar(30)   NOT NULL,
        Title           nvarchar(200) NOT NULL,
        RoutePath       nvarchar(200) NULL,
        SourceFeatureId int           NULL,
        HasPurpose      bit           NOT NULL,
        HasAction       bit           NOT NULL
    );
    INSERT INTO #Pub (PageId, PortalCode, Title, RoutePath, SourceFeatureId, HasPurpose, HasAction)
    SELECT kp.Id, pt.Code, kp.TitleEn, kp.RoutePath, kp.SourceFeatureId,
           CASE WHEN NULLIF(LTRIM(RTRIM(kp.PurposeEn)), N'') IS NULL THEN 0 ELSE 1 END,
           CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.KnowledgeAction AS a WHERE a.PageId = kp.Id) THEN 1 ELSE 0 END
    FROM #Portal AS pt
    INNER JOIN AIAssistant.KnowledgePage AS kp ON kp.VersionId = pt.PublishedId AND kp.Kind = 1;

    -- the findings: ItemId is the menu row Id for kind 1 and the page Id for kinds 2 and 3, so (PortalCode, Kind, ItemId) is unique
    CREATE TABLE #Finding
    (
        PortalCode      varchar(30)   NOT NULL,
        Kind            tinyint       NOT NULL,
        ItemId          int           NOT NULL,
        PageTitle       nvarchar(200) NOT NULL,
        RoutePath       nvarchar(200) NULL,
        Reason          nvarchar(200) NOT NULL,
        SourceFeatureId int           NULL,
        PRIMARY KEY (PortalCode, Kind, ItemId)
    );

    -- 1 uncovered: an active menu page that no Published page covers by menu id or by route
    INSERT INTO #Finding (PortalCode, Kind, ItemId, PageTitle, RoutePath, Reason, SourceFeatureId)
    SELECT m.PortalCode, 1, m.Id, m.Title, m.RoutePath, N'No published page covers this menu page.', m.Id
    FROM #Menu AS m
    WHERE m.IsActive = 1 AND NULLIF(LTRIM(RTRIM(m.RoutePath)), N'') IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM #Pub AS u WHERE u.PortalCode = m.PortalCode AND u.SourceFeatureId = m.Id)
      AND NOT EXISTS (SELECT 1 FROM #Pub AS u WHERE u.PortalCode = m.PortalCode AND u.RoutePath = m.RoutePath);

    -- 2 orphaned: a Published page whose menu row is gone, switched off or on another route (only for a portal whose menu could be read)
    INSERT INTO #Finding (PortalCode, Kind, ItemId, PageTitle, RoutePath, Reason, SourceFeatureId)
    SELECT u.PortalCode, 2, u.PageId, u.Title, u.RoutePath,
           CASE WHEN u.SourceFeatureId IS NULL THEN N'No active menu row has this route.'
                WHEN m.Id IS NULL THEN N'The menu row was removed.'
                WHEN m.IsActive = 0 THEN N'The menu row is switched off.'
                ELSE N'The menu route changed.' END,
           u.SourceFeatureId
    FROM #Pub AS u
    INNER JOIN #Portal AS pt ON pt.Code = u.PortalCode AND pt.MenuAvailable = 1
    LEFT JOIN #Menu AS m ON m.PortalCode = u.PortalCode AND m.Id = u.SourceFeatureId
    WHERE (u.SourceFeatureId IS NOT NULL AND (m.Id IS NULL OR m.IsActive = 0 OR m.RoutePath IS NULL OR m.RoutePath <> u.RoutePath))
       OR (u.SourceFeatureId IS NULL AND NOT EXISTS (SELECT 1 FROM #Menu AS x WHERE x.PortalCode = u.PortalCode AND x.IsActive = 1 AND x.RoutePath = u.RoutePath));

    -- 3 thin: a Published page with no purpose text or no action
    INSERT INTO #Finding (PortalCode, Kind, ItemId, PageTitle, RoutePath, Reason, SourceFeatureId)
    SELECT u.PortalCode, 3, u.PageId, u.Title, u.RoutePath,
           CASE WHEN u.HasPurpose = 0 AND u.HasAction = 0 THEN N'No purpose text and no actions.'
                WHEN u.HasPurpose = 0 THEN N'No purpose text.'
                ELSE N'No actions or endpoints.' END,
           u.SourceFeatureId
    FROM #Pub AS u
    WHERE u.HasPurpose = 0 OR u.HasAction = 0;

    IF @ActionId = 1        -- summary: one row per active portal
    BEGIN
        SELECT pt.Code AS PortalCode, pt.Name AS PortalName, pt.MenuAvailable,
               (SELECT COUNT(1) FROM #Menu AS m WHERE m.PortalCode = pt.Code AND m.IsActive = 1 AND NULLIF(LTRIM(RTRIM(m.RoutePath)), N'') IS NOT NULL) AS MenuPageCount,
               pt.PublishedId AS PublishedVersionId, pt.PublishedNo AS PublishedVersionNumber, pt.PublishedAt,
               (SELECT COUNT(1) FROM #Pub AS u WHERE u.PortalCode = pt.Code) AS PublishedPageCount,
               CAST(CASE WHEN pt.DraftId IS NULL THEN 0 ELSE 1 END AS bit) AS HasOpenDraft,
               pt.DraftId AS DraftVersionId, pt.DraftCreatedAt,
               CASE WHEN pt.DraftCreatedAt IS NULL THEN NULL ELSE DATEDIFF(DAY, pt.DraftCreatedAt, SYSUTCDATETIME()) END AS DraftAgeDays,
               c.UncoveredCount, c.OrphanedCount, c.ThinCount, q.FaqNeedsReviewCount,
               CAST(CASE WHEN pt.MenuAvailable = 1 AND pt.PublishedId IS NOT NULL AND c.UncoveredCount + c.OrphanedCount + c.ThinCount + q.FaqNeedsReviewCount = 0 THEN 1 ELSE 0 END AS bit) AS IsUpToDate
        FROM #Portal AS pt
        CROSS APPLY (SELECT COUNT(CASE WHEN f.Kind = 1 THEN 1 END) AS UncoveredCount, COUNT(CASE WHEN f.Kind = 2 THEN 1 END) AS OrphanedCount, COUNT(CASE WHEN f.Kind = 3 THEN 1 END) AS ThinCount
                     FROM #Finding AS f WHERE f.PortalCode = pt.Code) AS c
        CROSS APPLY (SELECT COUNT(1) AS FaqNeedsReviewCount
                     FROM AIAssistant.FaqEntry AS e
                     WHERE pt.PublishedNo IS NOT NULL AND e.PortalCode = pt.Code AND e.Status = 2 AND ISNULL(e.KnowledgeVersionNumber, 0) < pt.PublishedNo) AS q
        ORDER BY pt.Code;
    END
    ELSE IF @ActionId = 2   -- detail list: one page of the findings, then the total count
    BEGIN
        SELECT CONCAT(f.PortalCode, N':', f.Kind, N':', f.ItemId) AS RowKey, f.PortalCode, pt.Name AS PortalName, f.Kind,
               CASE f.Kind WHEN 1 THEN 'Uncovered' WHEN 2 THEN 'Orphaned' ELSE 'Thin' END AS KindName,
               f.PageTitle, f.RoutePath, f.Reason, f.SourceFeatureId
        FROM #Finding AS f
        INNER JOIN #Portal AS pt ON pt.Code = f.PortalCode
        WHERE @Kind IS NULL OR f.Kind = @Kind
        ORDER BY CASE WHEN @SortBy = N'Kind' AND @SortDescending = 0 THEN f.Kind END ASC,
                 CASE WHEN @SortBy = N'Kind' AND @SortDescending = 1 THEN f.Kind END DESC,
                 CASE WHEN @SortBy = N'Page' AND @SortDescending = 0 THEN f.PageTitle END ASC,
                 CASE WHEN @SortBy = N'Page' AND @SortDescending = 1 THEN f.PageTitle END DESC,
                 CASE WHEN @SortBy = N'Route' AND @SortDescending = 0 THEN f.RoutePath END ASC,
                 CASE WHEN @SortBy = N'Route' AND @SortDescending = 1 THEN f.RoutePath END DESC,
                 CASE WHEN @SortBy = N'Reason' AND @SortDescending = 0 THEN f.Reason END ASC,
                 CASE WHEN @SortBy = N'Reason' AND @SortDescending = 1 THEN f.Reason END DESC,
                 CASE WHEN ISNULL(@SortBy, N'Portal') = N'Portal' AND @SortDescending = 0 THEN f.PortalCode END ASC,
                 CASE WHEN ISNULL(@SortBy, N'Portal') = N'Portal' AND @SortDescending = 1 THEN f.PortalCode END DESC,
                 f.PortalCode, f.Kind, f.ItemId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM #Finding AS f WHERE @Kind IS NULL OR f.Kind = @Kind;
    END;
END
GO
