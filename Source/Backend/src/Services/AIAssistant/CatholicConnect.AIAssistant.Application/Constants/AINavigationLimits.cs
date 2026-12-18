namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The limits and fixed words of the navigation card of the portal chat.
    /// </summary>
    public static class AINavigationLimits
    {
        /// <summary>The most pages one card shows (the first routes the reply names).</summary>
        public const int MaxPages = 3;

        /// <summary>The most routes of a reply that are looked up in the catalog (a reply may name routes that are not Published pages).</summary>
        public const int MaxRoutesRead = 6;

        /// <summary>The most buttons that open another page one card page shows.</summary>
        public const int MaxLinksPerPage = 2;

        /// <summary>The start of the route of an add page: the only pages besides the menu pages that open from a link (an edit or detail page needs the record chosen on its list).</summary>
        public const string AddRoutePrefix = "/add-";

        /// <summary>The most words a message may have to be answered by the page finder with no model call: a longer message is a question for the FAQ or the model.</summary>
        public const int FinderMaxWords = 12;

        /// <summary>The most search terms the page finder takes from a message.</summary>
        public const int FinderMaxTerms = 5;

        /// <summary>How many minutes the pages of one portal and one Published version are kept in memory by the page finder. The key holds the version number, so a new publication is read at once; the time only frees the memory.</summary>
        public const int FinderCacheMinutes = 10;

        /// <summary>The most pages (besides the page the user is on) whose help is added to the prompt of the model when the question names them: a question about another page ("How do I add a parish?" asked on the dashboard) is answered from that page's help.</summary>
        public const int RelatedMaxPages = 2;

        /// <summary>The most subject words the related-page ranking takes from a message.</summary>
        public const int RelatedMaxTerms = 6;

        /// <summary>A related page is kept only when its score is at least this share of the best score, so a weak second match does not add a page of noise to the prompt.</summary>
        public const double RelatedMinScoreShare = 0.5;

        /// <summary>How much a word that names the portal itself ("diocese" on the Diocese portal) counts against a word that names a topic: the portal word is in many titles and says little.</summary>
        public const double RelatedPortalWordWeight = 0.3;

        /// <summary>How much a subject word found in the route of a page (not in its title) counts against one found in the title: the route is the name the page goes by ("/vicariates" is the page titled "Deanery").</summary>
        public const double RelatedRouteWordWeight = 0.8;

        /// <summary>The factor applied to the score of a form page (add, edit, import ...) when the message does not ask for that task, so "which page lists the vicariates" prefers the list page to the Add Vicariate page.</summary>
        public const double RelatedFormPageFactor = 0.7;

        /// <summary>The score a how-to word of the message (add, edit, create ...) adds when the page title holds it, so "add a parish" prefers the Add Parish page.</summary>
        public const double RelatedActionWordBonus = 0.5;

        /// <summary>The score taken off for each word of the page title that the message does not name, so the page whose title is only the asked topic ranks above a longer title.</summary>
        public const double RelatedExtraWordPenalty = 0.05;

        /// <summary>The score a page adds when the message names its whole title in order ("add a new record in My Household" names the page "My Household"), so a title that holds a word the topic search skips ("my") is not outranked by the list or form page of the same topic.</summary>
        public const double RelatedNamedTitleBonus = 0.5;

        /// <summary>The fewest words a title must have for <see cref="RelatedNamedTitleBonus"/>: a one-word title is already found by its topic word.</summary>
        public const int RelatedNamedTitleMinWords = 2;

        /// <summary>The share of the pages whose purpose text may hold a word for the word to count in the purpose match (a word that more than this share of the pages mention, like "name", says nothing about one page).</summary>
        public const double RelatedPurposeCommonShare = 0.2;

        /// <summary>The most titles of one menu group in the portal map of an overview answer.</summary>
        public const int OverviewMaxTitlesPerGroup = 14;

        /// <summary>The most menu groups in the portal map of an overview answer.</summary>
        public const int OverviewMaxGroups = 30;

        /// <summary>The route starts of pages that are forms or views of one record, left out of the portal map of an overview answer.</summary>
        public static readonly IReadOnlyList<string> OverviewSkippedRoutePrefixes = ["/add-", "/edit-", "/import-", "/view-", "/clone-", "/print-"];

        /// <summary>The start of the memory cache key of the page finder; the portal and the Published version number follow.</summary>
        public const string FinderCacheKeyPrefix = "AIAssistant.FinderPages.";

        /// <summary>The words of the purpose text (as the knowledge extractor writes them, scripts/ai-knowledge) that say a menu page is not available in the portal yet (no screen, or only the Coming Soon placeholder); the finder never points to such a page. Compared without case.</summary>
        public static readonly IReadOnlyList<string> UnavailableMarks = ["not available in the portal yet", "not built yet", "no screen of its own"];
    }
}
