-- AIAssistant, knowledge catalog alignment (2026-12-09, owner requirement: "all the knowledge base needs to be properly aligned"). Two changes, safe to run more than once. Depends on 016, 018 and 034.
--
-- 1. AIAssistant.usp_Knowledge_Freshness (CREATE OR ALTER of script 034, same parameters and result sets). The extractor now also publishes the SUB-PAGES of each portal: the routes that are not menu rows
--    (the add and edit forms, details, print and import pages). A sub-page has SourceFeatureId NULL and a page (Kind 1) as its parent, and is NOT an orphan when no menu row has its route.
--    THIN is stricter: a Published page is thin when it has no purpose text, or has fields but none states a required flag, a maximum length or a pattern, or has an action whose endpoint has no
--    summary. (A page with no action is no longer thin: print pages, Coming Soon pages and detail pages legitimately call nothing.) Reason lists every cause.
-- 2. Two staff rules, one per portal (Scope, Advise, Topic; not locked, editable on the AI Rules page): the assistant serves ONLY the portal it is on, and who may open or change a page. Each is in the
--    rules pack of its portal only (PortalScope), so the shared text is written once in the rules pack and never repeated in a page pack. Added through usp_Guardrail_Manage ActionId 1 (event row,
--    audit row and ConfigVersion bump), only when the code does not exist yet.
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

    -- the Published pages (Kind 1), with the facts the findings need
    CREATE TABLE #Pub
    (
        PageId          int           NOT NULL PRIMARY KEY,
        PortalCode      varchar(30)   NOT NULL,
        Title           nvarchar(200) NOT NULL,
        RoutePath       nvarchar(200) NULL,
        SourceFeatureId int           NULL,
        IsSubPage       bit           NOT NULL,
        HasPurpose      bit           NOT NULL,
        FieldsNoRule    bit           NOT NULL,
        EndpointNoText  bit           NOT NULL
    );
    INSERT INTO #Pub (PageId, PortalCode, Title, RoutePath, SourceFeatureId, IsSubPage, HasPurpose, FieldsNoRule, EndpointNoText)
    SELECT kp.Id, pt.Code, kp.TitleEn, kp.RoutePath, kp.SourceFeatureId,
           CASE WHEN kp.SourceFeatureId IS NULL AND EXISTS (SELECT 1 FROM AIAssistant.KnowledgePage AS par WHERE par.Id = kp.ParentId AND par.Kind = 1) THEN 1 ELSE 0 END,
           CASE WHEN NULLIF(LTRIM(RTRIM(kp.PurposeEn)), N'') IS NULL THEN 0 ELSE 1 END,
           CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.KnowledgeField AS f WHERE f.PageId = kp.Id)
                     AND NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeField AS f WHERE f.PageId = kp.Id AND (f.IsRequired = 1 OR f.MaxLength IS NOT NULL OR NULLIF(f.PatternText, N'') IS NOT NULL)) THEN 1 ELSE 0 END,
           CASE WHEN EXISTS (SELECT 1 FROM AIAssistant.KnowledgeAction AS a
                             WHERE a.PageId = kp.Id AND a.EndpointCode IS NOT NULL
                               AND NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeEndpoint AS e WHERE e.VersionId = kp.VersionId AND e.Code = a.EndpointCode AND NULLIF(LTRIM(RTRIM(e.Summary)), N'') IS NOT NULL)) THEN 1 ELSE 0 END
    FROM #Portal AS pt
    INNER JOIN AIAssistant.KnowledgePage AS kp ON kp.VersionId = pt.PublishedId AND kp.Kind = 1;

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

    -- 2 orphaned: a Published menu page whose menu row is gone, switched off or on another route (a sub-page, which the menu does not list, is never an orphan)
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
       OR (u.SourceFeatureId IS NULL AND u.IsSubPage = 0 AND NOT EXISTS (SELECT 1 FROM #Menu AS x WHERE x.PortalCode = u.PortalCode AND x.IsActive = 1 AND x.RoutePath = u.RoutePath));

    -- 3 thin (strict): no purpose text, fields that state no required flag, maximum length or pattern, or an action whose endpoint has no summary
    INSERT INTO #Finding (PortalCode, Kind, ItemId, PageTitle, RoutePath, Reason, SourceFeatureId)
    SELECT u.PortalCode, 3, u.PageId, u.Title, u.RoutePath,
           CONCAT_WS(N' ', CASE WHEN u.HasPurpose = 0 THEN N'No purpose text.' END,
                           CASE WHEN u.FieldsNoRule = 1 THEN N'No field states a required flag or a limit.' END,
                           CASE WHEN u.EndpointNoText = 1 THEN N'An endpoint has no description.' END),
           u.SourceFeatureId
    FROM #Pub AS u
    WHERE u.HasPurpose = 0 OR u.FieldsNoRule = 1 OR u.EndpointNoText = 1;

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

-- Portal separation in the rules pack: one staff rule per portal (not locked, Advise, only in the rules pack of that portal).
DECLARE @DioceseEs nvarchar(400) = N'Solo puedo ayudar con el portal de la Di' + NCHAR(243) + N'cesis.';
IF NOT EXISTS (SELECT 1 FROM AIAssistant.GuardrailRule WHERE Code = 'PORTAL_ONLY_DIOCESE')
    EXEC AIAssistant.usp_Guardrail_Manage @ActionId = 1, @Code = 'PORTAL_ONLY_DIOCESE', @Category = 'Scope', @Effect = 'Advise', @Subject = 'Topic', @PortalScope = 'diocese',
         @InstructionEn = N'You serve only the Diocese portal. Explain only Diocese portal pages; if asked about the Parish portal or another portal, say that you can help only in this one. A role sees a page only when User Rights grant it; Read Only roles view, Read/Write roles change.',
         @MessageEn = N'I can only help with the Diocese portal.', @MessageEs = @DioceseEs, @IsActive = 1, @UserId = NULL;
GO
IF NOT EXISTS (SELECT 1 FROM AIAssistant.GuardrailRule WHERE Code = 'PORTAL_ONLY_PARISH')
    EXEC AIAssistant.usp_Guardrail_Manage @ActionId = 1, @Code = 'PORTAL_ONLY_PARISH', @Category = 'Scope', @Effect = 'Advise', @Subject = 'Topic', @PortalScope = 'parish',
         @InstructionEn = N'You serve only the Parish portal. Explain only Parish portal pages; if asked about the Diocese portal or another portal, say that you can help only in this one. A role sees a page only when User Rights grant it; Read Only roles view, Read/Write roles change.',
         @MessageEn = N'I can only help with the Parish portal.', @MessageEs = N'Solo puedo ayudar con el portal de la Parroquia.', @IsActive = 1, @UserId = NULL;
GO
