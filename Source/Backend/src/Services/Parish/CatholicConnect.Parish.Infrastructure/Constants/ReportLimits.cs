namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the report outputs (decision P74): the rows of one print page and of one Excel export, and the values the report filters accept.
    /// </summary>
    public static class ReportLimits
    {
        /// <summary>The most rows a print answers (a larger result is refused with "Too Many Rows To Print").</summary>
        public const int PrintRowsMax = 2000;

        /// <summary>The most rows an export writes (a larger result is refused with "Too Many Rows To Export").</summary>
        public const int ExportRowsMax = 20000;

        /// <summary>The most mailing labels one print answers (100 Avery 5160 sheets; a larger set is refused with "Too Many Labels").</summary>
        public const int LabelRowsMax = 3000;

        /// <summary>The highest gender value (0 male, 1 female; the column check of Parish.Member).</summary>
        public const byte GenderMax = 1;

        /// <summary>The lowest marital status value (1 single).</summary>
        public const byte MaritalStatusMin = 1;

        /// <summary>The highest marital status value (2 married).</summary>
        public const byte MaritalStatusMax = 2;

        /// <summary>The first year the family statistics accept (the first year Parish.usp_Report_FamilyStatistics lists).</summary>
        public const int YearMin = 1800;

        /// <summary>The last year the family statistics accept (a year that has not started answers no month).</summary>
        public const int YearMax = 2200;
    }
}
