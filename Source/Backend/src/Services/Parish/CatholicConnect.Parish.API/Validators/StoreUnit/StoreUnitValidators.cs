namespace CatholicConnect.Parish.API.Validators.StoreUnit
{
    /// <summary>
    /// FluentValidation rules shared by the add and the update of a Virtual Store unit.
    /// </summary>
    public class StoreUnitBaseDTOValidator: AbstractValidator<StoreUnitBaseDTO>
    {
        /// <summary>Creates the rules: the name is required and at most StoreLimits.UnitNameMaxLength characters.</summary>
        public StoreUnitBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.StoreUnitNameRequired).MaximumLength(StoreLimits.UnitNameMaxLength).WithMessage(ParishMessages.StoreUnitNameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator of the add form of a unit.
    /// </summary>
    public class StoreUnitDTOValidator: AbstractValidator<StoreUnitDTO>
    {
        /// <summary>Creates the rules: those of the base form.</summary>
        public StoreUnitDTOValidator()
        {
            Include(new StoreUnitBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator of the edit form of a unit.
    /// </summary>
    public class StoreUnitUpdateDTOValidator: AbstractValidator<StoreUnitUpdateDTO>
    {
        /// <summary>Creates the rules: the identifier is positive, then those of the base form.</summary>
        public StoreUnitUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.StoreUnitInvalid);
            Include(new StoreUnitBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator of the unit list query: the paging rules and the sort keys name, items and status.
    /// </summary>
    public class StoreUnitQueryDTOValidator: AbstractValidator<StoreUnitQueryDTO>
    {
        /// <summary>Creates the rules: the paging rules, then the sort key must be name, items or status when given.</summary>
        public StoreUnitQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByName or StoreLimits.SortByItems or StoreLimits.SortByStatus).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
