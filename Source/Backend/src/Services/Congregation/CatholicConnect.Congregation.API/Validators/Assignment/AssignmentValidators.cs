namespace CatholicConnect.Congregation.API.Validators.Assignment
{
    /// <summary>
    /// FluentValidation validator for AssignmentQueryDTO (Assignment/GetAssignments): the paging rules, positive presence and member when given, a kind 1, 2, 4, 5 or 6 (3 is retired), a status
    /// 1 to 4 and an approval 1 to 3.
    /// </summary>
    public class AssignmentQueryDTOValidator: AbstractValidator<AssignmentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the assignment list query.
        /// </summary>
        public AssignmentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired).When(input => input.MemberId.HasValue);
            RuleFor(input => input.AssignmentKind).Must(kind => kind is >= (byte)CongregationAssignmentKind.Residence and <= (byte)CongregationAssignmentKind.OtherExternal and not (byte)CongregationAssignmentKind.RetiredParishInstitution).WithMessage(DPCommonMessages.AssignmentKindInvalid).When(input => input.AssignmentKind.HasValue);
            RuleFor(input => input.Status).Must(status => status is >= (byte)CongregationAssignmentStatus.Current and <= (byte)CongregationAssignmentStatus.Ended).WithMessage(DPCommonMessages.StatusFilterInvalid).When(input => input.Status.HasValue);
            RuleFor(input => input.ApprovalStatus).Must(status => status is >= (byte)CongregationApprovalStatus.Pending and <= (byte)CongregationApprovalStatus.Declined).WithMessage(CongregationMessages.ApprovalStatusInvalid).When(input => input.ApprovalStatus.HasValue);
        }
    }
}
