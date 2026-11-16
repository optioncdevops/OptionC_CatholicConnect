namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of a custom report (decision P73): the column sizes of Parish.CustomReport and the number of columns a report may hold.
    /// </summary>
    public static class CustomReportLimits
    {
        /// <summary>The longest report name (Parish.CustomReport.Name; the legacy form allowed 50).</summary>
        public const int NameMaxLength = 50;

        /// <summary>The longest description (Parish.CustomReport.Description; the legacy form allowed 500).</summary>
        public const int DescriptionMaxLength = 500;

        /// <summary>The most columns a report holds (the largest catalogue, the member report, has 50).</summary>
        public const int ColumnsMax = 60;

        /// <summary>The first column of the table type Parish.CustomReportColumnType.</summary>
        public const string ColumnIdField = "ColumnId";

        /// <summary>The second column of the table type Parish.CustomReportColumnType.</summary>
        public const string SortOrderField = "SortOrder";

        /// <summary>The first column of every row of Parish.usp_CustomReport_Run: the id of the row's person or family.</summary>
        public const string RowKeyField = "RowKey";
    }
}
