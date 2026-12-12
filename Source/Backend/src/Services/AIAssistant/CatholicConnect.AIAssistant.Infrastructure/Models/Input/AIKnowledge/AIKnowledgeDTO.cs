namespace CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIKnowledge
{
    /// <summary>
    /// Query DTO of the knowledge version list. Bound from the query string of AIKnowledgeController.GetAIKnowledgeVersionList. The search text is a prefix of the build label. Sort
    /// columns: VersionNumber, Status and CreatedAt; with no sort the list is by portal, newest version first.
    /// </summary>
    public class AIKnowledgeVersionQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the portal filter (diocese, parish, ...); null for every portal.
        /// </summary>
        public string? PortalCode { get; set; }

        /// <summary>
        /// Gets or sets the status filter: 1 Draft, 2 Published, 3 Archived, 4 Discarded; null for all.
        /// </summary>
        public int? Status { get; set; }

        /// <summary>
        /// Gets or sets one version by its identifier; null for no such filter.
        /// </summary>
        public int? VersionId { get; set; }
    }

    /// <summary>
    /// Query DTO of the pages of one knowledge version. Bound from the query string of AIKnowledgeController.GetAIKnowledgePageList. The search text is a prefix of the English title, or of
    /// the route when it starts with a slash. Sort columns: Title, Route, Code and SortOrder (default). No pack text is in a list.
    /// </summary>
    public class AIKnowledgePageQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the version whose pages are listed.
        /// </summary>
        public int VersionId { get; set; }

        /// <summary>
        /// Gets or sets the parent page whose children are listed; null for every page of the version.
        /// </summary>
        public int? ParentId { get; set; }
    }

    /// <summary>
    /// Query DTO of the differences between a version and the Published version of its portal. Bound from the query string of AIKnowledgeController.GetAIKnowledgeDiff. Sort columns:
    /// PageCode (default) and Change.
    /// </summary>
    public class AIKnowledgeDiffQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the version that is compared with the Published version of its portal.
        /// </summary>
        public int VersionId { get; set; }
    }

    /// <summary>
    /// Query DTO of the glossary. Bound from the query string of AIKnowledgeController.GetAIKnowledgeGlossaryList. The search text is a prefix of the English or Spanish term.
    /// </summary>
    public class AIKnowledgeGlossaryQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the version whose glossary is listed (a Draft under review, for example); null reads the glossary of the Published version of <see cref="PortalCode"/>.
        /// </summary>
        public int? VersionId { get; set; }

        /// <summary>
        /// Gets or sets the portal whose Published glossary is listed when no version is given.
        /// </summary>
        public string? PortalCode { get; set; }
    }

    /// <summary>
    /// Query DTO of the freshness findings (the catalog pages that are out of date). Bound from the query string of AIKnowledgeController.GetAIKnowledgeFreshnessList. Sort columns: Portal (default),
    /// Kind, Page, Route and Reason. There is no text search: the list is filtered by portal and kind.
    /// </summary>
    public class AIKnowledgeFreshnessQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the portal filter (diocese, parish); null for every active portal.
        /// </summary>
        public string? PortalCode { get; set; }

        /// <summary>
        /// Gets or sets the kind filter: 1 uncovered, 2 orphaned, 3 thin; null for all.
        /// </summary>
        public int? Kind { get; set; }
    }

    /// <summary>
    /// The key of one page of one version: the version and the page code. Bound from the query string of the page reads, and the base of the page edits.
    /// </summary>
    public class AIKnowledgePageKeyDTO
    {
        /// <summary>
        /// Gets or sets the version the page belongs to.
        /// </summary>
        public int VersionId { get; set; }

        /// <summary>
        /// Gets or sets the code of the page inside the version.
        /// </summary>
        public string PageCode { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to create a Draft of a portal's catalog. Bound from the JSON body of AIKnowledgeController.CreateAIKnowledgeDraft. The staff user is the signed-in user, never a value of the request.
    /// </summary>
    public class AIKnowledgeDraftDTO
    {
        /// <summary>
        /// Gets or sets the portal the Draft is for (an active portal such as diocese or parish).
        /// </summary>
        public string PortalCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the free text that names the build or the reason of the Draft; optional.
        /// </summary>
        public string? BuildLabel { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Draft starts as a copy of the Published version (the staff review path); false creates an empty Draft for the extractor to fill.
        /// </summary>
        public bool CopyPublished { get; set; }
    }

    /// <summary>
    /// Input DTO that names one version: the Draft to publish or to discard. Bound from the JSON body of AIKnowledgeController.PublishAIKnowledgeVersion and DiscardAIKnowledgeDraft.
    /// </summary>
    public class AIKnowledgeVersionIdDTO
    {
        /// <summary>
        /// Gets or sets the version.
        /// </summary>
        public int VersionId { get; set; }
    }

    /// <summary>
    /// Input DTO to add or change one glossary term of a Draft. Bound from the JSON body of AIKnowledgeController.SaveAIKnowledgeTerm. A term is found by its English text.
    /// </summary>
    public class AIKnowledgeTermDTO
    {
        /// <summary>
        /// Gets or sets the Draft the term belongs to.
        /// </summary>
        public int VersionId { get; set; }

        /// <summary>
        /// Gets or sets the term in English (the key of the term inside the version).
        /// </summary>
        public string TermEn { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the term in Spanish.
        /// </summary>
        public string TermEs { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the meaning in English; optional.
        /// </summary>
        public string? MeaningEn { get; set; }

        /// <summary>
        /// Gets or sets the meaning in Spanish; optional.
        /// </summary>
        public string? MeaningEs { get; set; }

        /// <summary>
        /// Gets or sets the English and Spanish synonyms, comma separated; optional.
        /// </summary>
        public string? Synonyms { get; set; }
    }

    /// <summary>
    /// Input DTO to edit the staff text of one page of a Draft. Bound from the JSON body of AIKnowledgeController.UpdateAIKnowledgePage. The English title, the route, the code and the structure
    /// are not editable: they come from the portal menu and the extractor.
    /// </summary>
    public class AIKnowledgePageUpdateDTO: AIKnowledgePageKeyDTO
    {
        /// <summary>
        /// Gets or sets the Spanish title.
        /// </summary>
        public string TitleEs { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the English purpose text the model reads; null or empty clears it.
        /// </summary>
        public string? PurposeEn { get; set; }

        /// <summary>
        /// Gets or sets the Spanish purpose text; null or empty clears it.
        /// </summary>
        public string? PurposeEs { get; set; }
    }

    /// <summary>
    /// Input DTO to change the sensitivity of one field of a Draft page. Bound from the JSON body of AIKnowledgeController.UpdateAIKnowledgeFieldSensitivity.
    /// </summary>
    public class AIKnowledgeFieldSensitivityDTO: AIKnowledgePageKeyDTO
    {
        /// <summary>
        /// Gets or sets the code of the field of the page.
        /// </summary>
        public string FieldCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the sensitivity: 0 none, 1 personal, 2 sensitive, 3 restricted.
        /// </summary>
        public int Sensitivity { get; set; }
    }

    /// <summary>
    /// The lengths of the knowledge columns (the columns of AIAssistant.KnowledgeVersion, KnowledgePage and KnowledgeTerm), the status values and the sort whitelists of the staff screens.
    /// </summary>
    public static class AIKnowledgeLimits
    {
        /// <summary>The longest portal code (AIAssistant.KnowledgePortal.Code).</summary>
        public const int PortalCodeMaxLength = 30;

        /// <summary>The characters of a portal code: lower-case letters, digits and the hyphen (the table check).</summary>
        public const string PortalCodePattern = "^[a-z0-9-]+$";

        /// <summary>The longest build label (AIAssistant.KnowledgeVersion.BuildLabel).</summary>
        public const int BuildLabelMaxLength = 100;

        /// <summary>The longest page code or field code (AIAssistant.KnowledgePage.Code and KnowledgeField.Code).</summary>
        public const int CodeMaxLength = 100;

        /// <summary>The longest Spanish page title (AIAssistant.KnowledgePage.TitleEs).</summary>
        public const int TitleMaxLength = 200;

        /// <summary>The longest page purpose text (AIAssistant.KnowledgePage.PurposeEn and PurposeEs).</summary>
        public const int PurposeMaxLength = 1000;

        /// <summary>The longest glossary term (AIAssistant.KnowledgeTerm.TermEn and TermEs).</summary>
        public const int TermMaxLength = 200;

        /// <summary>The longest glossary meaning (AIAssistant.KnowledgeTerm.MeaningEn and MeaningEs).</summary>
        public const int MeaningMaxLength = 500;

        /// <summary>The longest glossary synonym list (AIAssistant.KnowledgeTerm.Synonyms).</summary>
        public const int SynonymsMaxLength = 400;

        /// <summary>The highest field sensitivity: 3 restricted.</summary>
        public const int SensitivityMax = 3;

        /// <summary>The sort columns of the version list (the whitelist of usp_Knowledge_Manage ActionId 10).</summary>
        public static readonly IReadOnlyCollection<string> VersionSortColumns = ["VersionNumber", "Status", "CreatedAt"];

        /// <summary>The sort columns of the page list (the whitelist of usp_Knowledge_Manage ActionId 11).</summary>
        public static readonly IReadOnlyCollection<string> PageSortColumns = ["Title", "Route", "Code", "SortOrder"];

        /// <summary>The sort columns of the diff (the whitelist of usp_Knowledge_Manage ActionId 7).</summary>
        public static readonly IReadOnlyCollection<string> DiffSortColumns = ["PageCode", "Change"];

        /// <summary>The sort columns of the freshness list (the whitelist of usp_Knowledge_Freshness ActionId 2).</summary>
        public static readonly IReadOnlyCollection<string> FreshnessSortColumns = ["Portal", "Kind", "Page", "Route", "Reason"];
    }

    /// <summary>
    /// The kinds of freshness finding (the Kind column of usp_Knowledge_Freshness ActionId 2).
    /// </summary>
    public static class AIKnowledgeFreshnessKind
    {
        /// <summary>An active menu page that no Published page covers.</summary>
        public const int Uncovered = 1;

        /// <summary>A Published page whose menu row is gone, switched off or on another route.</summary>
        public const int Orphaned = 2;

        /// <summary>A Published page with no purpose text or no action.</summary>
        public const int Thin = 3;
    }

    /// <summary>
    /// The status values of a knowledge version (the Status column of AIAssistant.KnowledgeVersion).
    /// </summary>
    public static class AIKnowledgeStatus
    {
        /// <summary>A Draft that is extracted or under review.</summary>
        public const int Draft = 1;

        /// <summary>The Published version, the only one the chat reads.</summary>
        public const int Published = 2;

        /// <summary>A version that a later publish replaced.</summary>
        public const int Archived = 3;

        /// <summary>A Draft that staff discarded.</summary>
        public const int Discarded = 4;
    }
}
