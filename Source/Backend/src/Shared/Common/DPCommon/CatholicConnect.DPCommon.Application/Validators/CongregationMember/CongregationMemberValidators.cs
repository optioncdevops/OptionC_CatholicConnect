namespace CatholicConnect.DPCommon.Application.Validators.CongregationMember
{
    /// <summary>
    /// FluentValidation rules of the member fields shared by the add and the edit validator: the dates are not in the future and are in order (entry, first profession,
    /// perpetual profession), the status is 1 to 7 and the notes fit their column. The order of the dates is checked again by the procedure (-7).
    /// </summary>
    public class CongregationMemberFieldsDTOValidator: AbstractValidator<CongregationMemberFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the member fields.
        /// </summary>
        public CongregationMemberFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EntryDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.EntryDateInFuture).When(input => input.EntryDate.HasValue);
            RuleFor(input => input.FirstProfessionDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.FirstProfessionInFuture).When(input => input.FirstProfessionDate.HasValue);
            RuleFor(input => input.PerpetualProfessionDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.PerpetualProfessionInFuture).When(input => input.PerpetualProfessionDate.HasValue);
            RuleFor(input => input.StatusDate).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.StatusDateInFuture).When(input => input.StatusDate.HasValue);
            RuleFor(input => input.FirstProfessionDate).GreaterThanOrEqualTo(input => input.EntryDate).WithMessage(DPCommonMessages.FirstProfessionBeforeEntry).When(input => input.FirstProfessionDate.HasValue && input.EntryDate.HasValue);
            RuleFor(input => input.PerpetualProfessionDate).GreaterThanOrEqualTo(input => input.FirstProfessionDate).WithMessage(DPCommonMessages.PerpetualProfessionBeforeFirst).When(input => input.PerpetualProfessionDate.HasValue && input.FirstProfessionDate.HasValue);
            RuleFor(input => input.PerpetualProfessionDate).GreaterThanOrEqualTo(input => input.EntryDate).WithMessage(DPCommonMessages.PerpetualProfessionBeforeEntry).When(input => input.PerpetualProfessionDate.HasValue && input.EntryDate.HasValue);
            RuleFor(input => input.MemberStatus).Must(status => status is >= (byte)CongregationMemberStatus.Active and <= (byte)CongregationMemberStatus.Deceased).WithMessage(DPCommonMessages.MemberStatusInvalid);
            RuleFor(input => input.Notes).MaximumLength(CongregationLimits.MemberNotesMaxLength).WithMessage(DPCommonMessages.MemberNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationMemberDTO (the Add Member dialog): a presence is given, exactly one of a religious person and a pastor is given as a valid
    /// identifier, and the shared member fields. Whether the person is of the diocese and of the menu's type, and not yet a member, are rules of the procedure (-5, -6, -99).
    /// </summary>
    public class CongregationMemberDTOValidator: AbstractValidator<CongregationMemberDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Member dialog.
        /// </summary>
        public CongregationMemberDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(DPCommonMessages.CongregationRequired);
            RuleFor(input => input).Must(input => input.ReligiousPersonId.HasValue != input.UserId.HasValue).WithName(nameof(CongregationMemberDTO.ReligiousPersonId)).WithMessage(DPCommonMessages.MemberPersonRequired);
            RuleFor(input => input.ReligiousPersonId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.ReligiousPersonId.HasValue);
            RuleFor(input => input.UserId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.UserId.HasValue);
            Include(new CongregationMemberFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationMemberUpdateDTO (the Details tab of the Member Details page): a member is given, and the shared member fields.
    /// </summary>
    public class CongregationMemberUpdateDTOValidator: AbstractValidator<CongregationMemberUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the member edit.
        /// </summary>
        public CongregationMemberUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            Include(new CongregationMemberFieldsDTOValidator());
        }
    }
}
