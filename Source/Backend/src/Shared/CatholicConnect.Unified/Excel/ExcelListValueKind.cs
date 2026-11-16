namespace CatholicConnect.Unified.Excel
{
    /// <summary>
    /// How the values of one column of an exported list are written: as text, as a date, as a date and time, or as a number.
    /// </summary>
    public enum ExcelListValueKind
    {
        /// <summary>The value is written as text (an inline string, never read as a formula).</summary>
        Text = 0,

        /// <summary>The value (DateTime, DateOnly or DateTimeOffset) is written as an Excel date shown yyyy-mm-dd.</summary>
        Date = 1,

        /// <summary>The value (DateTime or DateTimeOffset) is written as an Excel date and time shown yyyy-mm-dd hh:mm.</summary>
        DateTime = 2,

        /// <summary>The value (an integer or a decimal number) is written as a number.</summary>
        Number = 3
    }
}
