namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The type of a report parameter. The client always sends the value as text; the service converts it strictly to this type and refuses a value
    /// that does not convert. The numbers are part of the API contract (the catalog lists them); never renumber them.
    /// </summary>
    public enum ReportParameterType
    {
        /// <summary>Text, limited to the parameter's MaxLength.</summary>
        Text = 1,

        /// <summary>A whole number (64-bit).</summary>
        Integer = 2,

        /// <summary>A decimal number with a "." decimal point.</summary>
        Decimal = 3,

        /// <summary>A date without a time, written yyyy-MM-dd.</summary>
        Date = 4,

        /// <summary>true / false (or 1 / 0).</summary>
        Boolean = 5
    }
}
