namespace CatholicConnect.Report.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for ReportExportDTO in the Report microservice; it runs before the controller action. It checks the shape of the
    /// request only: whether the report exists, offers the format and accepts the parameter values is decided by the service against the report definition.
    /// </summary>
    public partial class ReportExportDTOValidator: AbstractValidator<ReportExportDTO>
    {
        /// <summary>
        /// Declares the rules: the key is required, at most ReportLimits.KeyMaxLength characters and matches ReportLimits.KeyPattern; the format is a
        /// ReportFormat value; at most ReportLimits.MaxParameterCount parameters, each name matching ReportLimits.ParameterNamePattern and at most
        /// ReportLimits.ParameterNameMaxLength characters, no name sent twice in different letter case, and each value at most
        /// ReportLimits.ParameterValueMaxLength characters.
        /// </summary>
        public ReportExportDTOValidator()
        {
            RuleFor(input => input.ReportKey).NotEmpty().WithMessage(ReportMessages.ReportKeyRequired).MaximumLength(ReportLimits.KeyMaxLength).WithMessage(ReportMessages.ReportKeyTooLong).Matches(ReportLimits.KeyPattern).WithMessage(ReportMessages.ReportKeyInvalid);
            RuleFor(input => input.Format).IsInEnum().WithMessage(ReportMessages.FormatInvalid);
            RuleFor(input => input.Parameters).NotNull().WithMessage(ReportMessages.ParametersRequired).Must(parameters => parameters is null || parameters.Count <= ReportLimits.MaxParameterCount).WithMessage(ReportMessages.TooManyParameters);
            RuleFor(input => input.Parameters).Must(parameters => parameters is null || parameters.Keys.All(name => name.Length <= ReportLimits.ParameterNameMaxLength && ParameterNameRegex.IsMatch(name))).WithMessage(ReportMessages.ParameterNameInvalid);
            RuleFor(input => input.Parameters).Must(parameters => parameters is null || parameters.Keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() == parameters.Count).WithMessage(ReportMessages.ParameterNameDuplicate);
            RuleFor(input => input.Parameters).Must(parameters => parameters is null || parameters.Values.All(value => value is null || value.Length <= ReportLimits.ParameterValueMaxLength)).WithMessage(ReportMessages.ParameterValueTooLong);
        }

        /// <summary>
        /// Gets the compiled pattern of a parameter name (ReportLimits.ParameterNamePattern).
        /// </summary>
        [GeneratedRegex(ReportLimits.ParameterNamePattern)]
        private static partial Regex ParameterNameRegex { get; }
    }
}
