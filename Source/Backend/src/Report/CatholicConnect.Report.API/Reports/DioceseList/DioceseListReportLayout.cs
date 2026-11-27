namespace CatholicConnect.Report.API.Reports.DioceseList
{
    /// <summary>
    /// The texts, fonts and sizes of the Diocese List report (sizes in hundredths of an inch, the unit of an XtraReport). Report content, like
    /// a mail body: Title Case headings, the expressions that bind each column to a DioceseListReportResult property.
    /// </summary>
    public static class DioceseListReportLayout
    {
        /// <summary>The report title.</summary>
        public const string Title = "Diocese List";

        /// <summary>The font of the report.</summary>
        public const string FontName = "Arial";

        /// <summary>The size of the body text.</summary>
        public const float BodyFontSize = 9F;

        /// <summary>The size of the title.</summary>
        public const float TitleFontSize = 16F;

        /// <summary>The page margin on every side.</summary>
        public const int Margin = 40;

        /// <summary>The printable width of an A4 landscape page within the margins.</summary>
        public const float PageWidth = 1089F;

        /// <summary>The height of the title line.</summary>
        public const float TitleHeight = 32F;

        /// <summary>The height of a text line (the printed-on line, a table row, the footer).</summary>
        public const float LineHeight = 22F;

        /// <summary>The expression of the printed-on line.</summary>
        public const string PrintedOnExpression = "'Printed On ' + FormatString('{0:dd MMM yyyy HH:mm}', Now())";

        /// <summary>The expression of the row count in the report footer.</summary>
        public const string TotalExpression = "'Total Dioceses: ' + sumCount([Code])";

        /// <summary>The page number format of the page footer.</summary>
        public const string PageNumberFormat = "Page {0} Of {1}";

        /// <summary>The columns: heading, binding expression and width (the widths add up to PageWidth).</summary>
        public static readonly IReadOnlyList<(string Header, string Expression, float Width)> Columns =
        [
            ("Code", "[Code]", 90F),
            ("Diocese Name", "[Name]", 250F),
            ("Start Date", "FormatString('{0:dd MMM yyyy}', [StartedOn])", 110F),
            ("Establishment Date", "FormatString('{0:dd MMM yyyy}', [EstablishedOn])", 130F),
            ("Mobile", "[Mobile]", 120F),
            ("Email", "[Email]", 210F),
            ("City", "[City]", 109F),
            ("Status", "Iif([IsClosed], 'Closed', 'Open')", 70F),
        ];
    }
}
