namespace CatholicConnect.AIAssistant.Infrastructure.Models.Output.AIKnowledge
{
    /// <summary>
    /// One row of the version list: a build of the knowledge catalog of one portal. Mapped by Dapper from AIAssistant.usp_Knowledge_Manage (ActionId 10).
    /// </summary>
    public class AIKnowledgeVersionResult
    {
        /// <summary>
        /// Gets or sets the version identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the portal code (diocese, parish, ...).
        /// </summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the version number inside the portal.
        /// </summary>
        public int VersionNumber { get; set; }

        /// <summary>
        /// Gets or sets the status: 1 Draft, 2 Published, 3 Archived, 4 Discarded.
        /// </summary>
        public int Status { get; set; }

        /// <summary>
        /// Gets or sets the free text that names the build.
        /// </summary>
        public string? BuildLabel { get; set; }

        /// <summary>
        /// Gets or sets the number of pages, set when the version was published.
        /// </summary>
        public int? PageCount { get; set; }

        /// <summary>
        /// Gets or sets the number of glossary terms, set when the version was published.
        /// </summary>
        public int? TermCount { get; set; }

        /// <summary>
        /// Gets or sets the staff user (an Acutis user id) who created the Draft.
        /// </summary>
        public int? CreatedBy { get; set; }

        /// <summary>
        /// Gets or sets when the version was created (UTC).
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the staff user who published the version.
        /// </summary>
        public int? PublishedBy { get; set; }

        /// <summary>
        /// Gets or sets when the version was published (UTC).
        /// </summary>
        public DateTime? PublishedAt { get; set; }

        /// <summary>
        /// Gets or sets when the version was archived or discarded (UTC).
        /// </summary>
        public DateTime? ClosedAt { get; set; }
    }

    /// <summary>
    /// One row of the page list of a version: the menu hierarchy with the size of the pack. Mapped by Dapper from AIAssistant.usp_Knowledge_Manage (ActionId 11). No pack text is in a list.
    /// </summary>
    public class AIKnowledgePageResult
    {
        /// <summary>
        /// Gets or sets the page identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the parent page identifier; null for a top-level page or module.
        /// </summary>
        public int? ParentId { get; set; }

