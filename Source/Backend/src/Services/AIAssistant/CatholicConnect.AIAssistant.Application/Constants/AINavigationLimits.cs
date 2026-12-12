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

        /// <summary>The start of the memory cache key of the page finder; the portal and the Published version number follow.</summary>
        public const string FinderCacheKeyPrefix = "AIAssistant.FinderPages.";

        /// <summary>The words of the purpose text (as the knowledge extractor writes them, scripts/ai-knowledge) that say a menu page is not available in the portal yet (no screen, or only the Coming Soon placeholder); the finder never points to such a page. Compared without case.</summary>
        public static readonly IReadOnlyList<string> UnavailableMarks = ["not available in the portal yet", "not built yet", "no screen of its own"];
    }
}
