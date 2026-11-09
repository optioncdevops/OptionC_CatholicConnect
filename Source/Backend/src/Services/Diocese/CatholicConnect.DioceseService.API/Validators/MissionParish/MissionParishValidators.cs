namespace CatholicConnect.Diocese.API.Validators.MissionParish
{
    /// <summary>
    /// FluentValidation validator for MissionParishDTO (add): the place rules shared with parishes, the parish it belongs to and the code length.
    /// </summary>
    public class MissionParishDTOValidator: AbstractValidator<MissionParishDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public MissionParishDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ParishPlaceBaseDTOValidator());
            RuleFor(input => input.MainParishId).GreaterThan(0).WithMessage(DioceseMessages.MainParishRequired);
            RuleFor(input => input.Code).MaximumLength(ParishLimits.CodeMaxLength).WithMessage(DioceseMessages.CodeTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MissionParishUpdateDTO (update): the place rules, the parish it belongs to and the identifier.
    /// </summary>
    public class MissionParishUpdateDTOValidator: AbstractValidator<MissionParishUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public MissionParishUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ParishPlaceBaseDTOValidator());
            RuleFor(input => input.MainParishId).GreaterThan(0).WithMessage(DioceseMessages.MainParishRequired);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.MissionParishIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for MissionParishQueryDTO: the shared paging, search and sort rules and a valid parish filter.
    /// </summary>
    public class MissionParishQueryDTOValidator: AbstractValidator<MissionParishQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public MissionParishQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.MainParishId).GreaterThan(0).WithMessage(DioceseMessages.MainParishRequired).When(input => input.MainParishId.HasValue);
        }
    }
}
