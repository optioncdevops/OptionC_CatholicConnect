namespace CatholicConnect.Congregation.API.Validators.Absence
{
    /// <summary>
    /// FluentValidation validator for AbsenceQueryDTO (Absence/GetAbsences): the paging rules, positive presence and member when given, a status 1 to 4.
    /// </summary>
    public class AbsenceQueryDTOValidator: AbstractValidator<AbsenceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the absence list query.
        /// </summary>
        public AbsenceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.MemberId).GreaterThan(0).WithMessage(DPCommonMessages.MemberRequired).When(input => input.MemberId.HasValue);
            RuleFor(input => input.Status).Must(status => status is >= (byte)CongregationAbsenceStatus.Planned and <= (byte)CongregationAbsenceStatus.Returned).WithMessage(DPCommonMessages.StatusFilterInvalid).When(input => input.Status.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for AbsenceOptionQueryDTO (Absence/GetAbsenceOptions): a positive presence when given.
    /// </summary>
    public class AbsenceOptionQueryDTOValidator: AbstractValidator<AbsenceOptionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the absence options query.
        /// </summary>
        public AbsenceOptionQueryDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
        }
    }
}
