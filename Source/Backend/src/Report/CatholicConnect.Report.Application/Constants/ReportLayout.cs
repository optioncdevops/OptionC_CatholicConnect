namespace CatholicConnect.Report.Application.Constants
{
    /// <summary>
    /// Layout values of the tabular report (TabularReportBuilder), in the report unit (hundredths of an inch) and in points for fonts.
    /// </summary>
    public static class ReportLayout
    {
        /// <summary>The page margin on every side.</summary>
        public const int PageMargin = 40;

        /// <summary>The font of every text.</summary>
        public const string FontName = "Arial";

        /// <summary>The font size of the title.</summary>
        public const float TitleFontSize = 14f;

        /// <summary>The font size of the table header and the rows.</summary>
        public const float TableFontSize = 9f;

        /// <summary>The font size of the "Printed By" line and the page number.</summary>
        public const float SmallFontSize = 8f;

        /// <summary>The height of the band holding the title and the "Printed By" line.</summary>
        public const float ReportHeaderHeight = 60f;

        /// <summary>The height of the title label.</summary>
        public const float TitleHeight = 30f;

        /// <summary>The top of the "Printed By" line.</summary>
        public const float PrintedByTop = 32f;

        /// <summary>The height of a line of small text ("Printed By", page number).</summary>
        public const float SmallLineHeight = 20f;

        /// <summary>The height of the table header row (repeated on every page).</summary>
        public const float HeaderRowHeight = 22f;

        /// <summary>The height of a data row.</summary>
        public const float RowHeight = 20f;

        /// <summary>The height of the page footer band.</summary>
        public const float PageFooterHeight = 25f;

        /// <summary>The top of the page number in the footer band.</summary>
        public const float PageNumberTop = 5f;

        /// <summary>The left and right padding of a table cell.</summary>
        public const int CellPaddingHorizontal = 4;

        /// <summary>The top and bottom padding of a table cell.</summary>
        public const int CellPaddingVertical = 2;
    }
}
