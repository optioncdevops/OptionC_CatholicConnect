namespace CatholicConnect.AIAssistant.Infrastructure
{
    /// <summary>
    /// Raw SQL texts of the AIAssistant microservice (SQL Server, T-SQL), for statements that are not a stored procedure.
    /// A repository runs them through IDapperHandler (CatholicConnect.Persistence.Handlers).
    /// Rules:
    /// - T-SQL syntax; pass every value as a named parameter (@name), never concatenate values into the text.
    /// - Parameter names are the constants of Params.cs; stored procedure names are the constants of StoredProcedure.cs.
    /// - Name tables with their schema: AIAssistant.{Table} for this service, dbo.{Table} for a table common to all services.
    /// - One constant per query, named {Feature}{Purpose} (for example AIAssistantGetByStatus), with the feature's XML doc.
    /// - Select explicit columns, never SELECT *; column names map to the properties of the result class by name.
    /// </summary>
    /// <example>
    /// <code>
    /// public const string AIAssistantGetByStatus = "SELECT Id, Name, Status FROM AIAssistant.AIAssistant WHERE Status = @Status";
    /// // in the repository: await dapperHandler.QueryAsync&lt;AIAssistantResult&gt;(QueryText.AIAssistantGetByStatus, new { Status = "Open" });
    /// </code>
    /// </example>
    public static class QueryText
    {
        /// <summary>The active providers, for the provider picker of the AI Keys page: a bounded reference list (a handful of rows, no paging), ordered by name; the base URL and the other columns are not returned.</summary>
        public const string AIProviderListActive = "SELECT Id, Code, Name, Kind FROM AIAssistant.Provider WHERE IsActive = 1 ORDER BY Name, Id";

        /// <summary>The model a connection test of one key uses: the default model (setting DefaultModelCode) when the provider has it active and the key allows it, otherwise the lowest allowed active model. Parameters @ProviderId and @Id (the key). No row when the provider has no usable model.</summary>
        public const string AIKeyTestModel = "SELECT TOP (1) m.Id AS ModelId, m.ModelCode FROM AIAssistant.Model AS m WHERE m.ProviderId = @ProviderId AND m.IsActive = 1 AND (NOT EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = @Id) OR EXISTS (SELECT 1 FROM AIAssistant.ApiCredentialModel AS cm WHERE cm.CredentialId = @Id AND cm.ModelId = m.Id)) ORDER BY CASE WHEN m.ModelCode = (SELECT SettingValue FROM AIAssistant.Setting WHERE SettingKey = N'DefaultModelCode') THEN 0 ELSE 1 END, m.Id";

        /// <summary>One conversation of the signed-in user (the owner and the account are part of the predicate, so another user's conversation, or one of another account or portal, gives no row): @Id, @UserId and @AccountId.</summary>
        public const string AIChatConversationOwned = "SELECT c.Id, c.AccountId, c.Language, c.Title, c.CreatedAt, c.LastMessageAt, c.IsFavorite FROM AIAssistant.Conversation AS c WHERE c.Id = @Id AND c.UserId = @UserId AND c.AccountId = @AccountId AND c.IsDeleted = 0";

        /// <summary>The routes of the pages of the Published knowledge catalog of one portal (@PortalCode), the only pages the assistant may point a user to (rule CATALOG_ONLY); a few hundred rows, read through UX_KnowledgeVersion_OnePublished and the version index of the pages.</summary>
        public const string AIChatPublishedRoutes = "SELECT p.RoutePath FROM AIAssistant.KnowledgeVersion AS v INNER JOIN AIAssistant.KnowledgePage AS p ON p.VersionId = v.Id WHERE v.PortalCode = @PortalCode AND v.Status = 2 AND p.Kind = 1 AND p.RoutePath IS NOT NULL";

        /// <summary>
        /// The pages of the Published knowledge catalog of one portal (@PortalCode) whose route is in the comma list @Routes, each with its parents up to four levels (the menu path) and the child pages whose route starts with /add-
        /// (the pages a card may link to directly). RootId is the page the row belongs to; Depth 0 is the page itself, 1 and more its parents, -1 an add page under it. At most a few rows per route, read through the
        /// (VersionId, RoutePath) index and the parent key.
        /// </summary>
        public const string AIChatNavigationPages =
            "WITH Hits AS (" +
            "SELECT p.Id AS RootId, 0 AS Depth, p.Id, p.ParentId, p.Kind, p.RoutePath, p.TitleEn, p.TitleEs, p.SourceFeatureId " +
            "FROM AIAssistant.KnowledgeVersion AS v INNER JOIN AIAssistant.KnowledgePage AS p ON p.VersionId = v.Id " +
            "WHERE v.PortalCode = @PortalCode AND v.Status = 2 AND p.Kind = 1 AND p.RoutePath IN (SELECT LTRIM(RTRIM(s.value)) FROM STRING_SPLIT(@Routes, ',') AS s) " +
            "UNION ALL " +
            "SELECT h.RootId, h.Depth + 1, a.Id, a.ParentId, a.Kind, a.RoutePath, a.TitleEn, a.TitleEs, a.SourceFeatureId " +
            "FROM Hits AS h INNER JOIN AIAssistant.KnowledgePage AS a ON a.Id = h.ParentId WHERE h.Depth < 4) " +
            "SELECT RootId, Depth, Id, Kind, RoutePath, TitleEn, TitleEs, SourceFeatureId FROM Hits " +
            "UNION ALL " +
            "SELECT h.RootId, -1, c.Id, c.Kind, c.RoutePath, c.TitleEn, c.TitleEs, c.SourceFeatureId " +
            "FROM Hits AS h INNER JOIN AIAssistant.KnowledgePage AS c ON c.ParentId = h.Id WHERE h.Depth = 0 AND c.Kind = 1 AND c.RoutePath LIKE '/add-%' " +
            "ORDER BY RootId, Depth DESC";

        /// <summary>The number of the Published knowledge version of one portal (@PortalCode): one row of UX_KnowledgeVersion_OnePublished, read only to key the page finder cache, so a new publication is seen at once. No row when nothing is Published.</summary>
        public const string AIChatPublishedVersion = "SELECT v.VersionNumber FROM AIAssistant.KnowledgeVersion AS v WHERE v.PortalCode = @PortalCode AND v.Status = 2";

        /// <summary>
        /// Every page (Kind 1, with a route) of the Published knowledge catalog of one portal (@PortalCode) with its title in both languages, its purpose text and the titles of its parent (a menu group or a page), at most @MaxRows
        /// (a portal has about 250): what the page finder (AIPageFinder) ranks a "find me the page" message against, with no model call. A bounded read through the (VersionId, SortOrder) index and the parent key; the
        /// service keeps the rows in memory for a few minutes, keyed by the portal and the version number.
        /// </summary>
        public const string AIChatFinderPages =
            "SELECT TOP (@MaxRows) p.RoutePath, p.TitleEn, p.TitleEs, g.TitleEn AS ParentTitleEn, g.TitleEs AS ParentTitleEs, p.PurposeEn " +
            "FROM AIAssistant.KnowledgeVersion AS v INNER JOIN AIAssistant.KnowledgePage AS p ON p.VersionId = v.Id LEFT JOIN AIAssistant.KnowledgePage AS g ON g.Id = p.ParentId " +
            "WHERE v.PortalCode = @PortalCode AND v.Status = 2 AND p.Kind = 1 AND p.RoutePath IS NOT NULL " +
            "ORDER BY p.SortOrder, p.Id";

        /// <summary>The names (at least 6 characters) of organizations OTHER than the signed-in user's that occur in an assistant reply (@ReplyText), at most 50 (rule TENANT_ISOLATION): the dioceses and parishes (a parish user, @ParishId above 0, has one parish; a diocese user, @ParishId 0, owns every parish of the own diocese) and every congregation, congregation province and seminary of the shared database (always another organization to a diocese or parish user). The tables are the ones of the 2.Script baseline that the AI scripts run after (dbo.Diocese, dbo.Parish, dbo.Congregation and dbo.CongregationProvince of script 460, Seminary.Seminary of script 614); the Donor and Event organizations live in the other database (optionccom_ed) and are not reachable. Reference tables, a few thousand rows.</summary>
        public const string AIChatForeignTenantNames = "SELECT TOP (50) x.Name FROM (SELECT d.Name FROM dbo.Diocese AS d WHERE d.Id <> @DioceseId AND d.IsDeleted = 0 UNION ALL SELECT p.Name FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND ((@ParishId = 0 AND p.DioceseId <> @DioceseId) OR (@ParishId > 0 AND p.Id <> @ParishId)) UNION ALL SELECT c.Name FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 UNION ALL SELECT cp.Name FROM dbo.CongregationProvince AS cp WHERE cp.IsDeleted = 0 UNION ALL SELECT s.Name FROM Seminary.Seminary AS s WHERE s.IsDeleted = 0) AS x WHERE LEN(x.Name) >= 6 AND CHARINDEX(x.Name, @ReplyText) > 0";

        /// <summary>
        /// The questions the automatic FAQ job may turn into a FAQ entry, most asked first, at most @BatchSize rows (a bounded read, rule 0.28): asked at least @MinAskCount times (a range seek on IX_QuestionStat_Top,
        /// which also holds the order), not promoted, not dismissed, with a sample question and a sample answer, and whose question is not already a question or a phrase of ANY FAQ entry of the same portal, page and
        /// language, a Retired entry included (UX_FaqEntry_Scope_Question and IX_FaqPhrase_PhraseKey), so a question staff retired is never learned again. Same columns as AIAssistant.usp_QuestionStat_Manage ActionId 4.
        /// </summary>
        public const string AIQuestionAutoLearnCandidates =
            "SELECT TOP (@BatchSize) s.Id, s.PortalCode, s.RoutePath, s.Language, s.SampleQuestion, s.SampleAnswer, s.AskCount, s.ModelAnswerCount, s.FaqHitCount, s.FirstAskedAt, s.LastAskedAt, s.PromotedFaqId, s.IsDismissed, s.DismissedBy, s.DismissedAt " +
            "FROM AIAssistant.QuestionStat AS s " +
            "WHERE s.AskCount >= @MinAskCount AND s.PromotedFaqId IS NULL AND s.IsDismissed = 0 AND s.SampleQuestion IS NOT NULL AND s.SampleAnswer IS NOT NULL " +
            "AND NOT EXISTS (SELECT 1 FROM AIAssistant.FaqEntry AS e WHERE e.PortalCode = s.PortalCode AND e.Language = s.Language AND e.QuestionKey = s.QuestionKey AND (e.RoutePath = s.RoutePath OR (e.RoutePath IS NULL AND s.RoutePath IS NULL))) " +
            "AND NOT EXISTS (SELECT 1 FROM AIAssistant.FaqPhrase AS p INNER JOIN AIAssistant.FaqEntry AS e ON e.Id = p.FaqId WHERE p.PhraseKey = s.QuestionKey AND e.PortalCode = s.PortalCode AND e.Language = s.Language AND (e.RoutePath = s.RoutePath OR (e.RoutePath IS NULL AND s.RoutePath IS NULL))) " +
            "ORDER BY s.AskCount DESC, s.Id DESC";

        /// <summary>Every organization name of the shared database that is at least 4 characters long, each once: the dioceses, parishes, congregations, congregation provinces and seminaries that are not deleted (the same tables as AIChatForeignTenantNames). The service normalizes the names and keeps them in memory for a few minutes (AIChat:FaqTenantNamesCacheMinutes), so a FAQ answer, a question or a sample is checked against the list without a database call per message. No parameter; reference tables, a few thousand rows, read once per cache period.</summary>
        public const string AIChatAllTenantNames = "SELECT x.Name FROM (SELECT d.Name FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 UNION SELECT p.Name FROM dbo.Parish AS p WHERE p.IsDeleted = 0 UNION SELECT c.Name FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 UNION SELECT cp.Name FROM dbo.CongregationProvince AS cp WHERE cp.IsDeleted = 0 UNION SELECT s.Name FROM Seminary.Seminary AS s WHERE s.IsDeleted = 0) AS x WHERE LEN(x.Name) >= 4";
    }
}
