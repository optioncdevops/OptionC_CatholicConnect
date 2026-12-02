namespace CatholicConnect.Report.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for CertificateLayoutDraft: the rules a parish certificate design must meet before ViewerLayoutStore saves it. The designer only
    /// offers what is allowed, but the design arrives from the browser, so the server checks it again: the layout is at most CertificateLayoutLimits.LayoutMaxBytes;
    /// it is bound only to its certificate's own data (one ObjectDataSource of the certificate's data type, no data member, no other data component); it has no
    /// parameters or calculated fields and no scripts; it holds only the controls and bands of CertificateDesignRules.AllowedControlTypes; it loads no picture, link, style sheet,
    /// XML data, source report or PDF attachment from an address or a file and uses no label markup (which can carry pictures and links); and every expression can be read and uses only fields of the certificate. Each refusal carries a ReportMessages text the designer shows.
    /// </summary>
    public class CertificateLayoutDraftValidator: AbstractValidator<CertificateLayoutDraft>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CertificateLayoutDraftValidator"/> class with the rules of a certificate design.
        /// </summary>
        public CertificateLayoutDraftValidator()
        {
            RuleFor(draft => draft.Size).LessThanOrEqualTo(CertificateLayoutLimits.LayoutMaxBytes).WithMessage(ReportMessages.CertificateDesignTooLarge);
            RuleFor(draft => draft).Must(draft => draft.Report.DataSource is ObjectDataSource dataSource && Equals(dataSource.DataSource, draft.DataType) && string.IsNullOrEmpty(dataSource.DataMember) && string.IsNullOrEmpty(draft.Report.DataMember) && draft.Report.ComponentStorage.Cast<object>().All(component => ReferenceEquals(component, dataSource))).WithMessage(ReportMessages.CertificateDataSourceInvalid);
            RuleFor(draft => draft.Report).Must(report => report.Parameters.Count == 0 && report.CalculatedFields.Count == 0).WithMessage(ReportMessages.CertificateParametersNotAllowed);
            RuleFor(draft => draft.Report).Must(report => string.IsNullOrWhiteSpace(report.ScriptsSource) && string.IsNullOrWhiteSpace(report.ScriptReferencesString) && report.AllControls<XRControl>().Prepend(report).All(control => control.Scripts.GetType().GetProperties().Where(property => property.PropertyType == typeof(string) && property.GetIndexParameters().Length == 0).All(property => string.IsNullOrEmpty(property.GetValue(control.Scripts) as string)))).WithMessage(ReportMessages.CertificateScriptsNotAllowed);
            RuleForEach(draft => draft.Report.AllControls<XRControl>()).Must(control => CertificateDesignRules.AllowedControlTypes.Contains(control.GetType())).WithMessage((_, control) => string.Format(CultureInfo.InvariantCulture, ReportMessages.CertificateControlNotSupported, control.Name)).OverridePropertyName(nameof(CertificateLayoutDraft.Report));
            RuleFor(draft => draft.Report).Must(report => report.AllControls<XRControl>().Prepend(report).All(control => string.IsNullOrEmpty(control.NavigateUrl) && (control is not XRPictureBox picture || string.IsNullOrEmpty(picture.ImageUrl)) && control.ExpressionBindings.All(binding => !CertificateDesignRules.ForbiddenBindingProperties.Contains(binding.PropertyName)))).WithMessage(ReportMessages.CertificateExternalContentNotAllowed);
            RuleFor(draft => draft.Report).Must(report => string.IsNullOrEmpty(report.StyleSheetPath) && string.IsNullOrEmpty(report.XmlDataPath) && string.IsNullOrEmpty(report.SourceUrl) && report.ExportOptions.Pdf.Attachments.Count == 0 && !report.AllControls<XRLabel>().Any(label => label.AllowMarkupText)).WithMessage(ReportMessages.CertificateExternalContentNotAllowed);
            RuleForEach(draft => draft.Report.AllControls<XRControl>().Prepend(draft.Report).SelectMany(control => control.ExpressionBindings.Select(binding => new KeyValuePair<XRControl, ExpressionBinding>(control, binding)))).Must(item => string.IsNullOrWhiteSpace(item.Value.Expression) || CriteriaOperator.TryParse(item.Value.Expression) is not null).WithMessage((_, item) => string.Format(CultureInfo.InvariantCulture, ReportMessages.CertificateExpressionInvalid, item.Key.Name)).Must((draft, item) => CriteriaOperator.TryParse(item.Value.Expression) is not CriteriaOperator expression || CriteriaColumnAffinityResolver.GetColumnNames(expression).All(field => draft.DataType.GetProperty(field) is not null)).WithMessage((draft, item) => string.Format(CultureInfo.InvariantCulture, ReportMessages.CertificateFieldUnknown, CriteriaColumnAffinityResolver.GetColumnNames(CriteriaOperator.TryParse(item.Value.Expression)).FirstOrDefault(field => draft.DataType.GetProperty(field) is null), item.Key.Name)).OverridePropertyName(nameof(XRControl.ExpressionBindings));
        }
    }
}
