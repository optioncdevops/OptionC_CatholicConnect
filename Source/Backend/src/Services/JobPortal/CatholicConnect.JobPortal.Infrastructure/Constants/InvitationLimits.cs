namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Limits of Talent Search and the invitations to apply (phase JP7, PHASE.md D7-4, D7-7, D7-9, D7-17; scripts 751 and 752), shared by the validators, the
    /// controllers and the parameters the repositories pass to the procedures (the D5-16 pattern), so SQL and the API check the same value.
    /// </summary>
    public static class InvitationLimits
    {
        /// <summary>The longest note of an invitation (plain text, after trimming).</summary>
        public const int MessageMaxLength = 500;

        /// <summary>
        /// The one format character (Unicode category Cf) a note may hold: the zero width joiner U+200D, which joins emoji sequences. Every other format
        /// character (soft hyphen, zero width space and non-joiner, direction marks and overrides, isolates, the byte order mark, ...) is refused, by the
        /// validator and by usp_Invitation_Manage 1 (script 763), so a note cannot hide or reorder its text.
        /// </summary>
        public const char MessageAllowedFormatCharacter = '\u200D';

        /// <summary>The largest JSON body of an invitation, a decline or an unblock, in bytes ([RequestSizeLimit]).</summary>
        public const int RequestMaxBytes = 16_384;

        /// <summary>The most invitations one poster account sends in the rate window.</summary>
        public const int PerPosterMax = 30;

        /// <summary>The most invitations one unit sends in the rate window.</summary>
        public const int PerUnitMax = 100;

        /// <summary>The rate window of the invitations of a poster and of a unit, in hours.</summary>
        public const int RateWindowHours = 24;

        /// <summary>The most invitations one unit sends to one person in its window.</summary>
        public const int PerPersonUnitMax = 3;

        /// <summary>The window of the per-person-per-unit count, in days.</summary>
        public const int PersonUnitWindowDays = 30;

        /// <summary>The most invitations one person receives from all units in its window.</summary>
        public const int PerPersonMax = 10;

        /// <summary>The window of the per-person count, in days.</summary>
        public const int PersonWindowDays = 7;

        /// <summary>The most different people one poster account opens in the view window.</summary>
        public const int ProfileViewsMax = 200;

        /// <summary>The most different people one employer unit (all its poster accounts together) opens in the view window (owner decision 2026-12-07, script 762).</summary>
        public const int ProfileViewsUnitMax = 500;

        /// <summary>The view window of the profile cap, in hours.</summary>
        public const int ProfileViewWindowHours = 24;

        /// <summary>How long a record of an opening is kept, in days.</summary>
        public const int ProfileViewRetentionDays = 180;

        /// <summary>The most old records of openings one profile read deletes.</summary>
        public const int ProfileViewCleanupBatch = 50;

        /// <summary>The most skills of a search.</summary>
        public const int SearchSkillsMax = 5;

        /// <summary>The most employment types of a search (all six).</summary>
        public const int SearchEmploymentTypesMax = 6;

        /// <summary>The most workplace types of a search (all three).</summary>
        public const int SearchWorkplaceTypesMax = 3;

        /// <summary>The longest search text (keywords, a job title, a name).</summary>
        public const int SearchMaxLength = 100;

        /// <summary>The deepest row a Talent Search page may reach (PageNumber x PageSize; the scraping guard, script 759).</summary>
        public const int SearchMaxRows = 1000;

        /// <summary>The most rows of one page of the Talent Search and invitation lists.</summary>
        public const int PageSizeMax = 50;

        /// <summary>The lowest place kind of the search filter (AudienceKind.Diocese).</summary>
        public const int PlaceKindMin = (int)AudienceKind.Diocese;

        /// <summary>The highest place kind of the search filter (AudienceKind.Parish).</summary>
        public const int PlaceKindMax = (int)AudienceKind.Parish;

        /// <summary>The lowest employer (unit) kind (HiringKind.Diocese).</summary>
        public const int EmployerKindMin = (int)HiringKind.Diocese;

        /// <summary>The highest employer (unit) kind (HiringKind.Organization).</summary>
        public const int EmployerKindMax = (int)HiringKind.Organization;

        /// <summary>The lowest shown status of the Sent Invitations filter (InvitationShownStatus.Pending).</summary>
        public const int ShownStatusMin = (int)InvitationShownStatus.Pending;

        /// <summary>The highest shown status of the Sent Invitations filter (InvitationShownStatus.Closed).</summary>
        public const int ShownStatusMax = (int)InvitationShownStatus.Closed;

        /// <summary>The Talent Search sort: best match (the default).</summary>
        public const string SortBestMatch = "1";

        /// <summary>The Talent Search sort: recently updated.</summary>
        public const string SortRecentlyUpdated = "2";

        /// <summary>The Talent Search and Sent Invitations sort: name A to Z.</summary>
        public const string SortName = "3";

        /// <summary>The Sent Invitations sort: newest first (the default).</summary>
        public const string SortNewest = "1";

        /// <summary>The Sent Invitations sort: oldest first.</summary>
        public const string SortOldest = "2";

        /// <summary>The sort values Talent Search and Sent Invitations accept (the procedures' statements).</summary>
        public static readonly IReadOnlyCollection<string> SortValues = [SortBestMatch, SortRecentlyUpdated, SortName];
    }
}
