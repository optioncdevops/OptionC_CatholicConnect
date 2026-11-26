namespace CatholicConnect.Parish.API.Validators.StoreCategory
{
    /// <summary>
    /// FluentValidation validator for StoreCategoryBaseDTO: the name required and within its column, the description within its column and the display order 1 to 999
    /// when given. Whether the name is free in the parish is a rule of the procedure.
    /// </summary>
    public class StoreCategoryBaseDTOValidator: AbstractValidator<StoreCategoryBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the category forms.
        /// </summary>
        public StoreCategoryBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.StoreCategoryNameRequired).MaximumLength(StoreLimits.CategoryNameMaxLength).WithMessage(ParishMessages.StoreCategoryNameTooLong);
            RuleFor(input => input.Description).MaximumLength(StoreLimits.CategoryDescriptionMaxLength).WithMessage(ParishMessages.StoreCategoryDescriptionTooLong);
            RuleFor(input => input.DisplayOrder).InclusiveBetween((short)1, StoreLimits.DisplayOrderMax).WithMessage(ParishMessages.StoreDisplayOrderInvalid).When(input => input.DisplayOrder is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreCategoryDTO (add): the shared rules.
    /// </summary>
    public class StoreCategoryDTOValidator: AbstractValidator<StoreCategoryDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public StoreCategoryDTOValidator()
        {
            Include(new StoreCategoryBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreCategoryUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class StoreCategoryUpdateDTOValidator: AbstractValidator<StoreCategoryUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public StoreCategoryUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid);
            Include(new StoreCategoryBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StoreCategoryQueryDTO: the shared paging, search and sort rules and the sort whitelist (name, order).
    /// </summary>
    public class StoreCategoryQueryDTOValidator: AbstractValidator<StoreCategoryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public StoreCategoryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByName or StoreLimits.SortByOrder).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
