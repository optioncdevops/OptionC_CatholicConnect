namespace CatholicConnect.Report.Application.Services.Engine
{
    /// <summary>
    /// Checks the parameter values of an export against the report's declared parameters and converts them strictly (ConversionHelper.To*Null) to
    /// their types, so a stored procedure only ever receives typed values of parameters the report declares.
    /// </summary>
    public class ReportParameterBinder: IReportParameterBinder
    {
        /// <summary>
        /// Checks and converts the parameter values of an export.
        /// </summary>
        /// <remarks>
        /// Business Logic: A name the report does not declare is refused (ParameterUnknown). For each declared parameter, in order: an empty or
        /// missing value is refused when the parameter is required (ParameterRequired) and is null otherwise; a Text value longer than MaxLength is
        /// refused (ParameterTooLong); an Integer, Decimal, Date (yyyy-MM-dd, given as a DateTime at midnight) or Boolean value that does not
        /// convert is refused (ParameterInvalid). Values are trimmed; names are compared without regard to letter case. The first refusal stops the check.
        /// </remarks>
        /// <param name="definition">The report whose parameters apply.</param>
        /// <param name="values">The values sent, as text, by parameter name.</param>
        /// <returns>The converted values (one per declared parameter), or the message of the first refused value.</returns>
        public ReportParameterBindResult Bind(IReportDefinition definition, IReadOnlyDictionary<string, string?> values)
        {
            ArgumentNullException.ThrowIfNull(definition);
            ArgumentNullException.ThrowIfNull(values);
            var result = new ReportParameterBindResult();

            string? unknown = values.Keys.FirstOrDefault(name => !definition.Parameters.Any(parameter => string.Equals(parameter.Name, name, StringComparison.OrdinalIgnoreCase)));
            if (unknown is not null)
            {
                result.ErrorMessage = string.Format(CultureInfo.InvariantCulture, ReportMessages.ParameterUnknown, unknown);
                return result;
            }

            foreach (var parameter in definition.Parameters)
            {
                string? text = values.FirstOrDefault(pair => string.Equals(pair.Key, parameter.Name, StringComparison.OrdinalIgnoreCase)).Value?.Trim();
                if (string.IsNullOrEmpty(text))
                {
                    if (parameter.Required)
                    {
                        result.ErrorMessage = string.Format(CultureInfo.InvariantCulture, ReportMessages.ParameterRequired, parameter.Label);
                        return result;
                    }

                    result.Values[parameter.Name] = null;
                    continue;
                }

                object? value = parameter.Type switch
                {
                    ReportParameterType.Text => text.Length <= parameter.MaxLength ? text : null,
                    ReportParameterType.Integer => ConversionHelper.ToInt64Null(text),
                    ReportParameterType.Decimal => ConversionHelper.ToDecimalNull(text),
                    ReportParameterType.Date => ConversionHelper.ToDateOnlyNull(text, ReportLimits.DateParameterFormat)?.ToDateTime(TimeOnly.MinValue),
                    ReportParameterType.Boolean => ConversionHelper.ToBooleanNull(text),
                    _ => null
                };
                if (value is null)
                {
                    var message = parameter.Type == ReportParameterType.Text ? ReportMessages.ParameterTooLong : ReportMessages.ParameterInvalid;
                    result.ErrorMessage = string.Format(CultureInfo.InvariantCulture, message, parameter.Label);
                    return result;
                }

                result.Values[parameter.Name] = value;
            }

            return result;
        }
    }
}