        /// <summary>
        /// Gets or sets the page code, stable across versions.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind: 0 module (a group with no route), 1 page.
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the route of the page; null for a module.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the English title.
        /// </summary>
        public string TitleEn { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Spanish title.
        /// </summary>
        public string TitleEs { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the row in the portal's own menu table; null for a page the menu does not list.
        /// </summary>
        public int? SourceFeatureId { get; set; }

        /// <summary>
        /// Gets or sets the order inside the parent.
        /// </summary>
        public int SortOrder { get; set; }

        /// <summary>
        /// Gets or sets the estimated tokens of the pack of the page (about characters divided by four); null while the page is not rendered.
        /// </summary>
        public int? PackTokenEstimate { get; set; }
    }

    /// <summary>
    /// The page row of the page detail (ActionId 16, first result set): the list columns plus the texts, the pack and the version it belongs to.
    /// </summary>
    public class AIKnowledgePageDetailResult: AIKnowledgePageResult
    {
        /// <summary>
        /// Gets or sets the version the page belongs to.
        /// </summary>
        public int VersionId { get; set; }

        /// <summary>
        /// Gets or sets the portal of the version.
        /// </summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the status of the version: 1 Draft, 2 Published, 3 Archived, 4 Discarded. Only a Draft can be edited.
        /// </summary>
        public int VersionStatus { get; set; }

        /// <summary>
        /// Gets or sets the code of the parent page as the extractor sent it.
        /// </summary>
        public string? ParentCode { get; set; }

        /// <summary>
        /// Gets or sets the English purpose text the model reads.
        /// </summary>
        public string? PurposeEn { get; set; }

        /// <summary>
        /// Gets or sets the Spanish purpose text.
        /// </summary>
        public string? PurposeEs { get; set; }

        /// <summary>
        /// Gets or sets the pre-rendered pack text the model receives for this page (a Draft page is rendered when it is read).
        /// </summary>
        public string? PackText { get; set; }

        /// <summary>
        /// Gets or sets when the page was last written (UTC).
        /// </summary>
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>
    /// One field of a page (ActionId 16, second result set).
    /// </summary>
    public class AIKnowledgeFieldResult
    {
        /// <summary>
        /// Gets or sets the field code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the English label.
        /// </summary>
        public string LabelEn { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Spanish label.
        /// </summary>
        public string? LabelEs { get; set; }

        /// <summary>
        /// Gets or sets the data type text (Text, Email, ...).
        /// </summary>
        public string DataType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the field is required.
        /// </summary>
        public bool IsRequired { get; set; }

        /// <summary>
        /// Gets or sets the maximum length; null when unknown.
        /// </summary>
        public int? MaxLength { get; set; }

        /// <summary>
        /// Gets or sets the pattern text; null for none.
        /// </summary>
        public string? PatternText { get; set; }

        /// <summary>
        /// Gets or sets the sensitivity: 0 none, 1 personal, 2 sensitive, 3 restricted.
        /// </summary>
        public int Sensitivity { get; set; }

        /// <summary>
        /// Gets or sets the order on the page.
        /// </summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// One action of a page with the endpoint behind it (ActionId 16, third result set).
    /// </summary>
    public class AIKnowledgeActionResult
    {
        /// <summary>
        /// Gets or sets the action code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the English title.
        /// </summary>
        public string TitleEn { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Spanish title.
        /// </summary>
        public string? TitleEs { get; set; }

        /// <summary>
        /// Gets or sets the English description.
        /// </summary>
        public string? DescriptionEn { get; set; }

        /// <summary>
        /// Gets or sets the verb: read, create, update, delete, approve or other.
        /// </summary>
        public string Verb { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the right the user needs: 1 Read, 2 Write.
        /// </summary>
        public int RequiredRight { get; set; }

        /// <summary>
        /// Gets or sets the risk: 0 low, 1 medium, 2 high.
        /// </summary>
        public int RiskLevel { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the action needs the user's confirmation.
        /// </summary>
        public bool RequiresConfirmation { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the action removes data permanently.
        /// </summary>
        public bool IsDestructive { get; set; }

        /// <summary>
        /// Gets or sets the code of the endpoint behind the action; null for none.
        /// </summary>
        public string? EndpointCode { get; set; }

        /// <summary>
        /// Gets or sets the HTTP method of the endpoint.
        /// </summary>
        public string? HttpMethod { get; set; }

        /// <summary>
        /// Gets or sets the route of the endpoint.
        /// </summary>
        public string? EndpointRoute { get; set; }

        /// <summary>
        /// Gets or sets the summary of the endpoint.
        /// </summary>
        public string? EndpointSummary { get; set; }

        /// <summary>
        /// Gets or sets the stored procedure behind the endpoint.
        /// </summary>
        public string? ProcedureName { get; set; }

        /// <summary>
        /// Gets or sets the ActionId of the stored procedure.
        /// </summary>
        public int? ProcedureActionId { get; set; }

        /// <summary>
        /// Gets or sets the order on the page.
        /// </summary>
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// One file rule of a page or of one of its actions (ActionId 16, fourth result set).
    /// </summary>
    public class AIKnowledgeFileRuleResult
    {
        /// <summary>
        /// Gets or sets the file rule code.
        /// </summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the code of the action the file belongs to; null for the page itself.
        /// </summary>
        public string? ActionCode { get; set; }

        /// <summary>
        /// Gets or sets the kind of file (logo, document, ...).
        /// </summary>
        public string FileKind { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the allowed extensions, lower case and comma separated.
        /// </summary>
        public string AllowedExtensions { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the largest file in megabytes.
        /// </summary>
        public int MaxSizeMb { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the file is required.
        /// </summary>
        public bool IsRequired { get; set; }

        /// <summary>
        /// Gets or sets the largest number of files.
        /// </summary>
        public int MaxCount { get; set; }
    }

    /// <summary>
    /// One related page (ActionId 16, fifth result set).
    /// </summary>
    public class AIKnowledgeRelatedPageResult
    {
        /// <summary>
        /// Gets or sets the code of the related page.
        /// </summary>
        public string RelatedPageCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the route of the related page; null when it does not exist in the version (the publish refuses that).
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the English title of the related page.
        /// </summary>
        public string? TitleEn { get; set; }
    }

    /// <summary>
    /// A page with everything under it: the answer of the page detail. Mapped from the five result sets of AIAssistant.usp_Knowledge_Manage ActionId 16.
    /// </summary>
    public class AIKnowledgePageFullResult
    {
        /// <summary>
        /// Gets or sets the page.
        /// </summary>
        public AIKnowledgePageDetailResult Page { get; set; } = new();

        /// <summary>
        /// Gets or sets the fields of the page.
        /// </summary>
        public List<AIKnowledgeFieldResult> Fields { get; set; } = [];

        /// <summary>
        /// Gets or sets the actions of the page with their endpoints.
        /// </summary>
        public List<AIKnowledgeActionResult> Actions { get; set; } = [];

        /// <summary>
        /// Gets or sets the file rules of the page and its actions.
        /// </summary>
        public List<AIKnowledgeFileRuleResult> FileRules { get; set; } = [];

        /// <summary>
        /// Gets or sets the related pages.
        /// </summary>
        public List<AIKnowledgeRelatedPageResult> RelatedPages { get; set; } = [];
    }

    /// <summary>
    /// The counts of the differences between a version and the Published version of its portal (ActionId 7, first result set).
    /// </summary>
    public class AIKnowledgeDiffSummaryResult
    {
        /// <summary>
        /// Gets or sets the pages only the version has.
        /// </summary>
        public int PagesAdded { get; set; }

        /// <summary>
        /// Gets or sets the pages both have with different content.
        /// </summary>
        public int PagesChanged { get; set; }

        /// <summary>
        /// Gets or sets the pages only the Published version has.
        /// </summary>
        public int PagesRemoved { get; set; }

        /// <summary>
        /// Gets or sets the pages that are the same.
        /// </summary>
        public int PagesUnchanged { get; set; }

        /// <summary>
        /// Gets or sets the glossary terms only the version has.
        /// </summary>
        public int TermsAdded { get; set; }

        /// <summary>
        /// Gets or sets the glossary terms that differ.
        /// </summary>
        public int TermsChanged { get; set; }

        /// <summary>
        /// Gets or sets the glossary terms only the Published version has.
        /// </summary>
        public int TermsRemoved { get; set; }

        /// <summary>
        /// Gets or sets the Published version that was compared; null when the portal has none (every page is then added).
        /// </summary>
        public int? PublishedVersionId { get; set; }
    }

    /// <summary>
    /// One changed page of the diff (ActionId 7, second result set).
    /// </summary>
    public class AIKnowledgeDiffItemResult
    {
        /// <summary>
        /// Gets or sets the page code.
        /// </summary>
        public string PageCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the change: Added, Changed or Removed.
        /// </summary>
        public string Change { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the route of the page.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets the English title.
        /// </summary>
        public string? TitleEn { get; set; }
    }

    /// <summary>
    /// The answer of the diff: the counts and one page of the changed pages with the total count. Read from the three result sets of ActionId 7.
    /// </summary>
    public class AIKnowledgeDiffResult
    {
        /// <summary>
        /// Gets or sets the counts.
        /// </summary>
        public AIKnowledgeDiffSummaryResult Summary { get; set; } = new();

        /// <summary>
        /// Gets or sets the page of the changed pages.
        /// </summary>
        public PagedResult<AIKnowledgeDiffItemResult> Changes { get; set; } = new();
    }

    /// <summary>
    /// One changed line of the pack of a page against the Published page (ActionId 14).
    /// </summary>
    public class AIKnowledgeLineResult
    {
        /// <summary>
        /// Gets or sets the change: Added (only in the version) or Removed (only in the Published version).
        /// </summary>
        public string Change { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the pack line.
        /// </summary>
        public string Line { get; set; } = string.Empty;
    }

    /// <summary>
    /// One glossary term (ActionId 13).
    /// </summary>
    public class AIKnowledgeTermResult
    {
        /// <summary>
        /// Gets or sets the term in English.
        /// </summary>
        public string TermEn { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the term in Spanish.
        /// </summary>
        public string TermEs { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the meaning in English.
        /// </summary>
        public string? MeaningEn { get; set; }

        /// <summary>
        /// Gets or sets the meaning in Spanish.
        /// </summary>
        public string? MeaningEs { get; set; }

        /// <summary>
        /// Gets or sets the synonyms, comma separated.
        /// </summary>
        public string? Synonyms { get; set; }
    }

    /// <summary>
    /// The outcome of creating a Draft (ActionId 1 and 15): the new version, or a negative identifier.
    /// </summary>
    public class AIKnowledgeDraftResult
    {
        /// <summary>
        /// Gets or sets the new version identifier, or -1 the portal does not exist or is not active, -2 the portal already has an open Draft, -3 there is no Published version to copy.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the version number inside the portal; null when nothing was created.
        /// </summary>
        public int? VersionNumber { get; set; }

        /// <summary>
        /// Gets or sets the open Draft that already exists when the outcome is -2.
        /// </summary>
        public int? ExistingDraftId { get; set; }
    }

    /// <summary>
    /// The outcome of publishing a Draft (ActionId 8): the published version, or a negative identifier.
    /// </summary>
    public class AIKnowledgePublishResult
    {
        /// <summary>
        /// Gets or sets the version identifier, or -1 not found or not a Draft, -2 nothing to publish, -3 the Draft has problems, -4 identical to the Published version.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the version number inside the portal.
        /// </summary>
        public int? VersionNumber { get; set; }

        /// <summary>
        /// Gets or sets the version that was Published before and is now archived.
        /// </summary>
        public int? PreviousVersionId { get; set; }

        /// <summary>
        /// Gets or sets the number of pages published.
        /// </summary>
        public int? PageCount { get; set; }

        /// <summary>
        /// Gets or sets the number of glossary terms published.
        /// </summary>
        public int? TermCount { get; set; }

        /// <summary>
        /// Gets or sets the problems that stopped the publish (only when Id is -3, at most 200).
        /// </summary>
        public List<AIKnowledgeProblemResult> Problems { get; set; } = [];
    }

    /// <summary>
    /// One problem that stopped a publish (ActionId 8, second result set).
    /// </summary>
    public class AIKnowledgeProblemResult
    {
        /// <summary>
        /// Gets or sets the code of the page that has the problem.
        /// </summary>
        public string PageCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the problem: ParentMissing, RelatedPageMissing, EndpointMissing (each with the missing code) or ParentChainTooDeepOrCircular.
        /// </summary>
        public string Problem { get; set; } = string.Empty;
    }

    /// <summary>
    /// The portal a freshness row is about: the base of the summary and of the list rows (usp_Knowledge_Freshness).
    /// </summary>
    public class AIKnowledgeFreshnessPortalResult
    {
        /// <summary>
        /// Gets or sets the portal code (diocese, parish).
        /// </summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the portal name.
        /// </summary>
        public string PortalName { get; set; } = string.Empty;
    }

    /// <summary>
    /// One row of the freshness summary: how out of date the Published catalog of one active portal is (usp_Knowledge_Freshness ActionId 1).
    /// </summary>
    public class AIKnowledgeFreshnessSummaryResult: AIKnowledgeFreshnessPortalResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the portal's menu table could be read; false means nothing was compared.
        /// </summary>
        public bool MenuAvailable { get; set; }

        /// <summary>
        /// Gets or sets the number of active menu rows that have a route (the pages the catalog should cover).
        /// </summary>
        public int MenuPageCount { get; set; }

        /// <summary>
        /// Gets or sets the Published version identifier; null when the portal has none.
        /// </summary>
        public int? PublishedVersionId { get; set; }

        /// <summary>
        /// Gets or sets the Published version number; null when the portal has none.
        /// </summary>
        public int? PublishedVersionNumber { get; set; }

        /// <summary>
        /// Gets or sets when the Published version was published (UTC).
        /// </summary>
        public DateTime? PublishedAt { get; set; }

        /// <summary>
        /// Gets or sets the number of pages (Kind 1) of the Published version.
        /// </summary>
        public int PublishedPageCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the portal has an open Draft.
        /// </summary>
        public bool HasOpenDraft { get; set; }

        /// <summary>
        /// Gets or sets the open Draft identifier; null when there is none.
        /// </summary>
        public int? DraftVersionId { get; set; }

        /// <summary>
        /// Gets or sets when the open Draft was created (UTC).
        /// </summary>
        public DateTime? DraftCreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the age of the open Draft in days; null when there is none.
        /// </summary>
        public int? DraftAgeDays { get; set; }

        /// <summary>
        /// Gets or sets the active menu pages that no Published page covers.
        /// </summary>
        public int UncoveredCount { get; set; }

        /// <summary>
        /// Gets or sets the Published pages whose menu row is gone, switched off or on another route.
        /// </summary>
        public int OrphanedCount { get; set; }

        /// <summary>
        /// Gets or sets the Published pages with no purpose text or no action.
        /// </summary>
        public int ThinCount { get; set; }

        /// <summary>
        /// Gets or sets the Active FAQ entries of the portal written against an older Published version.
        /// </summary>
        public int FaqNeedsReviewCount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the catalog is current: the menu is readable, a version is Published and all four counts are zero.
        /// </summary>
        public bool IsUpToDate { get; set; }
    }

    /// <summary>
    /// One finding of the freshness list: a page staff must work on (usp_Knowledge_Freshness ActionId 2).
    /// </summary>
    public class AIKnowledgeFreshnessItemResult: AIKnowledgeFreshnessPortalResult
    {
        /// <summary>
        /// Gets or sets the unique key of the row: portal, kind and the menu row or page it is about.
        /// </summary>
        public string RowKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the kind: 1 uncovered, 2 orphaned, 3 thin.
        /// </summary>
        public int Kind { get; set; }

        /// <summary>
        /// Gets or sets the kind as text: Uncovered, Orphaned or Thin.
        /// </summary>
        public string KindName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the page title (the menu title for an uncovered page, the catalog title otherwise).
        /// </summary>
        public string PageTitle { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the route of the page.
        /// </summary>
        public string? RoutePath { get; set; }

        /// <summary>
        /// Gets or sets why the page is listed.
        /// </summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of the menu row the finding is about; null for a catalog page with no menu link.
        /// </summary>
        public int? SourceFeatureId { get; set; }
    }

    /// <summary>
    /// The negative outcomes of the knowledge procedures that the service maps to a status code.
    /// </summary>
    public static class AIKnowledgeOutcome
    {
        /// <summary>Creating a Draft: the portal does not exist or is not active.</summary>
        public const int PortalNotFound = -1;

        /// <summary>Creating a Draft: the portal already has an open Draft.</summary>
        public const int DraftExists = -2;

        /// <summary>Copying the Published version: the portal has no Published version.</summary>
        public const int NothingPublished = -3;

        /// <summary>Publishing, discarding or editing: the version is not a Draft (or does not exist).</summary>
        public const int NotDraft = -1;

        /// <summary>Editing a page or a field: the page or field does not exist in the version.</summary>
        public const int NotFound = -2;

        /// <summary>Publishing: the Draft has no page.</summary>
        public const int NothingToPublish = -2;

        /// <summary>Publishing: the Draft has problems (listed with the answer).</summary>
        public const int HasProblems = -3;

        /// <summary>Publishing: the Draft is identical to the Published version.</summary>
        public const int Identical = -4;

        /// <summary>Changing a field sensitivity: the value is not 0 to 3.</summary>
        public const int InvalidSensitivity = -3;

        /// <summary>Changing a field sensitivity: the field already had the value, nothing was written.</summary>
        public const int Unchanged = 0;
    }
}
