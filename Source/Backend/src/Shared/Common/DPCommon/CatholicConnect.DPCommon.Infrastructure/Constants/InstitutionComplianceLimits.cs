namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Fixed values of the Safe Environment Compliance report of the owner portals (Institutions phase IN5, dbo.usp_InstitutionCompliance_Get, script 747): the sort whitelist
    /// of the procedure and the compliance filter. The validator reads them; the frontend of the Diocese, Parish and Congregation apps mirrors them.
    /// </summary>
    public static class InstitutionComplianceLimits
    {
        /// <summary>The sort column of the name (the default).</summary>
        public const string SortByName = "name";

        /// <summary>The sort column of the code.</summary>
        public const string SortByCode = "code";

        /// <summary>The sort column of the type.</summary>
        public const string SortByType = "type";

        /// <summary>The sort column of the owner.</summary>
        public const string SortByOwner = "owner";

        /// <summary>The sort column of the current staff count.</summary>
        public const string SortByStaff = "staff";

        /// <summary>The sort column of the compliant share.</summary>
        public const string SortByCompliance = "compliance";

        /// <summary>The sort column of the persons needing attention (expired and not cleared).</summary>
        public const string SortByAttention = "attention";

        /// <summary>Gets the sort columns the procedure accepts.</summary>
        public static readonly IReadOnlyList<string> SortColumns = [SortByName, SortByCode, SortByType, SortByOwner, SortByStaff, SortByCompliance, SortByAttention];

        /// <summary>The lowest compliance filter (1 every person compliant).</summary>
        public const byte MinComplianceStatus = 1;

        /// <summary>The highest compliance filter (3 some expired or not cleared).</summary>
        public const byte MaxComplianceStatus = 3;
    }
}
