namespace CatholicConnect.Report.Application.Contracts.Engine
{
    /// <summary>
    /// Checks the parameter values of an export against the report's declared parameters and converts them to their types.
    /// </summary>
    public interface IReportParameterBinder
    {
        /// <summary>
        /// Checks and converts the parameter values of an export.
        /// </summary>
        /// <param name="definition">The report whose parameters apply.</param>
        /// <param name="values">The values sent, as text, by parameter name.</param>
        /// <returns>The converted values, or the message of the first refused value.</returns>
        ReportParameterBindResult Bind(IReportDefinition definition, IReadOnlyDictionary<string, string?> values);
    }
}
