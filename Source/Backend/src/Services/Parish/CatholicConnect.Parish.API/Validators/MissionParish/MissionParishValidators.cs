namespace CatholicConnect.Parish.API.Validators.MissionParish
{
    /// <summary>
    /// FluentValidation validator for MissionParishDTO (add): the place rules shared with the parish profile and the code length (whether a code is
    /// required depends on the diocese setting, which the procedure decides).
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
            RuleFor(input => input.Code).MaximumLength(ParishPlaceLimits.CodeMaxLength).WithMessage(ParishMessages.ParishCodeTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MissionParishUpdateDTO (update): the place rules and the identifier.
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
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MissionParishIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for MissionParishQueryDTO: the shared paging, search and sort rules.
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
        }
    }
}
