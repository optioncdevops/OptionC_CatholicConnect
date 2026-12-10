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
        public const string AIChatConversationOwned = "SELECT c.Id, c.AccountId, c.Language, c.Title, c.CreatedAt, c.LastMessageAt FROM AIAssistant.Conversation AS c WHERE c.Id = @Id AND c.UserId = @UserId AND c.AccountId = @AccountId";

        /// <summary>The routes of the pages of the Published knowledge catalog of one portal (@PortalCode), the only pages the assistant may point a user to (rule CATALOG_ONLY); a few hundred rows, read through UX_KnowledgeVersion_OnePublished and the version index of the pages.</summary>
        public const string AIChatPublishedRoutes = "SELECT p.RoutePath FROM AIAssistant.KnowledgeVersion AS v INNER JOIN AIAssistant.KnowledgePage AS p ON p.VersionId = v.Id WHERE v.PortalCode = @PortalCode AND v.Status = 2 AND p.Kind = 1 AND p.RoutePath IS NOT NULL";

        /// <summary>The names (at least 6 characters) of organizations OTHER than the signed-in user's that occur in an assistant reply (@ReplyText), at most 50 (rule TENANT_ISOLATION): the dioceses and parishes (a parish user, @ParishId above 0, has one parish; a diocese user, @ParishId 0, owns every parish of the own diocese) and every congregation, congregation province and seminary of the shared database (always another organization to a diocese or parish user). The tables are the ones of the 2.Script baseline that the AI scripts run after (dbo.Diocese, dbo.Parish, dbo.Congregation and dbo.CongregationProvince of script 460, Seminary.Seminary of script 614); the Donor and Event organizations live in the other database (optionccom_ed) and are not reachable. Reference tables, a few thousand rows.</summary>
        public const string AIChatForeignTenantNames = "SELECT TOP (50) x.Name FROM (SELECT d.Name FROM dbo.Diocese AS d WHERE d.Id <> @DioceseId AND d.IsDeleted = 0 UNION ALL SELECT p.Name FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND ((@ParishId = 0 AND p.DioceseId <> @DioceseId) OR (@ParishId > 0 AND p.Id <> @ParishId)) UNION ALL SELECT c.Name FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 UNION ALL SELECT cp.Name FROM dbo.CongregationProvince AS cp WHERE cp.IsDeleted = 0 UNION ALL SELECT s.Name FROM Seminary.Seminary AS s WHERE s.IsDeleted = 0) AS x WHERE LEN(x.Name) >= 6 AND CHARINDEX(x.Name, @ReplyText) > 0";

        /// <summary>Every organization name of the shared database that is at least 4 characters long, each once: the dioceses, parishes, congregations, congregation provinces and seminaries that are not deleted (the same tables as AIChatForeignTenantNames). The service normalizes the names and keeps them in memory for a few minutes (AIChat:FaqTenantNamesCacheMinutes), so a FAQ answer, a question or a sample is checked against the list without a database call per message. No parameter; reference tables, a few thousand rows, read once per cache period.</summary>
        public const string AIChatAllTenantNames = "SELECT x.Name FROM (SELECT d.Name FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 UNION SELECT p.Name FROM dbo.Parish AS p WHERE p.IsDeleted = 0 UNION SELECT c.Name FROM dbo.Congregation AS c WHERE c.IsDeleted = 0 UNION SELECT cp.Name FROM dbo.CongregationProvince AS cp WHERE cp.IsDeleted = 0 UNION SELECT s.Name FROM Seminary.Seminary AS s WHERE s.IsDeleted = 0) AS x WHERE LEN(x.Name) >= 4";
    }
}
