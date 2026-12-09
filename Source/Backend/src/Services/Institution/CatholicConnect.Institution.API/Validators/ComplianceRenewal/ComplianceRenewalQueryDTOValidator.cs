namespace CatholicConnect.Institution.API.Validators.ComplianceRenewal
{
    /// <summary>
    /// FluentValidation validator for ComplianceRenewalQueryDTO (the Compliance Renewals list): the shared paging rules, a window of 1 (overdue), 30, 60 or 90 when given, a
    /// kind of 1 to 4 when given and a sort column of the whitelist (name, item, kind, dueOn).
    /// </summary>
    public class ComplianceRenewalQueryDTOValidator: AbstractValidator<ComplianceRenewalQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ComplianceRenewalQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Window).Must(window => window is StaffTrackingLimits.WindowOverdue or StaffTrackingLimits.Window30 or StaffTrackingLimits.Window60 or StaffTrackingLimits.Window90).WithMessage(StaffTrackingMessages.WindowInvalid).When(input => input.Window.HasValue);
            RuleFor(input => input.ItemKind).Must(kind => kind is (byte)ComplianceItemKind.SafeEnvironment or (byte)ComplianceItemKind.Licence or (byte)ComplianceItemKind.Certification or (byte)ComplianceItemKind.Catechist).WithMessage(StaffTrackingMessages.ItemKindInvalid).When(input => input.ItemKind.HasValue);
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StaffTrackingLimits.SortByName or StaffTrackingLimits.SortByItem or StaffTrackingLimits.SortByKind or StaffTrackingLimits.SortByDueOn).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
