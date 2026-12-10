namespace CatholicConnect.Diocese.API.Validators.Congregation
{
    /// <summary>
    /// FluentValidation validator for CongregationApprovalQueryDTO (the Approvals list and tab, phase RC8): the presence is a valid identifier when given, the shared
    /// paging, search and sort rules, and valid item kind, approval status and assignment kind filters.
    /// </summary>
    public class CongregationApprovalQueryDTOValidator: AbstractValidator<CongregationApprovalQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationApprovalQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired).When(input => input.PresenceId.HasValue);
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.ItemKind).Must(kind => kind is (byte)CongregationApprovalItemKind.Assignment or (byte)CongregationApprovalItemKind.ParishLink)
                .WithMessage(DPCommonMessages.ApprovalItemKindInvalid).When(input => input.ItemKind.HasValue);
            RuleFor(input => input.ApprovalStatus).Must(status => status is >= (byte)CongregationApprovalStatus.Pending and <= (byte)CongregationApprovalStatus.Declined)
                .WithMessage(DPCommonMessages.ApprovalStatusInvalid).When(input => input.ApprovalStatus.HasValue);
            RuleFor(input => input.AssignmentKind).Must(kind => kind is (byte)CongregationAssignmentKind.Institution or (byte)CongregationAssignmentKind.ParishMinistry or (byte)CongregationAssignmentKind.DiocesanInstitutionOrOffice).WithMessage(DPCommonMessages.ApprovalAssignmentKindInvalid)
                .When(input => input.AssignmentKind.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationPortalManagedQueryDTO (the read-only switch, phase RC8): a presence is given.
    /// </summary>
    public class CongregationPortalManagedQueryDTOValidator: AbstractValidator<CongregationPortalManagedQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the switch query.
        /// </summary>
        public CongregationPortalManagedQueryDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
        }
    }
}
