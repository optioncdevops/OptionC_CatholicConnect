-- AIAssistant.usp_Knowledge_Manage: build, review, publish and read the KNOWLEDGE CATALOG (tables of script 016). Safe to run more than once. Depends on 001 and 016.
-- Also in this script: AIAssistant.usp_Knowledge_RenderPacks, the internal helper that turns the normalized rows of a Draft into the compact pack text (format in the
-- header of script 016). The runtime calls only ActionId 9 (and, for glossary lookups, 13); the extractor calls 1, 2, 4, 5, 6; Acutis staff review with 7, 10, 11, 14,
-- publish with 8 and discard with 12.
--
-- @ActionId, in ascending order with no gaps:
--   1  = create a Draft for a portal (DefaultNumber.One): @PortalCode, @BuildLabel, @UserId. One row: Id = the new version id, VersionNumber, ExistingDraftId.
--        Id -1 = the portal does not exist or is not active, Id -2 = the portal already has an open Draft (ExistingDraftId); nothing is written.
--   2  = bulk upsert pages into a Draft (Two): @VersionId, @Json = an array of pages, each with its fields, actions, files and related pages (shape below),
--        @ReplaceAll = 1 also removes the Draft pages that are not in the array. A page is matched by Code (its Id stays), its children are replaced as a set.
--        One row: RowsAffected = pages written (-1 = not a Draft, -2 = the JSON is missing or invalid), FieldsWritten, ActionsWritten, FileRulesWritten,
--        RelationsWritten, PagesRemoved. The packs of the written pages are cleared (rendered again by 6, 7 and 8).
--   3  = RESERVED (Three; a published or archived catalog is never deleted and a Draft is discarded with 12: the action ends in THROW).
--   4  = bulk upsert endpoints into a Draft (Four): @VersionId, @Json = an array of endpoints, @ReplaceAll. One row: RowsAffected (-1 not a Draft, -2 bad JSON).
--   5  = bulk upsert glossary terms into a Draft (Five): @VersionId, @Json = an array of terms, @ReplaceAll. One row: RowsAffected (-1, -2 as above).
--   6  = render the packs of a Draft (Six): @VersionId, @PageCode (NULL = every page). One row: RowsAffected = pages rendered, -1 = not a Draft.
--   7  = diff a version against the portal's Published version (Seven): @VersionId, paging. A Draft is rendered first. Result sets: one summary row (PagesAdded,
--        PagesChanged, PagesRemoved, PagesUnchanged, TermsAdded, TermsChanged, TermsRemoved, PublishedVersionId), one page of the changed pages (PageCode, Change =
--        Added / Changed / Removed, RoutePath, TitleEn, DraftHash, PublishedHash; sort PageCode or Change), then the total count. No Published version = all Added.
--   8  = publish a Draft (Eight): @VersionId, @UserId. ONE transaction: renders every pack, validates, archives the previous Published version, publishes this one, bumps
--        ConfigVersion and writes ConfigAuditLog. One row Id = the version id, VersionNumber, PreviousVersionId, PageCount, TermCount, or a negative Id:
--        -1 not found or not a Draft, -2 nothing to publish (no page), -3 the Draft has problems (a second result set lists them: PageCode, Problem), -4 identical
--        to the Published version (nothing changed). The previous Published version stays the one the chat reads until this commit.
--   9  = THE HOT READ (Nine): the Published pack of one page: @PortalCode, @RoutePath. One row (VersionId, VersionNumber, PageCode, PackText, PackTokenEstimate,
--        ContentHash) or no row. Reads only a Published version: never a Draft. One index seek on the Published version and one on (version, route).
--   10 = list versions (Ten): optional @PortalCode, @Status, @Search (build label prefix), paged; one page, then the total count. Sort VersionNumber, Status, CreatedAt;
--        no sort = portal, newest first.
--   11 = list the pages of a version (Eleven): @VersionId, optional @ParentId, @Search (a text starting with / matches the route by prefix, any other the English
--        title by prefix), paged; no pack text in a list (PackTokenEstimate only). Sort Title, Route, Code, SortOrder (default).
--   12 = discard a Draft (Twelve): @VersionId, @UserId. Status 4; the rows are kept. One row RowsAffected (1, or -1 = not a Draft).
--   13 = glossary of the Published version of a portal (Thirteen): @PortalCode, optional @Search (prefix of the English or Spanish term), paged; terms, then total.
--   14 = the changed lines of one page against the Published page (Fourteen): @VersionId, @PageCode; rows Change (Added / Removed) and Line.
--
-- @Json shape of ActionId 2 (every key but code and titleEn / titleEs optional; the sample is in Source/Tests/Database/AIAssistant/phase-1/db-test-knowledge.ps1):
--   [ { "code":"sample-registry", "parent":"sample-module", "kind":1, "route":"/sample-registry", "titleEn":"..", "titleEs":"..", "purposeEn":"..", "purposeEs":"..",
--       "sourceFeatureId":12, "sortOrder":3,
--       "fields":  [ { "code":"name", "labelEn":"Record Name", "labelEs":"..", "type":"Text", "required":true, "maxLength":100, "pattern":null, "sensitivity":0, "sortOrder":1 } ],
--       "actions": [ { "code":"add", "titleEn":"..", "titleEs":"..", "descriptionEn":"..", "verb":"create", "right":2, "risk":1, "confirm":true, "destructive":false,
--                      "endpoint":"Sample.Save", "sortOrder":1 } ],
--       "files":   [ { "code":"logo", "action":null, "kind":"logo", "extensions":"jpg,png", "maxMb":2, "required":false, "maxCount":1 } ],
--       "related": [ "sample-other" ] } ]
--   For a change verb "right" defaults to 2 and "confirm" to true; for read and other they default to 1 and false. "action" in a file names an action code of the same page.
-- ActionId 4: [ { "code":"Sample.Save", "service":"Sample", "controller":"Sample", "action":"SaveSample", "method":"POST", "route":"/api/v1/Sample/SaveSample",
--                 "summary":"..", "procedure":"Sample.usp_Sample_Manage", "procedureActionId":1 } ]
-- ActionId 5: [ { "termEn":"Baptism", "termEs":"Bautismo", "meaningEn":"..", "meaningEs":"..", "synonyms":"christening, bautizo" } ]
-- Text that goes into a pack is stored with | replaced by / and line breaks by a space, so a pack line can never be broken or forged by catalog text.
--
-- References by code (a page's parent, a related page, an action's endpoint) are checked when the Draft is published (ActionId 8, Id -3), not when it is uploaded, so
-- an extractor can send its batches in any order.
-- Indexes used: UX_KnowledgeVersion_OnePublished, UX_KnowledgeVersion_OneDraft, UX_KnowledgeVersion_Portal_Number, UX_KnowledgePage_Version_Route (hot read),
-- UX_KnowledgePage_Version_Code, IX_KnowledgePage_Version_Sort, IX_KnowledgePage_Version_Title, IX_KnowledgePage_ParentId, UX_KnowledgeEndpoint_Version_Code,
-- UX_KnowledgeTerm_Version_TermEn, IX_KnowledgeTerm_Version_TermEs, the PageId indexes of the child tables.
-- Plan and timing at 100,000 pages: Source/Tests/Database/AIAssistant/phase-1/db-plan-knowledge.sql.
SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Knowledge_RenderPacks
    @VersionId    int,
    @PageCode     nvarchar(100) = NULL,   -- NULL = every page of the version
    @RowsRendered int           = 0 OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The pages to render.
    CREATE TABLE #Target (PageId int NOT NULL PRIMARY KEY);
    INSERT INTO #Target (PageId)
    SELECT p.Id FROM AIAssistant.KnowledgePage AS p WHERE p.VersionId = @VersionId AND (@PageCode IS NULL OR p.Code = @PageCode);

    -- The menu path of a page: the English titles of its ancestors joined by > (at most 8 levels; a longer or circular chain gets no path and fails the publish).
    CREATE TABLE #Menu (PageId int NOT NULL PRIMARY KEY, MenuPath nvarchar(1000) NOT NULL);
    ;WITH up AS
    (
        SELECT p.Id AS PageId, p.ParentId AS AncestorId, CAST(N'' AS nvarchar(1000)) AS MenuPath, 0 AS Depth
        FROM AIAssistant.KnowledgePage AS p INNER JOIN #Target AS t ON t.PageId = p.Id
        UNION ALL
        SELECT u.PageId, a.ParentId, CAST(CASE WHEN u.MenuPath = N'' THEN a.TitleEn ELSE a.TitleEn + N'>' + u.MenuPath END AS nvarchar(1000)), u.Depth + 1
        FROM up AS u
        INNER JOIN AIAssistant.KnowledgePage AS a ON a.Id = u.AncestorId
        WHERE u.Depth < 8
    )
    INSERT INTO #Menu (PageId, MenuPath)
    SELECT PageId, MenuPath FROM up WHERE AncestorId IS NULL;

    -- The lines of each kind, one grouped statement per child table (one ordering per statement), and the extra text only the hash covers: the values the pack leaves out.
    CREATE TABLE #F (PageId int NOT NULL PRIMARY KEY, Lines nvarchar(max) NOT NULL, Extra nvarchar(max) NOT NULL);
    INSERT INTO #F (PageId, Lines, Extra)
    SELECT fl.PageId,
           STRING_AGG(CAST(CONCAT(N'F|', fl.LabelEn, N'|', fl.DataType, N'|', CASE WHEN fl.IsRequired = 1 THEN N'r' ELSE N'o' END, N'|', fl.MaxLength, N'|', fl.Sensitivity,
                                  CASE WHEN fl.PatternText IS NULL THEN N'' ELSE N'|' + fl.PatternText END) AS nvarchar(max)), NCHAR(10)) WITHIN GROUP (ORDER BY fl.SortOrder, fl.Code),
           STRING_AGG(CAST(CONCAT(fl.Code, N'~', fl.LabelEs, N'~', fl.SortOrder) AS nvarchar(max)), NCHAR(10)) WITHIN GROUP (ORDER BY fl.SortOrder, fl.Code)
    FROM AIAssistant.KnowledgeField AS fl INNER JOIN #Target AS t ON t.PageId = fl.PageId
    GROUP BY fl.PageId;

    CREATE TABLE #A (PageId int NOT NULL PRIMARY KEY, Lines nvarchar(max) NOT NULL, Extra nvarchar(max) NOT NULL);
    INSERT INTO #A (PageId, Lines, Extra)
    SELECT ac.PageId,
           STRING_AGG(CAST(CONCAT(N'A|', ac.Code, N'|', ac.TitleEn, N'|', ac.Verb, N'|', CASE WHEN ac.RequiredRight = 2 THEN N'W' ELSE N'R' END, N'|', ac.RiskLevel, N'|',
                                  CASE WHEN ac.IsDestructive = 1 THEN N'CD' WHEN ac.RequiresConfirmation = 1 THEN N'C' ELSE N'-' END, N'|',
                                  ISNULL(e.HttpMethod + N' ' + e.Route, N'-'),
                                  CASE WHEN ac.DescriptionEn IS NULL THEN N'' ELSE N'|' + ac.DescriptionEn END) AS nvarchar(max)), NCHAR(10)) WITHIN GROUP (ORDER BY ac.SortOrder, ac.Code),
           STRING_AGG(CAST(CONCAT(ac.Code, N'~', ac.TitleEs, N'~', ac.SortOrder, N'~', ac.EndpointCode, N'~', e.ServiceName, N'~', e.ControllerName, N'~', e.ActionName, N'~', e.Summary, N'~',
                                  e.ProcedureName, N'~', e.ProcedureActionId) AS nvarchar(max)), NCHAR(10)) WITHIN GROUP (ORDER BY ac.SortOrder, ac.Code)
    FROM AIAssistant.KnowledgeAction AS ac
    INNER JOIN #Target AS t ON t.PageId = ac.PageId
    LEFT JOIN AIAssistant.KnowledgeEndpoint AS e ON e.VersionId = @VersionId AND e.Code = ac.EndpointCode
    GROUP BY ac.PageId;

    CREATE TABLE #X (PageId int NOT NULL PRIMARY KEY, Lines nvarchar(max) NOT NULL, Extra nvarchar(max) NOT NULL);
    INSERT INTO #X (PageId, Lines, Extra)
    SELECT z.PageId,
           STRING_AGG(CAST(CONCAT(N'X|', ISNULL(z.ActionCode, N'*'), N'|', z.FileKind, N'|', z.AllowedExtensions, N'|', z.MaxSizeMb, N'|',
                                  CASE WHEN z.IsRequired = 1 THEN N'r' ELSE N'o' END, N'|', z.MaxCount) AS nvarchar(max)), NCHAR(10)) WITHIN GROUP (ORDER BY z.Ord, z.Code),
           STRING_AGG(CAST(z.Code AS nvarchar(max)), NCHAR(10)) WITHIN GROUP (ORDER BY z.Ord, z.Code)
    FROM (SELECT fr.PageId, fr.Code, fr.FileKind, fr.AllowedExtensions, fr.MaxSizeMb, fr.IsRequired, fr.MaxCount, ac.Code AS ActionCode, ISNULL(ac.SortOrder, -1) AS Ord
          FROM AIAssistant.KnowledgeFileRule AS fr
          INNER JOIN #Target AS t ON t.PageId = fr.PageId
          LEFT JOIN AIAssistant.KnowledgeAction AS ac ON ac.Id = fr.ActionId) AS z
    GROUP BY z.PageId;
    CREATE TABLE #L (PageId int NOT NULL PRIMARY KEY, Lines nvarchar(max) NOT NULL);
    INSERT INTO #L (PageId, Lines)
    SELECT rl.PageId,
           STRING_AGG(CAST(CONCAT(N'L|', ISNULL(tp.RoutePath, rl.RelatedPageCode), N'|', ISNULL(tp.TitleEn, N'')) AS nvarchar(max)), NCHAR(10)) WITHIN GROUP (ORDER BY rl.SortOrder, rl.RelatedPageCode)
    FROM AIAssistant.KnowledgeRelation AS rl
    INNER JOIN #Target AS t ON t.PageId = rl.PageId
    LEFT JOIN AIAssistant.KnowledgePage AS tp ON tp.VersionId = @VersionId AND tp.Code = rl.RelatedPageCode
    GROUP BY rl.PageId;

    -- Pack text (what the model reads) and the extra text only the hash covers, one row per page, set based. A page with no #Menu row (a chain that never ends) is
    -- rendered with an empty path, so every page always gets a pack; the publish check rejects that chain.
    CREATE TABLE #Render (PageId int NOT NULL PRIMARY KEY, Pack nvarchar(max) NOT NULL, Extra nvarchar(max) NOT NULL);
    INSERT INTO #Render (PageId, Pack, Extra)
    SELECT p.Id,
           CONCAT_WS(NCHAR(10),
                     CONCAT(N'P|', ISNULL(p.RoutePath, N'-'), N'|', p.TitleEn, N'|', p.TitleEs, N'|', ISNULL(m.MenuPath, N''), N'|', ISNULL(p.PurposeEn, N'')),
                     f.Lines, a.Lines, x.Lines, l.Lines),
           CONCAT(p.Code, NCHAR(30), p.ParentCode, NCHAR(30), p.PurposeEs, NCHAR(30), p.SourceFeatureId, NCHAR(30), p.Kind, NCHAR(30), p.SortOrder, NCHAR(30), f.Extra, NCHAR(30), a.Extra, NCHAR(30), x.Extra)
    FROM AIAssistant.KnowledgePage AS p
    INNER JOIN #Target AS t ON t.PageId = p.Id
    LEFT JOIN #Menu AS m ON m.PageId = p.Id
    LEFT JOIN #F AS f ON f.PageId = p.Id
    LEFT JOIN #A AS a ON a.PageId = p.Id
    LEFT JOIN #X AS x ON x.PageId = p.Id
    LEFT JOIN #L AS l ON l.PageId = p.Id;

    UPDATE p
    SET PackText = r.Pack,
        PackTokenEstimate = CAST((LEN(r.Pack) + 3) / 4 AS int),
        ContentHash = HASHBYTES('SHA2_256', CONCAT(r.Pack, NCHAR(30), r.Extra)),
        UpdatedAt = SYSUTCDATETIME()
    FROM AIAssistant.KnowledgePage AS p
    INNER JOIN #Render AS r ON r.PageId = p.Id;
    SET @RowsRendered = @@ROWCOUNT;
