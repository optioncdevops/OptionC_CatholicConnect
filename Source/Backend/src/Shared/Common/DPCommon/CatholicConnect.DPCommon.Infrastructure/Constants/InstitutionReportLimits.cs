namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Fixed values of the Institutions report of the owner portals (Institutions phase IN4, dbo.usp_InstitutionReport_Get, script 831): the sort whitelist of the procedure and the
    /// Parish portal relation filter. The validator reads them; the frontend of the Diocese, Parish and Congregation apps mirrors them.
    /// </summary>
    public static class InstitutionReportLimits
    {
        /// <summary>The sort column of the name (the default).</summary>
        public const string SortByName = "name";

        /// <summary>The sort column of the code.</summary>
        public const string SortByCode = "code";

        /// <summary>The sort column of the type.</summary>
        public const string SortByType = "type";

        /// <summary>The sort column of the owner.</summary>
        public const string SortByOwner = "owner";

        /// <summary>The sort column of the diocese (the Congregation portal).</summary>
        public const string SortByDiocese = "diocese";

        /// <summary>The sort column of the located-in parish.</summary>
        public const string SortByParish = "parish";

        /// <summary>The sort column of the established date.</summary>
        public const string SortByEstablishedOn = "establishedOn";

        /// <summary>The sort column of the closing date.</summary>
        public const string SortByClosedOn = "closedOn";

        /// <summary>The sort column of the status.</summary>
        public const string SortByStatus = "status";

        /// <summary>The sort columns the procedure accepts.</summary>
        public static readonly IReadOnlyList<string> SortColumns = [SortByName, SortByCode, SortByType, SortByOwner, SortByDiocese, SortByParish, SortByEstablishedOn, SortByClosedOn, SortByStatus];

        /// <summary>The lowest Parish portal relation (1 owned).</summary>
        public const byte MinParishRelation = 1;

        /// <summary>The highest Parish portal relation (3 supported).</summary>
        public const byte MaxParishRelation = 3;
    }
}
