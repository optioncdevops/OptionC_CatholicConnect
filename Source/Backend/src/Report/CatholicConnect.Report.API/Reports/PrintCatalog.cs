namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// The names of the reports the DevExpress viewer can open, and the names of their URL parameters. A report URL is
    /// "{ReportName}?{parameter}={value}&amp;..." (for example "DioceseList?search=Ma&amp;isClosed=false"); the frontend uses the same names.
    /// </summary>
    public static class PrintCatalog
    {
        /// <summary>The Diocese List report (the Parish Acutis "Diocese Details" list on paper).</summary>
        public const string DioceseList = nameof(DioceseList);

        /// <summary>The Users report (Reports/Users/DXItem, a designer layout over the Diocese List rows; it takes the same parameters).</summary>
        public const string Users = nameof(Users);

        /// <summary>The Baptism Certificate report (Reports/BaptismCertificate, a designer layout over one Parish baptism entry; parameter IdParameter).</summary>
        public const string BaptismCertificate = nameof(BaptismCertificate);

        /// <summary>The Confirmation Certificate report (Reports/ConfirmationCertificate, a designer layout over one Parish confirmation entry; parameter IdParameter).</summary>
        public const string ConfirmationCertificate = nameof(ConfirmationCertificate);

        /// <summary>The First Holy Communion Certificate report (Reports/EucharistCertificate, a designer layout over one Parish first holy communion entry; parameter IdParameter).</summary>
        public const string EucharistCertificate = nameof(EucharistCertificate);

        /// <summary>The Holy Matrimony Certificate report (Reports/MatrimonyCertificate, a designer layout over one Parish matrimony entry; parameter IdParameter).</summary>
        public const string MatrimonyCertificate = nameof(MatrimonyCertificate);

        /// <summary>The entry id parameter of the sacrament certificates (a positive integer; the frontend sends it as "id").</summary>
        public const string IdParameter = "id";

        /// <summary>The search parameter: prefix of the code or name.</summary>
        public const string SearchParameter = "search";

        /// <summary>The status parameter: "true" closed, "false" open, absent all.</summary>
        public const string IsClosedParameter = "isClosed";

        /// <summary>The sort column parameter (the column keys of the list page).</summary>
        public const string SortByParameter = "sortBy";

        /// <summary>The sort direction parameter: "true" descending.</summary>
        public const string SortDescendingParameter = "sortDescending";
    }
}