END
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_Knowledge_Manage
    @ActionId       int,
    @VersionId      int            = NULL,
    @PortalCode     varchar(30)    = NULL,
    @BuildLabel     nvarchar(100)  = NULL,
    @Json           nvarchar(max)  = NULL,
    @ReplaceAll     bit            = 0,
    @RoutePath      nvarchar(200)  = NULL,
    @PageCode       nvarchar(100)  = NULL,
    @ParentId       int            = NULL,
    @Status         tinyint        = NULL,
    @UserId         int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Characters that must never reach a pack: the field separator, line breaks and the record separator are replaced one for one (TRANSLATE).
    DECLARE @From nvarchar(10) = N'|' + NCHAR(13) + NCHAR(10) + NCHAR(30);
    DECLARE @To   nvarchar(10) = N'/   ';

    IF @ActionId = 1        -- create a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @ExistingDraft int, @NextNumber int, @NewVersion int;

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgePortal WHERE Code = @PortalCode AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Id, CAST(NULL AS int) AS VersionNumber, CAST(NULL AS int) AS ExistingDraftId;
                RETURN;
            END;

            SELECT @ExistingDraft = Id FROM AIAssistant.KnowledgeVersion WITH (UPDLOCK, HOLDLOCK) WHERE PortalCode = @PortalCode AND Status = 1;
            IF @ExistingDraft IS NOT NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Id, CAST(NULL AS int) AS VersionNumber, @ExistingDraft AS ExistingDraftId;
                RETURN;
            END;

            SELECT @NextNumber = ISNULL(MAX(VersionNumber), 0) + 1 FROM AIAssistant.KnowledgeVersion WITH (UPDLOCK, HOLDLOCK) WHERE PortalCode = @PortalCode;
            INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, BuildLabel, CreatedBy) VALUES (@PortalCode, @NextNumber, 1, @BuildLabel, @UserId);
            SET @NewVersion = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'KnowledgeVersion', CONVERT(nvarchar(50), @NewVersion), N'DraftCreated', NULL,
                    (SELECT @PortalCode AS PortalCode, @NextNumber AS VersionNumber, @BuildLabel AS BuildLabel FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @UserId);
            COMMIT TRANSACTION;
            SELECT @NewVersion AS Id, @NextNumber AS VersionNumber, CAST(NULL AS int) AS ExistingDraftId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- bulk upsert pages into a Draft
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion WHERE Id = @VersionId AND Status = 1)
            BEGIN
                SELECT -1 AS RowsAffected, 0 AS FieldsWritten, 0 AS ActionsWritten, 0 AS FileRulesWritten, 0 AS RelationsWritten, 0 AS PagesRemoved;
                RETURN;
            END;
            IF @Json IS NULL OR ISJSON(@Json) <> 1
            BEGIN
                SELECT -2 AS RowsAffected, 0 AS FieldsWritten, 0 AS ActionsWritten, 0 AS FileRulesWritten, 0 AS RelationsWritten, 0 AS PagesRemoved;
                RETURN;
            END;

            BEGIN TRANSACTION;
            DECLARE @PagesWritten int, @FieldsWritten int = 0, @ActionsWritten int = 0, @FilesWritten int = 0, @RelationsWritten int = 0, @PagesRemoved int = 0;

            CREATE TABLE #UpPage
            (
                Code nvarchar(100) NOT NULL PRIMARY KEY, ParentCode nvarchar(100) NULL, Kind tinyint NOT NULL, RoutePath nvarchar(200) NULL,
                TitleEn nvarchar(200) NOT NULL, TitleEs nvarchar(200) NOT NULL, PurposeEn nvarchar(1000) NULL, PurposeEs nvarchar(1000) NULL,
                SourceFeatureId int NULL, SortOrder int NOT NULL, FieldsJson nvarchar(max) NULL, ActionsJson nvarchar(max) NULL, FilesJson nvarchar(max) NULL,
                RelatedJson nvarchar(max) NULL, PageId int NULL
            );
            INSERT INTO #UpPage (Code, ParentCode, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, PurposeEs, SourceFeatureId, SortOrder, FieldsJson, ActionsJson, FilesJson, RelatedJson)
            SELECT j.code, j.parentCode, ISNULL(j.kind, 1), TRANSLATE(NULLIF(LTRIM(RTRIM(j.route)), N''), @From, @To), TRANSLATE(j.titleEn, @From, @To), j.titleEs,
                   TRANSLATE(j.purposeEn, @From, @To), j.purposeEs, j.sourceFeatureId, ISNULL(j.sortOrder, 0), j.fields, j.actions, j.files, j.related
            FROM OPENJSON(@Json) WITH (code nvarchar(100) '$.code', parentCode nvarchar(100) '$.parent', kind tinyint '$.kind', route nvarchar(200) '$.route',
                                       titleEn nvarchar(200) '$.titleEn', titleEs nvarchar(200) '$.titleEs', purposeEn nvarchar(1000) '$.purposeEn',
                                       purposeEs nvarchar(1000) '$.purposeEs', sourceFeatureId int '$.sourceFeatureId', sortOrder int '$.sortOrder',
                                       fields nvarchar(max) '$.fields' AS JSON, actions nvarchar(max) '$.actions' AS JSON, files nvarchar(max) '$.files' AS JSON,
                                       related nvarchar(max) '$.related' AS JSON) AS j;
            SET @PagesWritten = @@ROWCOUNT;

            IF @ReplaceAll = 1   -- the Draft becomes exactly the array: remove the pages that are not in it (a Draft only; a Published version is never changed)
            BEGIN
                DECLARE @Gone TABLE (Id int NOT NULL PRIMARY KEY);
                INSERT INTO @Gone (Id)
                SELECT p.Id FROM AIAssistant.KnowledgePage AS p
                WHERE p.VersionId = @VersionId AND NOT EXISTS (SELECT 1 FROM #UpPage AS u WHERE u.Code = p.Code);
                SET @PagesRemoved = @@ROWCOUNT;
                UPDATE AIAssistant.KnowledgePage SET ParentId = NULL WHERE VersionId = @VersionId AND ParentId IS NOT NULL;
                DELETE x FROM AIAssistant.KnowledgeFileRule AS x INNER JOIN @Gone AS g ON g.Id = x.PageId;
                DELETE x FROM AIAssistant.KnowledgeRelation AS x INNER JOIN @Gone AS g ON g.Id = x.PageId;
                DELETE x FROM AIAssistant.KnowledgeAction AS x INNER JOIN @Gone AS g ON g.Id = x.PageId;
                DELETE x FROM AIAssistant.KnowledgeField AS x INNER JOIN @Gone AS g ON g.Id = x.PageId;
                DELETE x FROM AIAssistant.KnowledgePage AS x INNER JOIN @Gone AS g ON g.Id = x.Id;
            END;

            MERGE AIAssistant.KnowledgePage AS target
            USING #UpPage AS source
            ON target.VersionId = @VersionId AND target.Code = source.Code
            WHEN MATCHED THEN
                UPDATE SET ParentCode = source.ParentCode, Kind = source.Kind, RoutePath = source.RoutePath, TitleEn = source.TitleEn, TitleEs = source.TitleEs,
                           PurposeEn = source.PurposeEn, PurposeEs = source.PurposeEs, SourceFeatureId = source.SourceFeatureId, SortOrder = source.SortOrder,
                           PackText = NULL, PackTokenEstimate = NULL, ContentHash = NULL, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (VersionId, ParentCode, Code, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, PurposeEs, SourceFeatureId, SortOrder)
                VALUES (@VersionId, source.ParentCode, source.Code, source.Kind, source.RoutePath, source.TitleEn, source.TitleEs, source.PurposeEn, source.PurposeEs,
                        source.SourceFeatureId, source.SortOrder);

            UPDATE u SET PageId = p.Id
            FROM #UpPage AS u INNER JOIN AIAssistant.KnowledgePage AS p ON p.VersionId = @VersionId AND p.Code = u.Code;

            -- The parents of the whole version are resolved again, so a batch may send a child before its parent.
            UPDATE p SET ParentId = pp.Id
            FROM AIAssistant.KnowledgePage AS p
            INNER JOIN AIAssistant.KnowledgePage AS pp ON pp.VersionId = p.VersionId AND pp.Code = p.ParentCode
            WHERE p.VersionId = @VersionId AND p.ParentCode IS NOT NULL AND (p.ParentId IS NULL OR p.ParentId <> pp.Id);
            UPDATE AIAssistant.KnowledgePage SET ParentId = NULL WHERE VersionId = @VersionId AND ParentCode IS NULL AND ParentId IS NOT NULL;

            -- The children of a written page are replaced as a set (a Draft keeps no history of its own edits).
            DELETE x FROM AIAssistant.KnowledgeFileRule AS x INNER JOIN #UpPage AS u ON u.PageId = x.PageId;
            DELETE x FROM AIAssistant.KnowledgeRelation AS x INNER JOIN #UpPage AS u ON u.PageId = x.PageId;
            DELETE x FROM AIAssistant.KnowledgeAction AS x INNER JOIN #UpPage AS u ON u.PageId = x.PageId;
            DELETE x FROM AIAssistant.KnowledgeField AS x INNER JOIN #UpPage AS u ON u.PageId = x.PageId;

            INSERT INTO AIAssistant.KnowledgeField (PageId, Code, LabelEn, LabelEs, DataType, IsRequired, MaxLength, PatternText, Sensitivity, SortOrder)
            SELECT u.PageId, f.code, TRANSLATE(f.labelEn, @From, @To), f.labelEs, TRANSLATE(ISNULL(f.dataType, N'Text'), @From, @To), ISNULL(f.isRequired, 0), f.maxLength,
                   TRANSLATE(NULLIF(f.pattern, N''), @From, @To), ISNULL(f.sensitivity, 0), ISNULL(f.sortOrder, 0)
            FROM #UpPage AS u
            CROSS APPLY OPENJSON(u.FieldsJson) WITH (code nvarchar(100) '$.code', labelEn nvarchar(200) '$.labelEn', labelEs nvarchar(200) '$.labelEs', dataType nvarchar(30) '$.type',
                                                     isRequired bit '$.required', maxLength int '$.maxLength', pattern nvarchar(200) '$.pattern',
                                                     sensitivity tinyint '$.sensitivity', sortOrder int '$.sortOrder') AS f
            WHERE u.FieldsJson IS NOT NULL;
            SET @FieldsWritten = @@ROWCOUNT;

            INSERT INTO AIAssistant.KnowledgeAction (PageId, Code, TitleEn, TitleEs, DescriptionEn, Verb, RequiredRight, RiskLevel, RequiresConfirmation, IsDestructive, EndpointCode, SortOrder)
            SELECT u.PageId, TRANSLATE(a.code, @From, @To), TRANSLATE(a.titleEn, @From, @To), a.titleEs, TRANSLATE(NULLIF(a.descriptionEn, N''), @From, @To), a.verb,
                   ISNULL(a.needRight, CASE WHEN a.verb IN ('read', 'other') THEN 1 ELSE 2 END), ISNULL(a.risk, 0),
                   ISNULL(a.confirm, CASE WHEN a.verb IN ('read', 'other') THEN 0 ELSE 1 END), ISNULL(a.destructive, 0), NULLIF(a.endpoint, N''), ISNULL(a.sortOrder, 0)
            FROM #UpPage AS u
            CROSS APPLY OPENJSON(u.ActionsJson) WITH (code nvarchar(100) '$.code', titleEn nvarchar(200) '$.titleEn', titleEs nvarchar(200) '$.titleEs',
                                                      descriptionEn nvarchar(500) '$.descriptionEn', verb varchar(10) '$.verb', needRight tinyint '$.right', risk tinyint '$.risk',
                                                      confirm bit '$.confirm', destructive bit '$.destructive', endpoint nvarchar(150) '$.endpoint',
                                                      sortOrder int '$.sortOrder') AS a
            WHERE u.ActionsJson IS NOT NULL;
            SET @ActionsWritten = @@ROWCOUNT;

            IF EXISTS (SELECT 1
                       FROM #UpPage AS u
                       CROSS APPLY OPENJSON(u.FilesJson) WITH (actionCode nvarchar(100) '$.action') AS f
                       WHERE u.FilesJson IS NOT NULL AND f.actionCode IS NOT NULL
                         AND NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeAction AS a WHERE a.PageId = u.PageId AND a.Code = TRANSLATE(f.actionCode, @From, @To)))
                THROW 50021, 'A file rule names an action that the page does not have.', 1;

            INSERT INTO AIAssistant.KnowledgeFileRule (PageId, ActionId, Code, FileKind, AllowedExtensions, MaxSizeMb, IsRequired, MaxCount)
            SELECT u.PageId, a.Id, f.code, TRANSLATE(f.kind, @From, @To), LOWER(TRANSLATE(f.extensions, @From, @To)), f.maxMb, ISNULL(f.isRequired, 0), ISNULL(f.maxCount, 1)
            FROM #UpPage AS u
            CROSS APPLY OPENJSON(u.FilesJson) WITH (code nvarchar(100) '$.code', actionCode nvarchar(100) '$.action', kind nvarchar(50) '$.kind', extensions nvarchar(100) '$.extensions',
                                                    maxMb int '$.maxMb', isRequired bit '$.required', maxCount tinyint '$.maxCount') AS f
            LEFT JOIN AIAssistant.KnowledgeAction AS a ON a.PageId = u.PageId AND a.Code = TRANSLATE(f.actionCode, @From, @To)
            WHERE u.FilesJson IS NOT NULL;
            SET @FilesWritten = @@ROWCOUNT;

            INSERT INTO AIAssistant.KnowledgeRelation (PageId, RelatedPageCode, SortOrder)
            SELECT u.PageId, TRANSLATE(r.[value], @From, @To), MIN(CAST(r.[key] AS int))
            FROM #UpPage AS u
            CROSS APPLY OPENJSON(u.RelatedJson) AS r
            WHERE u.RelatedJson IS NOT NULL
            GROUP BY u.PageId, TRANSLATE(r.[value], @From, @To);
            SET @RelationsWritten = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT @PagesWritten AS RowsAffected, @FieldsWritten AS FieldsWritten, @ActionsWritten AS ActionsWritten, @FilesWritten AS FileRulesWritten,
                   @RelationsWritten AS RelationsWritten, @PagesRemoved AS PagesRemoved;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reserved: published catalogs are never deleted
        THROW 50003, 'A published or archived knowledge catalog is never deleted (a Draft is discarded with ActionId 12); ActionId 3 is reserved.', 1;
    ELSE IF @ActionId = 4   -- bulk upsert endpoints into a Draft
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion WHERE Id = @VersionId AND Status = 1) BEGIN SELECT -1 AS RowsAffected; RETURN; END;
            IF @Json IS NULL OR ISJSON(@Json) <> 1 BEGIN SELECT -2 AS RowsAffected; RETURN; END;

            BEGIN TRANSACTION;
            DECLARE @EndpointRows int;
            CREATE TABLE #UpEndpoint
            (
                Code nvarchar(150) NOT NULL PRIMARY KEY, ServiceName nvarchar(50) NOT NULL, ControllerName nvarchar(100) NOT NULL, ActionName nvarchar(100) NOT NULL,
                HttpMethod varchar(10) NOT NULL, Route nvarchar(300) NOT NULL, Summary nvarchar(500) NULL, ProcedureName nvarchar(200) NULL, ProcedureActionId int NULL
            );
            INSERT INTO #UpEndpoint (Code, ServiceName, ControllerName, ActionName, HttpMethod, Route, Summary, ProcedureName, ProcedureActionId)
            SELECT j.code, j.serviceName, j.controllerName, j.actionName, UPPER(j.httpMethod), TRANSLATE(j.route, @From, @To), j.summary, j.procedureName, j.procedureActionId
            FROM OPENJSON(@Json) WITH (code nvarchar(150) '$.code', serviceName nvarchar(50) '$.service', controllerName nvarchar(100) '$.controller', actionName nvarchar(100) '$.action',
                                       httpMethod varchar(10) '$.method', route nvarchar(300) '$.route', summary nvarchar(500) '$.summary', procedureName nvarchar(200) '$.procedure',
                                       procedureActionId int '$.procedureActionId') AS j;
            SET @EndpointRows = @@ROWCOUNT;

            MERGE AIAssistant.KnowledgeEndpoint AS target
            USING #UpEndpoint AS source
            ON target.VersionId = @VersionId AND target.Code = source.Code
            WHEN MATCHED THEN
                UPDATE SET ServiceName = source.ServiceName, ControllerName = source.ControllerName, ActionName = source.ActionName, HttpMethod = source.HttpMethod,
                           Route = source.Route, Summary = source.Summary, ProcedureName = source.ProcedureName, ProcedureActionId = source.ProcedureActionId
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (VersionId, Code, ServiceName, ControllerName, ActionName, HttpMethod, Route, Summary, ProcedureName, ProcedureActionId)
                VALUES (@VersionId, source.Code, source.ServiceName, source.ControllerName, source.ActionName, source.HttpMethod, source.Route, source.Summary,
                        source.ProcedureName, source.ProcedureActionId);

            IF @ReplaceAll = 1
                DELETE e FROM AIAssistant.KnowledgeEndpoint AS e
                WHERE e.VersionId = @VersionId AND NOT EXISTS (SELECT 1 FROM #UpEndpoint AS u WHERE u.Code = e.Code);

            -- Packs that quote an endpoint are stale now; they are rendered again before a diff or a publish.
            UPDATE AIAssistant.KnowledgePage SET PackText = NULL, PackTokenEstimate = NULL, ContentHash = NULL WHERE VersionId = @VersionId AND PackText IS NOT NULL;
            COMMIT TRANSACTION;
            SELECT @EndpointRows AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 5   -- bulk upsert glossary terms into a Draft
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion WHERE Id = @VersionId AND Status = 1) BEGIN SELECT -1 AS RowsAffected; RETURN; END;
            IF @Json IS NULL OR ISJSON(@Json) <> 1 BEGIN SELECT -2 AS RowsAffected; RETURN; END;

            BEGIN TRANSACTION;
            DECLARE @TermRows int;
            CREATE TABLE #UpTerm
            (
                TermEn nvarchar(200) NOT NULL PRIMARY KEY, TermEs nvarchar(200) NOT NULL, MeaningEn nvarchar(500) NULL, MeaningEs nvarchar(500) NULL,
                Synonyms nvarchar(400) NULL, ContentHash binary(32) NOT NULL
            );
            INSERT INTO #UpTerm (TermEn, TermEs, MeaningEn, MeaningEs, Synonyms, ContentHash)
            SELECT j.termEn, j.termEs, j.meaningEn, j.meaningEs, j.synonyms,
                   HASHBYTES('SHA2_256', CONCAT(j.termEn, NCHAR(30), j.termEs, NCHAR(30), j.meaningEn, NCHAR(30), j.meaningEs, NCHAR(30), j.synonyms))
            FROM OPENJSON(@Json) WITH (termEn nvarchar(200) '$.termEn', termEs nvarchar(200) '$.termEs', meaningEn nvarchar(500) '$.meaningEn',
                                       meaningEs nvarchar(500) '$.meaningEs', synonyms nvarchar(400) '$.synonyms') AS j;
            SET @TermRows = @@ROWCOUNT;

            MERGE AIAssistant.KnowledgeTerm AS target
            USING #UpTerm AS source
            ON target.VersionId = @VersionId AND target.TermEn = source.TermEn
            WHEN MATCHED THEN
                UPDATE SET TermEs = source.TermEs, MeaningEn = source.MeaningEn, MeaningEs = source.MeaningEs, Synonyms = source.Synonyms, ContentHash = source.ContentHash
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (VersionId, TermEn, TermEs, MeaningEn, MeaningEs, Synonyms, ContentHash)
                VALUES (@VersionId, source.TermEn, source.TermEs, source.MeaningEn, source.MeaningEs, source.Synonyms, source.ContentHash);

            IF @ReplaceAll = 1
                DELETE t FROM AIAssistant.KnowledgeTerm AS t
                WHERE t.VersionId = @VersionId AND NOT EXISTS (SELECT 1 FROM #UpTerm AS u WHERE u.TermEn = t.TermEn);
            COMMIT TRANSACTION;
            SELECT @TermRows AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 6   -- render the packs of a Draft
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion WHERE Id = @VersionId AND Status = 1)
            SELECT -1 AS RowsAffected;
        ELSE
        BEGIN
            DECLARE @Rendered int = 0;
            EXEC AIAssistant.usp_Knowledge_RenderPacks @VersionId = @VersionId, @PageCode = @PageCode, @RowsRendered = @Rendered OUTPUT;
            SELECT @Rendered AS RowsAffected;
        END;
    END
    ELSE IF @ActionId = 7   -- diff a version against the Published version of its portal
    BEGIN
        DECLARE @DiffStatus tinyint, @DiffPortal varchar(30), @DiffPublished int, @DiffRendered int = 0;
        SELECT @DiffStatus = Status, @DiffPortal = PortalCode FROM AIAssistant.KnowledgeVersion WHERE Id = @VersionId;
        IF @DiffPortal IS NULL
        BEGIN
            SELECT CAST(0 AS int) AS PagesAdded, CAST(0 AS int) AS PagesChanged, CAST(0 AS int) AS PagesRemoved, CAST(0 AS int) AS PagesUnchanged, CAST(0 AS int) AS TermsAdded,
                   CAST(0 AS int) AS TermsChanged, CAST(0 AS int) AS TermsRemoved, CAST(NULL AS int) AS PublishedVersionId;
            SELECT CAST(NULL AS nvarchar(100)) AS PageCode, CAST(NULL AS varchar(10)) AS Change, CAST(NULL AS nvarchar(200)) AS RoutePath, CAST(NULL AS nvarchar(200)) AS TitleEn,
                   CAST(NULL AS binary(32)) AS DraftHash, CAST(NULL AS binary(32)) AS PublishedHash WHERE 1 = 0;
            SELECT CAST(0 AS int) AS TotalCount;
            RETURN;
        END;
        IF @DiffStatus = 1 EXEC AIAssistant.usp_Knowledge_RenderPacks @VersionId = @VersionId, @PageCode = NULL, @RowsRendered = @DiffRendered OUTPUT;
        SELECT @DiffPublished = Id FROM AIAssistant.KnowledgeVersion WHERE PortalCode = @DiffPortal AND Status = 2;

        SELECT COALESCE(d.Code, p.Code) AS PageCode,
               CASE WHEN p.Code IS NULL THEN 'Added' WHEN d.Code IS NULL THEN 'Removed' WHEN d.ContentHash = p.ContentHash THEN 'Same' ELSE 'Changed' END AS Change,
               COALESCE(d.RoutePath, p.RoutePath) AS RoutePath, COALESCE(d.TitleEn, p.TitleEn) AS TitleEn, d.ContentHash AS DraftHash, p.ContentHash AS PublishedHash
        INTO #Diff
        FROM (SELECT Code, RoutePath, TitleEn, ContentHash FROM AIAssistant.KnowledgePage WHERE VersionId = @VersionId) AS d
        FULL OUTER JOIN (SELECT Code, RoutePath, TitleEn, ContentHash FROM AIAssistant.KnowledgePage WHERE VersionId = @DiffPublished) AS p ON p.Code = d.Code;

        SELECT COALESCE(d.TermEn, p.TermEn) AS TermEn,
               CASE WHEN p.TermEn IS NULL THEN 'Added' WHEN d.TermEn IS NULL THEN 'Removed' WHEN d.ContentHash = p.ContentHash THEN 'Same' ELSE 'Changed' END AS Change
        INTO #DiffTerm
        FROM (SELECT TermEn, ContentHash FROM AIAssistant.KnowledgeTerm WHERE VersionId = @VersionId) AS d
        FULL OUTER JOIN (SELECT TermEn, ContentHash FROM AIAssistant.KnowledgeTerm WHERE VersionId = @DiffPublished) AS p ON p.TermEn = d.TermEn;

        SELECT (SELECT COUNT(1) FROM #Diff WHERE Change = 'Added') AS PagesAdded, (SELECT COUNT(1) FROM #Diff WHERE Change = 'Changed') AS PagesChanged,
               (SELECT COUNT(1) FROM #Diff WHERE Change = 'Removed') AS PagesRemoved, (SELECT COUNT(1) FROM #Diff WHERE Change = 'Same') AS PagesUnchanged,
               (SELECT COUNT(1) FROM #DiffTerm WHERE Change = 'Added') AS TermsAdded, (SELECT COUNT(1) FROM #DiffTerm WHERE Change = 'Changed') AS TermsChanged,
               (SELECT COUNT(1) FROM #DiffTerm WHERE Change = 'Removed') AS TermsRemoved, @DiffPublished AS PublishedVersionId;

        SELECT PageCode, Change, RoutePath, TitleEn, DraftHash, PublishedHash
        FROM #Diff
        WHERE Change <> 'Same'
        ORDER BY CASE WHEN @SortBy = N'Change' AND @SortDescending = 0 THEN Change END ASC,
                 CASE WHEN @SortBy = N'Change' AND @SortDescending = 1 THEN Change END DESC,
                 CASE WHEN ISNULL(@SortBy, N'PageCode') <> N'Change' AND @SortDescending = 1 THEN PageCode END DESC,
                 PageCode
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Diff WHERE Change <> 'Same';
    END
    ELSE IF @ActionId = 8   -- publish a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @PubPortal varchar(30), @PubStatus tinyint, @PubNumber int, @PreviousId int, @PreviousHash binary(32), @PubHash binary(32), @PubPages int, @PubTerms int,
                    @PubRendered int = 0, @PubPageHashes varchar(max), @PubTermHashes varchar(max);

            SELECT @PubPortal = PortalCode, @PubStatus = Status, @PubNumber = VersionNumber
            FROM AIAssistant.KnowledgeVersion WITH (UPDLOCK, HOLDLOCK) WHERE Id = @VersionId;
            IF @PubPortal IS NULL OR @PubStatus <> 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Id, CAST(NULL AS int) AS VersionNumber, CAST(NULL AS int) AS PreviousVersionId, CAST(NULL AS int) AS PageCount, CAST(NULL AS int) AS TermCount;
                RETURN;
            END;
            IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgePage WHERE VersionId = @VersionId AND Kind = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Id, CAST(NULL AS int) AS VersionNumber, CAST(NULL AS int) AS PreviousVersionId, CAST(NULL AS int) AS PageCount, CAST(NULL AS int) AS TermCount;
                RETURN;
            END;

            -- Validate what a batch upload could not: every code reference must resolve inside this version, and every parent chain must end.
            DECLARE @Problem TABLE (PageCode nvarchar(100) NOT NULL, Problem nvarchar(200) NOT NULL);   -- a table variable survives the ROLLBACK below
            INSERT INTO @Problem (PageCode, Problem)
            SELECT p.Code, N'ParentMissing: ' + p.ParentCode FROM AIAssistant.KnowledgePage AS p WHERE p.VersionId = @VersionId AND p.ParentCode IS NOT NULL AND p.ParentId IS NULL;
            INSERT INTO @Problem (PageCode, Problem)
            SELECT p.Code, N'RelatedPageMissing: ' + r.RelatedPageCode
            FROM AIAssistant.KnowledgeRelation AS r INNER JOIN AIAssistant.KnowledgePage AS p ON p.Id = r.PageId
            WHERE p.VersionId = @VersionId AND NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgePage AS t WHERE t.VersionId = @VersionId AND t.Code = r.RelatedPageCode);
            INSERT INTO @Problem (PageCode, Problem)
            SELECT p.Code, N'EndpointMissing: ' + a.EndpointCode
            FROM AIAssistant.KnowledgeAction AS a INNER JOIN AIAssistant.KnowledgePage AS p ON p.Id = a.PageId
            WHERE p.VersionId = @VersionId AND a.EndpointCode IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeEndpoint AS e WHERE e.VersionId = @VersionId AND e.Code = a.EndpointCode);
            ;WITH chain AS
            (
                SELECT p.Id AS PageId, p.ParentId AS AncestorId, 0 AS Depth FROM AIAssistant.KnowledgePage AS p WHERE p.VersionId = @VersionId
                UNION ALL
                SELECT c.PageId, a.ParentId, c.Depth + 1 FROM chain AS c INNER JOIN AIAssistant.KnowledgePage AS a ON a.Id = c.AncestorId WHERE c.Depth < 8
            )
            INSERT INTO @Problem (PageCode, Problem)
            SELECT DISTINCT p.Code, N'ParentChainTooDeepOrCircular'
            FROM chain AS c INNER JOIN AIAssistant.KnowledgePage AS p ON p.Id = c.PageId
            WHERE c.Depth = 8 AND c.AncestorId IS NOT NULL;
            IF EXISTS (SELECT 1 FROM @Problem)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Id, CAST(NULL AS int) AS VersionNumber, CAST(NULL AS int) AS PreviousVersionId, CAST(NULL AS int) AS PageCount, CAST(NULL AS int) AS TermCount;
                SELECT TOP (200) PageCode, Problem FROM @Problem ORDER BY PageCode, Problem;
                RETURN;
            END;

            EXEC AIAssistant.usp_Knowledge_RenderPacks @VersionId = @VersionId, @PageCode = NULL, @RowsRendered = @PubRendered OUTPUT;

            SELECT @PubPageHashes = STRING_AGG(CAST(CONVERT(varchar(64), ContentHash, 2) AS varchar(max)), '') WITHIN GROUP (ORDER BY Code), @PubPages = COUNT(1)
            FROM AIAssistant.KnowledgePage WHERE VersionId = @VersionId;
            SELECT @PubTermHashes = STRING_AGG(CAST(CONVERT(varchar(64), ContentHash, 2) AS varchar(max)), '') WITHIN GROUP (ORDER BY TermEn), @PubTerms = COUNT(1)
            FROM AIAssistant.KnowledgeTerm WHERE VersionId = @VersionId;
            SET @PubHash = HASHBYTES('SHA2_256', CONCAT(@PubPageHashes, '#', @PubTermHashes));

            SELECT @PreviousId = Id, @PreviousHash = ContentHash FROM AIAssistant.KnowledgeVersion WHERE PortalCode = @PubPortal AND Status = 2;
            IF @PreviousId IS NOT NULL AND @PreviousHash = @PubHash
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Id, @PubNumber AS VersionNumber, @PreviousId AS PreviousVersionId, CAST(NULL AS int) AS PageCount, CAST(NULL AS int) AS TermCount;
                RETURN;
            END;

            -- The swap: the previous Published version is archived first, so the one-Published index never sees two.
            UPDATE AIAssistant.KnowledgeVersion SET Status = 3, ClosedBy = @UserId, ClosedAt = SYSUTCDATETIME() WHERE Id = @PreviousId;
            UPDATE AIAssistant.KnowledgeVersion
            SET Status = 2, ContentHash = @PubHash, PageCount = @PubPages, TermCount = @PubTerms, PublishedBy = @UserId, PublishedAt = SYSUTCDATETIME()
            WHERE Id = @VersionId;

            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'KnowledgeVersion', CONVERT(nvarchar(50), @VersionId), N'Published',
                    (SELECT @PreviousId AS PublishedVersionId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                    (SELECT @PubPortal AS PortalCode, @PubNumber AS VersionNumber, @PubPages AS PageCount, @PubTerms AS TermCount, CONVERT(varchar(64), @PubHash, 2) AS ContentHash
                     FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @UserId);
            COMMIT TRANSACTION;
            SELECT @VersionId AS Id, @PubNumber AS VersionNumber, @PreviousId AS PreviousVersionId, @PubPages AS PageCount, @PubTerms AS TermCount;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- THE HOT READ: the Published pack of one route (never a Draft)
    BEGIN
        SELECT v.Id AS VersionId, v.VersionNumber, p.Code AS PageCode, p.PackText, p.PackTokenEstimate, p.ContentHash
        FROM AIAssistant.KnowledgeVersion AS v
        INNER JOIN AIAssistant.KnowledgePage AS p ON p.VersionId = v.Id AND p.RoutePath = @RoutePath
        WHERE v.PortalCode = @PortalCode AND v.Status = 2;
    END
    ELSE IF @ActionId = 10  -- list versions
    BEGIN
        SELECT v.Id, v.PortalCode, v.VersionNumber, v.Status, v.BuildLabel, v.PageCount, v.TermCount, v.CreatedBy, v.CreatedAt, v.PublishedBy, v.PublishedAt, v.ClosedAt
        FROM AIAssistant.KnowledgeVersion AS v
        WHERE (@PortalCode IS NULL OR v.PortalCode = @PortalCode) AND (@Status IS NULL OR v.Status = @Status) AND (@Search IS NULL OR v.BuildLabel LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy IS NULL THEN v.PortalCode END ASC,
                 CASE WHEN @SortBy IS NULL THEN v.VersionNumber END DESC,
                 CASE WHEN @SortBy = N'VersionNumber' AND @SortDescending = 0 THEN v.VersionNumber END ASC,
                 CASE WHEN @SortBy = N'VersionNumber' AND @SortDescending = 1 THEN v.VersionNumber END DESC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 0 THEN v.Status END ASC,
                 CASE WHEN @SortBy = N'Status' AND @SortDescending = 1 THEN v.Status END DESC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 0 THEN v.CreatedAt END ASC,
                 CASE WHEN @SortBy = N'CreatedAt' AND @SortDescending = 1 THEN v.CreatedAt END DESC,
                 v.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM AIAssistant.KnowledgeVersion AS v
        WHERE (@PortalCode IS NULL OR v.PortalCode = @PortalCode) AND (@Status IS NULL OR v.Status = @Status) AND (@Search IS NULL OR v.BuildLabel LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 11  -- list the pages of a version
    BEGIN
        DECLARE @PageSearch nvarchar(210) = REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]');
        SELECT p.Id, p.ParentId, p.Code, p.Kind, p.RoutePath, p.TitleEn, p.TitleEs, p.SourceFeatureId, p.SortOrder, p.PackTokenEstimate, p.ContentHash
        FROM AIAssistant.KnowledgePage AS p
        WHERE p.VersionId = @VersionId AND (@ParentId IS NULL OR p.ParentId = @ParentId)
          AND (@Search IS NULL OR (LEFT(@Search, 1) = N'/' AND p.RoutePath LIKE @PageSearch + N'%') OR (LEFT(@Search, 1) <> N'/' AND p.TitleEn LIKE @PageSearch + N'%'))
        ORDER BY CASE WHEN @SortBy = N'Title' AND @SortDescending = 0 THEN p.TitleEn END ASC,
                 CASE WHEN @SortBy = N'Title' AND @SortDescending = 1 THEN p.TitleEn END DESC,
                 CASE WHEN @SortBy = N'Route' AND @SortDescending = 0 THEN p.RoutePath END ASC,
                 CASE WHEN @SortBy = N'Route' AND @SortDescending = 1 THEN p.RoutePath END DESC,
                 CASE WHEN @SortBy = N'Code' AND @SortDescending = 0 THEN p.Code END ASC,
                 CASE WHEN @SortBy = N'Code' AND @SortDescending = 1 THEN p.Code END DESC,
                 CASE WHEN ISNULL(@SortBy, N'SortOrder') = N'SortOrder' AND @SortDescending = 0 THEN p.SortOrder END ASC,
                 CASE WHEN ISNULL(@SortBy, N'SortOrder') = N'SortOrder' AND @SortDescending = 1 THEN p.SortOrder END DESC,
                 p.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.KnowledgePage AS p
        WHERE p.VersionId = @VersionId AND (@ParentId IS NULL OR p.ParentId = @ParentId)
          AND (@Search IS NULL OR (LEFT(@Search, 1) = N'/' AND p.RoutePath LIKE @PageSearch + N'%') OR (LEFT(@Search, 1) <> N'/' AND p.TitleEn LIKE @PageSearch + N'%'))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 12  -- discard a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            UPDATE AIAssistant.KnowledgeVersion SET Status = 4, ClosedBy = @UserId, ClosedAt = SYSUTCDATETIME() WHERE Id = @VersionId AND Status = 1;
            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS RowsAffected;
                RETURN;
            END;
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'KnowledgeVersion', CONVERT(nvarchar(50), @VersionId), N'DraftDiscarded', N'{"Status":1}', N'{"Status":4}', @UserId);
            COMMIT TRANSACTION;
            SELECT 1 AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 13  -- glossary of the Published version of a portal
    BEGIN
        DECLARE @TermSearch nvarchar(210) = REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]');
        SELECT t.TermEn, t.TermEs, t.MeaningEn, t.MeaningEs, t.Synonyms
        FROM AIAssistant.KnowledgeVersion AS v
        INNER JOIN AIAssistant.KnowledgeTerm AS t ON t.VersionId = v.Id
        WHERE v.PortalCode = @PortalCode AND v.Status = 2 AND (@Search IS NULL OR t.TermEn LIKE @TermSearch + N'%' OR t.TermEs LIKE @TermSearch + N'%')
        ORDER BY t.TermEn, t.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.KnowledgeVersion AS v
        INNER JOIN AIAssistant.KnowledgeTerm AS t ON t.VersionId = v.Id
        WHERE v.PortalCode = @PortalCode AND v.Status = 2 AND (@Search IS NULL OR t.TermEn LIKE @TermSearch + N'%' OR t.TermEs LIKE @TermSearch + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 14  -- the changed pack lines of one page against the Published page
    BEGIN
        DECLARE @LinePortal varchar(30), @LineStatus tinyint, @LineRendered int = 0, @LineDraft nvarchar(max), @LinePublished nvarchar(max);
        SELECT @LinePortal = PortalCode, @LineStatus = Status FROM AIAssistant.KnowledgeVersion WHERE Id = @VersionId;
        IF @LineStatus = 1 EXEC AIAssistant.usp_Knowledge_RenderPacks @VersionId = @VersionId, @PageCode = @PageCode, @RowsRendered = @LineRendered OUTPUT;
        SELECT @LineDraft = PackText FROM AIAssistant.KnowledgePage WHERE VersionId = @VersionId AND Code = @PageCode;
        SELECT @LinePublished = p.PackText
        FROM AIAssistant.KnowledgeVersion AS v INNER JOIN AIAssistant.KnowledgePage AS p ON p.VersionId = v.Id AND p.Code = @PageCode
        WHERE v.PortalCode = @LinePortal AND v.Status = 2;

        SELECT 'Added' AS Change, s.[value] AS Line FROM STRING_SPLIT(ISNULL(@LineDraft, N''), NCHAR(10)) AS s
        WHERE s.[value] <> N'' AND s.[value] NOT IN (SELECT [value] FROM STRING_SPLIT(ISNULL(@LinePublished, N''), NCHAR(10)))
        UNION ALL
        SELECT 'Removed', s.[value] FROM STRING_SPLIT(ISNULL(@LinePublished, N''), NCHAR(10)) AS s
        WHERE s.[value] <> N'' AND s.[value] NOT IN (SELECT [value] FROM STRING_SPLIT(ISNULL(@LineDraft, N''), NCHAR(10)));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
