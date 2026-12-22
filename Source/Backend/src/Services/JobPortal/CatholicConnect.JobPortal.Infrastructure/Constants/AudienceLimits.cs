namespace CatholicConnect.JobPortal.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the audience of a job (script 696, PHASE.md JP2 section 2), shared by the validators, the controller and the parameter sizes of the repository
    /// (rule 0.20). JobPortal.usp_JobAudience_Manage checks the same values again in SQL.
    /// </summary>
    public static class AudienceLimits
    {
        /// <summary>The kinds of a named place (JP11): a diocese, a parish or a school. Everyone (0) is the job audience's own kind; 2, the deanery, is retired.
        /// Also the kinds of a Place I Would Work and of the Talent Search place filter.</summary>
        public static readonly IReadOnlyList<int> PlaceKinds = [(int)AudienceKind.Diocese, (int)AudienceKind.Parish, (int)AudienceKind.School];

        /// <summary>The most places of one job's audience (@PlacesMax of usp_JobAudience_Manage).</summary>
        public const int PlacesMax = 50;

        /// <summary>The most groups of one job's audience (@GroupsMax of usp_JobAudience_Manage, phase JP8 D8-15).</summary>
        public const int GroupsMax = 20;

        /// <summary>
        /// The longest @Groups JSON text, in characters (@GroupsMaxLength of usp_JobAudience_Manage, phase JP8 D8-15): 20 groups of the longest form
        /// {"GroupKind":255,"GroupId":2147483647} take about 800 characters, so a valid list always fits and the procedure refuses a longer one before parsing it.
        /// </summary>
        public const int GroupsJsonMaxLength = 4_000;

        /// <summary>The largest page of the group picker (GetAudienceGroups, phase JP8 D8-6).</summary>
        public const int GroupPageSizeMax = 50;

        /// <summary>
        /// The largest request body of SaveJobAudience, in bytes (16 KB, [RequestSizeLimit]). 50 places of the longest form {"placeKind":3,"placeId":-2147483648}
        /// with the job id and the flag take under 2,500 bytes, so a valid audience always fits and an oversized body is refused before it is read.
        /// </summary>
        public const int RequestMaxBytes = 16_384;

        /// <summary>The sort column names the place picker accepts: the places are always listed by name, then id (the procedure's fixed order).</summary>
        public static readonly IReadOnlyCollection<string> SortColumns = ["Name"];
    }
}
