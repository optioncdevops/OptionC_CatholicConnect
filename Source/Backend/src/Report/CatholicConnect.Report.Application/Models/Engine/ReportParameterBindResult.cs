namespace CatholicConnect.Report.Application.Models.Engine
{
    /// <summary>
    /// The outcome of checking and converting the parameter values of an export against the report's declared parameters.
    /// </summary>
    public class ReportParameterBindResult
    {
        /// <summary>Gets the converted values by parameter name (one entry per declared parameter, null when no value was sent).</summary>
        public Dictionary<string, object?> Values { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Gets or sets the user-facing message of the first value that was refused; empty when every value was accepted.</summary>
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>Gets a value indicating whether every value was accepted.</summary>
        public bool IsValid => ErrorMessage.Length == 0;
    }
}
