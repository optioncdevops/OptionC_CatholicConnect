-- AIAssistant.usp_Knowledge_Manage, second version (staff screens "AI Knowledge", feature 24): four new ActionIds appended in order, and two earlier ones widened with an
-- OPTIONAL filter. Every earlier ActionId (1 to 14) behaves as in script 017 when the new parameters are not passed; the procedure keeps the same name and the same first
-- parameters, the new parameters are appended at the end with a default, so the chat (ActionId 9) and the extractor (1, 2, 4, 5, 6) are untouched. Script 017 is not edited.
-- Depends on 016 and 017 (the helper AIAssistant.usp_Knowledge_RenderPacks stays as it is). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
--
-- New or widened (the rest of the ActionId list is in the header of script 017):
--   10 = list versions: the new optional @VersionId returns that one version (the staff screens read one version by id to answer 404 and to show its status).
--   13 = glossary: the new optional @VersionId reads the glossary of THAT version (a Draft under review); with no @VersionId it is still the glossary of the Published
--        version of @PortalCode, the way the runtime reads it.
--   15 = create a Draft as a COPY of the Published version of a portal (Fifteen): @PortalCode, @BuildLabel, @UserId. Copies pages (with their packs and hashes, so an
--        untouched copy is "identical" to the Published version), fields, actions, file rules, relations, endpoints and glossary terms, in one transaction. One row: Id =
--        the new version id, VersionNumber, ExistingDraftId. Id -1 = the portal does not exist or is not active, -2 = the portal already has an open Draft (ExistingDraftId),
--        -3 = the portal has no Published version to copy (create an empty Draft with ActionId 1). Writes the ConfigAuditLog row DraftCreated (CopiedFromVersionId).
--   16 = get one page of a version with everything under it (Sixteen): @VersionId, @PageCode. A Draft page is rendered first, so PackText is current. Five result
--        sets, always all five (empty when the page does not exist): 1 the page (one row), 2 its fields, 3 its actions with their endpoint (HttpMethod, route, summary,
--        procedure and its ActionId), 4 its file rules (ActionCode NULL = the page itself), 5 its related pages (code, route, title).
--   17 = edit the staff text of ONE page of a Draft (Seventeen): @VersionId, @PageCode, @TitleEs (NULL or empty keeps the current Spanish title), @PurposeEn and @PurposeEs
--        (the values given; NULL or empty clears). Text that goes into a pack has | and line breaks replaced as in ActionId 2. The pack and hash of the page are rendered
--        again. One row RowsAffected: 1 saved, -1 the version is not a Draft, -2 the page does not exist. Writes ConfigAuditLog KnowledgePageEdited (before and after).
--        The English title, the route, the code, the menu link and the structure are NOT editable here: they come from the portal menu and the extractor.
--   18 = change the sensitivity of ONE field of a Draft page (Eighteen): @VersionId, @PageCode, @FieldCode, @Sensitivity 0 to 3 (0 none, 1 personal, 2 sensitive, 3 restricted).
--        One row RowsAffected: 1 saved, 0 already that value (nothing written), -1 the version is not a Draft, -2 the page or field does not exist, -3 the value is not 0 to 3.
--        The pack of the page is rendered again. Writes ConfigAuditLog KnowledgeFieldSensitivity (before and after).
-- A re-run of the extractor (ActionId 2) replaces the children of a page it writes and overwrites its text: staff edits of a Draft are kept only until the extractor loads
-- that page again, so the extractor must not be run on a Draft that staff are editing (create the Draft with ActionId 15 from the Published version instead).
-- Indexes used by the new actions: UX_KnowledgeVersion_OnePublished, UX_KnowledgeVersion_OneDraft, UX_KnowledgeVersion_Portal_Number, UX_KnowledgePage_Version_Code,
-- UX_KnowledgeField_Page_Code, UX_KnowledgeAction_Page_Code, UX_KnowledgeEndpoint_Version_Code, UX_KnowledgeTerm_Version_TermEn, the PageId indexes of the child tables.
SET NOCOUNT ON;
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
    @SortDescending bit            = 0,
    @TitleEs        nvarchar(200)  = NULL,   -- ActionId 17
    @PurposeEn      nvarchar(1000) = NULL,   -- ActionId 17
    @PurposeEs      nvarchar(1000) = NULL,   -- ActionId 17
    @FieldCode      nvarchar(100)  = NULL,   -- ActionId 18
    @Sensitivity    tinyint        = NULL    -- ActionId 18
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
        WHERE (@VersionId IS NULL OR v.Id = @VersionId) AND (@PortalCode IS NULL OR v.PortalCode = @PortalCode) AND (@Status IS NULL OR v.Status = @Status) AND (@Search IS NULL OR v.BuildLabel LIKE @Search + N'%')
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
        WHERE (@VersionId IS NULL OR v.Id = @VersionId) AND (@PortalCode IS NULL OR v.PortalCode = @PortalCode) AND (@Status IS NULL OR v.Status = @Status) AND (@Search IS NULL OR v.BuildLabel LIKE @Search + N'%')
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
        WHERE ((@VersionId IS NULL AND v.PortalCode = @PortalCode AND v.Status = 2) OR (@VersionId IS NOT NULL AND v.Id = @VersionId)) AND (@Search IS NULL OR t.TermEn LIKE @TermSearch + N'%' OR t.TermEs LIKE @TermSearch + N'%')
        ORDER BY t.TermEn, t.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM AIAssistant.KnowledgeVersion AS v
        INNER JOIN AIAssistant.KnowledgeTerm AS t ON t.VersionId = v.Id
        WHERE ((@VersionId IS NULL AND v.PortalCode = @PortalCode AND v.Status = 2) OR (@VersionId IS NOT NULL AND v.Id = @VersionId)) AND (@Search IS NULL OR t.TermEn LIKE @TermSearch + N'%' OR t.TermEs LIKE @TermSearch + N'%')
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
    ELSE IF @ActionId = 15  -- create a Draft as a copy of the Published version
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @CopyExisting int, @CopyNumber int, @CopyVersion int, @CopySource int;

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgePortal WHERE Code = @PortalCode AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Id, CAST(NULL AS int) AS VersionNumber, CAST(NULL AS int) AS ExistingDraftId;
                RETURN;
            END;

            SELECT @CopyExisting = Id FROM AIAssistant.KnowledgeVersion WITH (UPDLOCK, HOLDLOCK) WHERE PortalCode = @PortalCode AND Status = 1;
            IF @CopyExisting IS NOT NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Id, CAST(NULL AS int) AS VersionNumber, @CopyExisting AS ExistingDraftId;
                RETURN;
            END;

            SELECT @CopySource = Id FROM AIAssistant.KnowledgeVersion WITH (UPDLOCK, HOLDLOCK) WHERE PortalCode = @PortalCode AND Status = 2;
            IF @CopySource IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Id, CAST(NULL AS int) AS VersionNumber, CAST(NULL AS int) AS ExistingDraftId;
                RETURN;
            END;

            SELECT @CopyNumber = ISNULL(MAX(VersionNumber), 0) + 1 FROM AIAssistant.KnowledgeVersion WITH (UPDLOCK, HOLDLOCK) WHERE PortalCode = @PortalCode;
            INSERT INTO AIAssistant.KnowledgeVersion (PortalCode, VersionNumber, Status, BuildLabel, CreatedBy) VALUES (@PortalCode, @CopyNumber, 1, @BuildLabel, @UserId);
            SET @CopyVersion = CAST(SCOPE_IDENTITY() AS int);

            -- Pages keep their packs and hashes, so a Draft nobody edited is identical to the Published version; the parents are resolved again by code.
            INSERT INTO AIAssistant.KnowledgePage (VersionId, ParentCode, Code, Kind, RoutePath, TitleEn, TitleEs, PurposeEn, PurposeEs, SourceFeatureId, SortOrder, ContentHash, PackText, PackTokenEstimate)
            SELECT @CopyVersion, p.ParentCode, p.Code, p.Kind, p.RoutePath, p.TitleEn, p.TitleEs, p.PurposeEn, p.PurposeEs, p.SourceFeatureId, p.SortOrder, p.ContentHash, p.PackText, p.PackTokenEstimate
            FROM AIAssistant.KnowledgePage AS p WHERE p.VersionId = @CopySource;

            UPDATE c SET ParentId = pp.Id
            FROM AIAssistant.KnowledgePage AS c
            INNER JOIN AIAssistant.KnowledgePage AS pp ON pp.VersionId = c.VersionId AND pp.Code = c.ParentCode
            WHERE c.VersionId = @CopyVersion AND c.ParentCode IS NOT NULL;

            INSERT INTO AIAssistant.KnowledgeField (PageId, Code, LabelEn, LabelEs, DataType, IsRequired, MaxLength, PatternText, Sensitivity, SortOrder)
            SELECT np.Id, f.Code, f.LabelEn, f.LabelEs, f.DataType, f.IsRequired, f.MaxLength, f.PatternText, f.Sensitivity, f.SortOrder
            FROM AIAssistant.KnowledgeField AS f
            INNER JOIN AIAssistant.KnowledgePage AS op ON op.Id = f.PageId AND op.VersionId = @CopySource
            INNER JOIN AIAssistant.KnowledgePage AS np ON np.VersionId = @CopyVersion AND np.Code = op.Code;

            INSERT INTO AIAssistant.KnowledgeAction (PageId, Code, TitleEn, TitleEs, DescriptionEn, Verb, RequiredRight, RiskLevel, RequiresConfirmation, IsDestructive, EndpointCode, SortOrder)
            SELECT np.Id, a.Code, a.TitleEn, a.TitleEs, a.DescriptionEn, a.Verb, a.RequiredRight, a.RiskLevel, a.RequiresConfirmation, a.IsDestructive, a.EndpointCode, a.SortOrder
            FROM AIAssistant.KnowledgeAction AS a
            INNER JOIN AIAssistant.KnowledgePage AS op ON op.Id = a.PageId AND op.VersionId = @CopySource
            INNER JOIN AIAssistant.KnowledgePage AS np ON np.VersionId = @CopyVersion AND np.Code = op.Code;

            INSERT INTO AIAssistant.KnowledgeFileRule (PageId, ActionId, Code, FileKind, AllowedExtensions, MaxSizeMb, IsRequired, MaxCount)
            SELECT np.Id, na.Id, fr.Code, fr.FileKind, fr.AllowedExtensions, fr.MaxSizeMb, fr.IsRequired, fr.MaxCount
            FROM AIAssistant.KnowledgeFileRule AS fr
            INNER JOIN AIAssistant.KnowledgePage AS op ON op.Id = fr.PageId AND op.VersionId = @CopySource
            INNER JOIN AIAssistant.KnowledgePage AS np ON np.VersionId = @CopyVersion AND np.Code = op.Code
            LEFT JOIN AIAssistant.KnowledgeAction AS oa ON oa.Id = fr.ActionId
            LEFT JOIN AIAssistant.KnowledgeAction AS na ON na.PageId = np.Id AND na.Code = oa.Code;

            INSERT INTO AIAssistant.KnowledgeRelation (PageId, RelatedPageCode, SortOrder)
            SELECT np.Id, r.RelatedPageCode, r.SortOrder
            FROM AIAssistant.KnowledgeRelation AS r
            INNER JOIN AIAssistant.KnowledgePage AS op ON op.Id = r.PageId AND op.VersionId = @CopySource
            INNER JOIN AIAssistant.KnowledgePage AS np ON np.VersionId = @CopyVersion AND np.Code = op.Code;

            INSERT INTO AIAssistant.KnowledgeEndpoint (VersionId, Code, ServiceName, ControllerName, ActionName, HttpMethod, Route, Summary, ProcedureName, ProcedureActionId)
            SELECT @CopyVersion, e.Code, e.ServiceName, e.ControllerName, e.ActionName, e.HttpMethod, e.Route, e.Summary, e.ProcedureName, e.ProcedureActionId
            FROM AIAssistant.KnowledgeEndpoint AS e WHERE e.VersionId = @CopySource;

            INSERT INTO AIAssistant.KnowledgeTerm (VersionId, TermEn, TermEs, MeaningEn, MeaningEs, Synonyms, ContentHash)
            SELECT @CopyVersion, t.TermEn, t.TermEs, t.MeaningEn, t.MeaningEs, t.Synonyms, t.ContentHash
            FROM AIAssistant.KnowledgeTerm AS t WHERE t.VersionId = @CopySource;

            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'KnowledgeVersion', CONVERT(nvarchar(50), @CopyVersion), N'DraftCreated', NULL,
                    (SELECT @PortalCode AS PortalCode, @CopyNumber AS VersionNumber, @BuildLabel AS BuildLabel, @CopySource AS CopiedFromVersionId FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @UserId);
            COMMIT TRANSACTION;
            SELECT @CopyVersion AS Id, @CopyNumber AS VersionNumber, CAST(NULL AS int) AS ExistingDraftId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 16  -- one page of a version with its fields, actions, files and related pages
    BEGIN
        DECLARE @GetStatus tinyint, @GetRendered int = 0, @GetPage int;
        SELECT @GetStatus = Status FROM AIAssistant.KnowledgeVersion WHERE Id = @VersionId;
        IF @GetStatus = 1 EXEC AIAssistant.usp_Knowledge_RenderPacks @VersionId = @VersionId, @PageCode = @PageCode, @RowsRendered = @GetRendered OUTPUT;
        SELECT @GetPage = Id FROM AIAssistant.KnowledgePage WHERE VersionId = @VersionId AND Code = @PageCode;

        SELECT p.Id, p.VersionId, v.PortalCode, v.Status AS VersionStatus, p.ParentId, p.ParentCode, p.Code, p.Kind, p.RoutePath, p.TitleEn, p.TitleEs, p.PurposeEn, p.PurposeEs,
               p.SourceFeatureId, p.SortOrder, p.PackText, p.PackTokenEstimate, p.UpdatedAt
        FROM AIAssistant.KnowledgePage AS p INNER JOIN AIAssistant.KnowledgeVersion AS v ON v.Id = p.VersionId
        WHERE p.Id = @GetPage;

        SELECT f.Code, f.LabelEn, f.LabelEs, f.DataType, f.IsRequired, f.MaxLength, f.PatternText, f.Sensitivity, f.SortOrder
        FROM AIAssistant.KnowledgeField AS f WHERE f.PageId = @GetPage ORDER BY f.SortOrder, f.Code;

        SELECT a.Code, a.TitleEn, a.TitleEs, a.DescriptionEn, a.Verb, a.RequiredRight, a.RiskLevel, a.RequiresConfirmation, a.IsDestructive, a.EndpointCode,
               e.HttpMethod, e.Route AS EndpointRoute, e.Summary AS EndpointSummary, e.ProcedureName, e.ProcedureActionId, a.SortOrder
        FROM AIAssistant.KnowledgeAction AS a
        LEFT JOIN AIAssistant.KnowledgeEndpoint AS e ON e.VersionId = @VersionId AND e.Code = a.EndpointCode
        WHERE a.PageId = @GetPage ORDER BY a.SortOrder, a.Code;

        SELECT fr.Code, ac.Code AS ActionCode, fr.FileKind, fr.AllowedExtensions, fr.MaxSizeMb, fr.IsRequired, fr.MaxCount
        FROM AIAssistant.KnowledgeFileRule AS fr LEFT JOIN AIAssistant.KnowledgeAction AS ac ON ac.Id = fr.ActionId
        WHERE fr.PageId = @GetPage ORDER BY fr.Code;

        SELECT r.RelatedPageCode, tp.RoutePath, tp.TitleEn
        FROM AIAssistant.KnowledgeRelation AS r LEFT JOIN AIAssistant.KnowledgePage AS tp ON tp.VersionId = @VersionId AND tp.Code = r.RelatedPageCode
        WHERE r.PageId = @GetPage ORDER BY r.SortOrder, r.RelatedPageCode;
    END
    ELSE IF @ActionId = 17  -- edit the staff text of one page of a Draft
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @EditPage int, @EditBefore nvarchar(max), @EditRendered int = 0;

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion WITH (UPDLOCK, HOLDLOCK) WHERE Id = @VersionId AND Status = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS RowsAffected;
                RETURN;
            END;

            SELECT @EditPage = p.Id, @EditBefore = (SELECT p.TitleEs, p.PurposeEn, p.PurposeEs FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
            FROM AIAssistant.KnowledgePage AS p WHERE p.VersionId = @VersionId AND p.Code = @PageCode;
            IF @EditPage IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS RowsAffected;
                RETURN;
            END;

            UPDATE AIAssistant.KnowledgePage
            SET TitleEs = ISNULL(TRANSLATE(NULLIF(@TitleEs, N''), @From, @To), TitleEs), PurposeEn = TRANSLATE(NULLIF(@PurposeEn, N''), @From, @To), PurposeEs = TRANSLATE(NULLIF(@PurposeEs, N''), @From, @To),
                PackText = NULL, PackTokenEstimate = NULL, ContentHash = NULL, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @EditPage;
            EXEC AIAssistant.usp_Knowledge_RenderPacks @VersionId = @VersionId, @PageCode = @PageCode, @RowsRendered = @EditRendered OUTPUT;

            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'KnowledgePage', CONVERT(nvarchar(50), @EditPage), N'KnowledgePageEdited', @EditBefore,
                    (SELECT p.TitleEs, p.PurposeEn, p.PurposeEs FROM AIAssistant.KnowledgePage AS p WHERE p.Id = @EditPage FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @UserId);
            COMMIT TRANSACTION;
            SELECT 1 AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 18  -- change the sensitivity of one field of a Draft page
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @SensField int, @SensOld tinyint, @SensRendered int = 0;

            IF NOT EXISTS (SELECT 1 FROM AIAssistant.KnowledgeVersion WITH (UPDLOCK, HOLDLOCK) WHERE Id = @VersionId AND Status = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS RowsAffected;
                RETURN;
            END;

            SELECT @SensField = f.Id, @SensOld = f.Sensitivity
            FROM AIAssistant.KnowledgeField AS f INNER JOIN AIAssistant.KnowledgePage AS p ON p.Id = f.PageId
            WHERE p.VersionId = @VersionId AND p.Code = @PageCode AND f.Code = @FieldCode;
            IF @SensField IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS RowsAffected;
                RETURN;
            END;
            IF @Sensitivity IS NULL OR @Sensitivity > 3
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS RowsAffected;
                RETURN;
            END;
            IF @SensOld = @Sensitivity
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS RowsAffected;
                RETURN;
            END;

            UPDATE AIAssistant.KnowledgeField SET Sensitivity = @Sensitivity WHERE Id = @SensField;
            UPDATE AIAssistant.KnowledgePage SET PackText = NULL, PackTokenEstimate = NULL, ContentHash = NULL, UpdatedAt = SYSUTCDATETIME() WHERE VersionId = @VersionId AND Code = @PageCode;
            EXEC AIAssistant.usp_Knowledge_RenderPacks @VersionId = @VersionId, @PageCode = @PageCode, @RowsRendered = @SensRendered OUTPUT;

            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            VALUES (N'KnowledgeField', CONVERT(nvarchar(50), @SensField), N'KnowledgeFieldSensitivity',
                    (SELECT @PageCode AS PageCode, @FieldCode AS FieldCode, @SensOld AS Sensitivity FOR JSON PATH, WITHOUT_ARRAY_WRAPPER),
                    (SELECT @PageCode AS PageCode, @FieldCode AS FieldCode, @Sensitivity AS Sensitivity FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @UserId);
            COMMIT TRANSACTION;
            SELECT 1 AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
