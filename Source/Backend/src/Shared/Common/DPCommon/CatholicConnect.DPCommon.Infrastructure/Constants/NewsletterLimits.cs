namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Limits and fixed values of the Newsletter feature shared by the Diocese and Parish portals (dbo.Newsletter and its tables, script 163). The lengths equal the columns; the
    /// validators, the parameter sizes and the file checks all use them, and the frontend mirrors them. The values Newsletter shares with News (title, short description, link
    /// length, statuses, sources, file names and signatures, the cover image size, the date format, the sort keys title, status and publishAt) are read from NewsLimits.
    /// </summary>
    public static class NewsletterLimits
    {
        /// <summary>The longest issue period (nvarchar(100)), for example "Summer/Fall 2026".</summary>
        public const int IssuePeriodMaxLength = 100;

        /// <summary>The source type of a newsletter whose issue is an uploaded file (the smallest).</summary>
        public const int SourceTypeFile = 1;

        /// <summary>The source type of a newsletter whose issue is an external link (the largest).</summary>
        public const int SourceTypeExternalLink = 2;

        /// <summary>The largest issue file, in bytes (10 MB).</summary>
        public const int MaxIssueFileBytes = 10 * 1024 * 1024;

        /// <summary>The smallest year of the list's Year filter.</summary>
        public const int MinYear = 1900;

        /// <summary>The largest year of the list's Year filter.</summary>
        public const int MaxYear = 2999;

        /// <summary>The sort key of the issue date (the default, latest first).</summary>
        public const string SortByIssueDate = "issueDate";

        /// <summary>The Newsletter menu feature of the Diocese portal (Diocese.ModuleFeature 61, DioceseFeature.Newsletter; script 163).</summary>
        public const int DioceseNewsletterFeatureId = 61;

        /// <summary>The Newsletters menu feature of the Parish portal (Parish.ModuleFeature 20, ParishFeature.Newsletters; scripts 093 and 163).</summary>
        public const int ParishNewsletterFeatureId = 20;
    }

    /// <summary>
    /// The kinds of the files of a newsletter (dbo.NewsletterFile.Kind). The values are stored and never change.
    /// </summary>
    public enum NewsletterFileKind
    {
        /// <summary>The issue file (PDF, PNG or JPEG, at most 10 MB, one per newsletter: a new upload replaces the previous one).</summary>
        IssueFile = 2
    }

    /// <summary>
    /// The portal a Newsletter request comes through, fixed by the calling controller (never taken from the token or the request): it selects the right check (the portal's
    /// usp_ModuleRight_GetAccess and Newsletter feature) and the token must belong to it (a Diocese portal token has no parish, a Parish portal token has one).
    /// </summary>
    public enum NewsletterPortal
    {
        /// <summary>The Diocese portal (Diocese API, NewsletterController, feature 61).</summary>
        Diocese = 1,

        /// <summary>The Parish portal (Parish API, NewsletterController, feature 20).</summary>
        Parish = 2
    }
}
