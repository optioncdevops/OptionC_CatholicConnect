namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the custom report form: the column sizes of Diocese.CustomReport and the rules of the report builder. The validators use them; the frontend mirrors them.
    /// </summary>
    public static class CustomReportLimits
    {
        /// <summary>The longest report name (Diocese.CustomReport.Name; the legacy client allowed 50 and the column 200, they disagreed).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest report description (Diocese.CustomReport.Description, the legacy limit).</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The most columns one report can show.</summary>
        public const int MaxColumns = 40;
    }

    /// <summary>
    /// The report types the Diocese portal offers (the ids of the legacy report types that belong to it; the Family, Member and Family And Member types belong to the Parish portal). The values
    /// are stored in Diocese.CustomReport.TypeId and never change.
    /// </summary>
    public enum CustomReportType
    {
        /// <summary>The pastors of the diocese (roles Bishop, Pastor, Associate Pastor, Assistant Pastor).</summary>
        Pastor = 4,

        /// <summary>The staff of the diocese.</summary>
        Staff = 5,

        /// <summary>The religious men of the diocese.</summary>
        ReligiousMen = 6,

        /// <summary>The religious women of the diocese.</summary>
        ReligiousWomen = 7
    }
}
