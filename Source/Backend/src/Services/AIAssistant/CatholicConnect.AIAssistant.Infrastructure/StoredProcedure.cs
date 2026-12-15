namespace CatholicConnect.AIAssistant.Infrastructure
{
    /// <summary>
    /// Stored procedure names of the AIAssistant microservice (SQL Server). A repository runs them through IDapperHandler with
    /// CommandType.StoredProcedure and the parameters named in Params.cs. Only procedure names live here.
    /// Rules:
    /// - The value is the schema-qualified procedure name. A procedure of this service is in the AIAssistant schema (AIAssistant.usp_{Feature}_Manage);
    ///   a procedure common to all services is in dbo (dbo.usp_{Feature}_{Purpose}). Never the sp_ prefix.
    /// - The read/write procedure of a feature is AIAssistant.usp_{Feature}_Manage and takes @ActionId first (a DefaultNumber member); a procedure
    ///   for a distinct job is AIAssistant.usp_{Feature}_{Purpose}.
    /// - One constant per procedure, named {Feature}Manage or {Feature}{Purpose}, with the feature's XML doc that lists the ActionId values it handles.
    /// - The procedures are the numbered scripts of Source/Database/AIAssistant (their own number sequence, run after Source/Database/2.Script).
    /// </summary>
    public static class StoredProcedure
    {
        /// <summary>AI Customers (a diocese or parish with the module) selected by @ActionId: 1 insert, 2 update, 3 reserved (never used), 4 get one (five result sets), 5 list (page, then the total count), 6 exists check.</summary>
        public const string TenantAccountManage = "AIAssistant.usp_TenantAccount_Manage";

        /// <summary>The users of an AI Customer selected by @ActionId: 1 allow or stop one user, 2 replace the allowed set, 3 reserved (never used), 4 allowed ids, 5 candidate list (page, then the total count).</summary>
        public const string TenantUserManage = "AIAssistant.usp_TenantUser_Manage";

        /// <summary>API keys selected by @ActionId: 1 add, 2 status (@IsTest 0 = staff, 1 = a connection test), 3 reserved (never used), 4 get one for the service, 5 list (the platform keys when @AccountId is NULL, never a key value), 6 list all keys (page, then the total count, no key value). Called directly: 2, 5 and 6.</summary>
        public const string ApiCredentialManage = "AIAssistant.usp_ApiCredential_Manage";

        /// <summary>Usage selected by @ActionId: 1 record one call (used by the chat, not called here), 2 and 3 reserved (never used), 4 get one (not called here), 5 usage list (page, then the total count), 6 usage summary per account (page, the total count, then the totals row). Called directly: 5 and 6.</summary>
        public const string UsageManage = "AIAssistant.usp_Usage_Manage";

        /// <summary>The provider catalogue selected by @ActionId: 1 reserved (never used), 2 update a provider, 3 reserved (never used), 4 get one provider, 5 the catalogue with the model counts (the whole list).</summary>
        public const string ProviderManage = "AIAssistant.usp_Provider_Manage";

        /// <summary>The models selected by @ActionId: 1 add, 2 update, 3 and 4 reserved (never used), 5 list the models of a provider (the whole list).</summary>
        public const string ModelManage = "AIAssistant.usp_Model_Manage";

        /// <summary>The token weights selected by @ActionId: 1 save the weights of the default row or of one model, 2 to 4 reserved (never used), 5 the weights (the whole list).</summary>
        public const string TokenWeightManage = "AIAssistant.usp_TokenWeight_Manage";

        /// <summary>The retention housekeeping selected by @ActionId: 1 remove the text of old chats, 2 remove old history rows, 3 reserved (usage and ledger rows are never purged), 4 clear the samples of the question statistics (script 033), 5 clear the answer and phrases of the unedited Draft FAQ entries made from a top question (script 037), 6 delete the single-ask question statistics that hold no sample (script 037), 7 delete the security events older than SecurityEventRetentionDays (script 029). One row of counts each.</summary>
        public const string RetentionManage = "AIAssistant.usp_Retention_Manage";

        /// <summary>The blocked chat requests (security events) selected by @ActionId (script 029 of the AIAssistant folder): the chat calls 1 (record one blocked message); the AI Security staff page calls 2 (list, page then total), 3 (summary, three result sets) and 4 (mark reviewed or reopen). ActionIds 5 and 6 are not used; a staff user never deletes a row, the retention job does (usp_Retention_Manage ActionId 7).</summary>
        public const string SecurityEventManage = "AIAssistant.usp_SecurityEvent_Manage";

        /// <summary>The AI Customer Report of the Acutis portal selected by @ActionId (script 032, read only): 1 the report (the page of customers with their usage in a date range, the total count and the totals of every matching customer).</summary>
        public const string CustomerReportManage = "AIAssistant.usp_CustomerReport_Manage";

        /// <summary>The AI Feedback report of the Acutis portal selected by @ActionId (script 032, read only): 1 the summary, 2 the list of the ratings with the total count, 3 the list of the questions the thumbs touched with the total count.</summary>
        public const string FeedbackManage = "AIAssistant.usp_Feedback_Manage";

        /// <summary>Adds the client key of an AI Customer in one unit of work (through usp_ApiCredential_Manage ActionId 1) and switches the account to its own key; one row with Id, or -1 no account, -2 provider not active.</summary>
        public const string CustomerKeyAdd = "AIAssistant.usp_CustomerKey_Add";

        /// <summary>May this portal user use the assistant now: one row with the ReasonCode (0 Ok, 1 NoAccount, 2 Disabled, 3 UserNotAllowed, 4 NoKey, 5 KeyInvalid, 6 LimitReached, 7 retired (never returned), 8 NoModel) and the account texts, then the budgets.</summary>
        public const string AccessResolve = "AIAssistant.usp_Access_Resolve";

        /// <summary>Same chain and answer as AccessResolve for one account, with no user check (the staff test message): @AccountId; ReasonCode 0, 1, 2, 4, 5, 6, 7, 8.</summary>
        public const string AccessResolveAccount = "AIAssistant.usp_Access_ResolveAccount";

        /// <summary>A user's own conversations selected by @ActionId: 1 start, 2 add a message (NULL when not the user's), 3 reserved, 4 last messages (oldest first), 5 list (page, then the total count), 6 the model calls of today (UTC) of the user and of the account (script 035, one row, for the per-day limits), 7 the answers from the FAQ that a user received today (script 035, one row, for the per-day FAQ limit).</summary>
        public const string ChatManage = "AIAssistant.usp_Chat_Manage";

        /// <summary>The knowledge catalog selected by @ActionId (scripts 017 and 028): the chat calls only ActionId 9, the hot read of the Published pack of one page (@PortalCode and @RoutePath); the extractor calls 1, 2, 4, 5 and 6. The AI Knowledge staff page calls 1 and 15 (create a Draft, empty or as a copy of the Published version), 5 (save a glossary term), 7 (diff, page, then the total count), 8 (publish), 10 (list versions, page then total, optional @VersionId), 11 (list pages, page then total), 12 (discard a Draft), 13 (glossary, page then total, optional @VersionId), 14 (changed lines), 16 (one page with its fields, actions, files and related pages: five result sets), 17 (edit the staff text of a Draft page) and 18 (change a field sensitivity). ActionId 3 is reserved (never used).</summary>
        public const string KnowledgeManage = "AIAssistant.usp_Knowledge_Manage";

        /// <summary>The knowledge freshness check selected by @ActionId (script 034, read only): the AI Knowledge staff page calls 1 (the summary: one row per active portal) and 2 (the detail list of findings: uncovered, orphaned, thin; page, then the total count). It compares the live menu table of each portal with the Published version and writes nothing.</summary>
        public const string KnowledgeFreshness = "AIAssistant.usp_Knowledge_Freshness";

        /// <summary>The guardrail rules selected by @ActionId (script 018): the chat calls only ActionId 7, the rules pack of the active rules. The AI Rules staff page calls 1 (add a staff rule), 2 (update a staff rule), 4 (get one), 5 (list, page then total), 6 (activate or deactivate), 7 (the pack preview) and 8 (history, page then total). A change of a locked rule answers -1 and is recorded. ActionId 3 is reserved: a rule is never deleted.</summary>
        public const string GuardrailManage = "AIAssistant.usp_Guardrail_Manage";

        /// <summary>The FAQ entries selected by @ActionId (scripts 029 and 031): the AI FAQ staff page calls 1 (add a Draft with its phrases), 2 (update and replace the phrases), 4 (get one with its phrases), 5 (list, page then total) and 6 (set the status); the chat calls 7 (record one answer from the FAQ: the hit counters and the usage row). ActionId 3 is reserved: an entry is retired, never deleted.</summary>
        public const string FaqManage = "AIAssistant.usp_Faq_Manage";

        /// <summary>The chat's read of the FAQ (script 031, read only), selected by @ActionId: 1 the exact match on the phrase key (zero or one row), 2 the candidate phrases for the keyword-overlap match, 3 the Active entry by id.</summary>
        public const string FaqLookup = "AIAssistant.usp_Faq_Lookup";

        /// <summary>The question statistics selected by @ActionId (scripts 029, 032): the chat calls 1 (record one asked question); the AI Questions staff page calls 2 (dismiss or restore), 4 (get one), 5 (list, page then total) and 6 (promote to a Draft FAQ entry). ActionId 3 is reserved: a row is dismissed, never deleted.</summary>
        public const string QuestionStatManage = "AIAssistant.usp_QuestionStat_Manage";

        /// <summary>The overridden settings of the AI Settings page (script 073, table AIAssistant.SettingOverride) selected by @ActionId: 1 the overrides (the whole list: Code, Value, UpdatedAt), 2 save a set from a JSON array in one transaction (one row RowsAffected), 3 reset one code (RowsAffected 1 or 0), 4 reset all (RowsAffected). The service also reads ActionId 1 every 30 seconds for its snapshot.</summary>
        public const string SettingOverrideManage = "AIAssistant.usp_SettingOverride_Manage";

        /// <summary>The features, of a comma list, on which the signed-in user's role holds a Read right in the Diocese or Parish portal (script 075; one column FeatureId). The chat offers a data tool only when this answers one of its features.</summary>
        public const string DataToolRights = "AIAssistant.usp_DataTool_Rights";

        /// <summary>The audit of one data tool run (script 075) selected by @ActionId: 1 add one row (account, user, portal, tool code, outcome, rows, duration, conversation; never the data); any other value is refused.</summary>
        public const string DataToolAuditManage = "AIAssistant.usp_DataToolAudit_Manage";

        /// <summary>The changes the chat proposes and the user approves (script 078, table AIAssistant.PendingAction) selected by @ActionId: 1 create, 2 get one, 3 approve claim (Pending to Executing in one conditional update), 4 complete (Executed or Failed), 5 reject, 6 expire sweep, 7 list of a conversation. Every row action is owner-checked by user and account.</summary>
        public const string PendingActionManage = "AIAssistant.usp_PendingAction_Manage";

        /// <summary>The features, of a comma list, on which the signed-in user's role holds the WRITE right (Read/Write; script 078; one column FeatureId). The chat offers an action only when this answers its feature.</summary>
        public const string ActionRights = "AIAssistant.usp_Action_Rights";

        /// <summary>Data tool GetBishopMessage of the Diocese portal (script 076): the current Bishop's message. Every data tool procedure takes the same parameters and returns the header row and the rows (Models/Output/AIDataTool).</summary>
        public const string DataToolDioceseGetBishopMessage = "AIAssistant.usp_DataTool_DioceseGetBishopMessage";

        /// <summary>Data tool GetDioceseOverview of the Diocese portal (script 076): the counts of the Dashboard cards.</summary>
        public const string DataToolDioceseGetDioceseOverview = "AIAssistant.usp_DataTool_DioceseGetDioceseOverview";

        /// <summary>Data tool GetRecentAnnouncements of the Diocese portal (script 076): the current announcements the user may see.</summary>
        public const string DataToolDioceseGetRecentAnnouncements = "AIAssistant.usp_DataTool_DioceseGetRecentAnnouncements";

        /// <summary>Data tool GetBirthdays of the Diocese portal (script 076): the birthdays of clergy, staff and religious people in a period (adults named, others counted).</summary>
        public const string DataToolDioceseGetBirthdays = "AIAssistant.usp_DataTool_DioceseGetBirthdays";

        /// <summary>Data tool FindParish of the Diocese portal (script 076): parishes of the diocese by name.</summary>
        public const string DataToolDioceseFindParish = "AIAssistant.usp_DataTool_DioceseFindParish";

        /// <summary>Data tool GetUpcomingEvents of the Diocese portal (script 076): the live diocese events of a period.</summary>
        public const string DataToolDioceseGetUpcomingEvents = "AIAssistant.usp_DataTool_DioceseGetUpcomingEvents";

        /// <summary>Data tool GetPastorMessage of the Parish portal (script 077): the current pastor message.</summary>
        public const string DataToolParishGetPastorMessage = "AIAssistant.usp_DataTool_ParishGetPastorMessage";

        /// <summary>Data tool GetParishOverview of the Parish portal (script 077): the figures of the Dashboard the role may read.</summary>
        public const string DataToolParishGetParishOverview = "AIAssistant.usp_DataTool_ParishGetParishOverview";

        /// <summary>Data tool GetMemberBirthdays of the Parish portal (script 077): the birthdays of the active members in a period (adults named, others counted).</summary>
        public const string DataToolParishGetMemberBirthdays = "AIAssistant.usp_DataTool_ParishGetMemberBirthdays";

        /// <summary>Data tool GetRecentAnnouncements of the Parish portal (script 077): the current announcements the user may see.</summary>
        public const string DataToolParishGetRecentAnnouncements = "AIAssistant.usp_DataTool_ParishGetRecentAnnouncements";

        /// <summary>Data tool GetUpcomingEvents of the Parish portal (script 077): the live parish events and the diocese events aimed at the parish in a period.</summary>
        public const string DataToolParishGetUpcomingEvents = "AIAssistant.usp_DataTool_ParishGetUpcomingEvents";

        /// <summary>Data tool GetMassSchedule of the Parish portal (script 077): the live Mass schedule of the parish and its mission parishes.</summary>
        public const string DataToolParishGetMassSchedule = "AIAssistant.usp_DataTool_ParishGetMassSchedule";

        /// <summary>Data tool GetStaffList of the Parish portal (script 077): the staff of the parish by name and role.</summary>
        public const string DataToolParishGetStaffList = "AIAssistant.usp_DataTool_ParishGetStaffList";

        /// <summary>Data tool GetFamilyStatistics of the Parish portal: the figures of the Family Statistics page for this year (counts only).</summary>
        public const string DataToolParishGetFamilyStatistics = "AIAssistant.usp_DataTool_ParishGetFamilyStatistics";

        /// <summary>Data tool GetMemberStatistics of the Parish portal: the figures of the Member Statistics page (counts only).</summary>
        public const string DataToolParishGetMemberStatistics = "AIAssistant.usp_DataTool_ParishGetMemberStatistics";

        /// <summary>The data tool procedures, the only names the data tool repository will run (a name that is not in this set is refused, so no other procedure can be reached through a tool call).</summary>
        public static readonly IReadOnlySet<string> DataToolProcedures = new HashSet<string>(StringComparer.Ordinal)
        {
            DataToolDioceseGetBishopMessage, DataToolDioceseGetDioceseOverview, DataToolDioceseGetRecentAnnouncements, DataToolDioceseGetBirthdays, DataToolDioceseFindParish, DataToolDioceseGetUpcomingEvents,
            DataToolParishGetPastorMessage, DataToolParishGetParishOverview, DataToolParishGetMemberBirthdays, DataToolParishGetRecentAnnouncements, DataToolParishGetUpcomingEvents, DataToolParishGetMassSchedule, DataToolParishGetStaffList,
            DataToolParishGetFamilyStatistics, DataToolParishGetMemberStatistics
        };

        /// <summary>The right of an Acutis staff user to one AI Integration page (one row, AccessRight 0, 1 or 2).</summary>
        public const string StaffAccessCheck = "AIAssistant.usp_StaffAccess_Check";
    }
}
