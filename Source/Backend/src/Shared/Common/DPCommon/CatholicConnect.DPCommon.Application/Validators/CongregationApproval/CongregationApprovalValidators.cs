namespace CatholicConnect.DPCommon.Application.Validators.CongregationApproval
{
    /// <summary>
    /// FluentValidation validator for CongregationApprovalItemDTO (the item of the Approve and Decline dialogs): the item kind is Assignment or Parish Link and the row is
    /// a valid identifier.
    /// </summary>
    public class CongregationApprovalItemDTOValidator: AbstractValidator<CongregationApprovalItemDTO>
    {
        /// <summary>
        /// Declares the rules of an inbox item.
        /// </summary>
        public CongregationApprovalItemDTOValidator()
        {
            RuleFor(input => input.ItemKind).Must(kind => kind is (byte)CongregationApprovalItemKind.Assignment or (byte)CongregationApprovalItemKind.ParishLink)
                .WithMessage(DPCommonMessages.ApprovalItemKindInvalid);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationApprovalDecisionDTO on ApproveItem: the item, and the optional note fits its column.
    /// </summary>
    public class CongregationApprovalDecisionDTOValidator: AbstractValidator<CongregationApprovalDecisionDTO>
    {
        /// <summary>
        /// Declares the rules of the Approve dialog.
        /// </summary>
        public CongregationApprovalDecisionDTOValidator()
        {
            Include(new CongregationApprovalItemDTOValidator());
            RuleFor(input => input.ApprovalNote).MaximumLength(CongregationApprovalLimits.ApprovalNoteMaxLength).WithMessage(DPCommonMessages.ApprovalNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationApprovalDeclineDTO (the Decline dialog): the item, and a note that is not blank and fits its column (the procedure refuses a
    /// blank note again, -2).
    /// </summary>
    public class CongregationApprovalDeclineDTOValidator: AbstractValidator<CongregationApprovalDeclineDTO>
    {
        /// <summary>
        /// Declares the rules of the Decline dialog.
        /// </summary>
        public CongregationApprovalDeclineDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationApprovalDecisionDTOValidator());
            RuleFor(input => input.ApprovalNote).NotEmpty().WithMessage(DPCommonMessages.ApprovalNoteRequired)
                .Must(note => !string.IsNullOrWhiteSpace(note)).WithMessage(DPCommonMessages.ApprovalNoteRequired);
        }
    }
}
