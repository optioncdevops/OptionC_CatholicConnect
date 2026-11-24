namespace CatholicConnect.Congregation.API.Validators.Work
{
    /// <summary>
    /// FluentValidation validator for WorkQueryDTO (Work/GetWorks): the paging rules, positive presence and work type when given.
    /// </summary>
    public class WorkQueryDTOValidator: AbstractValidator<WorkQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the work list query.
        /// </summary>
        public WorkQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.WorkTypeId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.WorkTypeId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for WorkOptionQueryDTO (Work/GetWorkOptions): a positive presence when given and a search text that fits the procedure parameter.
    /// </summary>
    public class WorkOptionQueryDTOValidator: AbstractValidator<WorkOptionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the work options query.
        /// </summary>
        public WorkOptionQueryDTOValidator()
        {
            RuleFor(input => input.PresenceId).GreaterThan(0).WithMessage(CongregationMessages.PresenceInvalid).When(input => input.PresenceId.HasValue);
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
        }
    }
}
