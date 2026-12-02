namespace CatholicConnect.Donor.API.Validators.Category
{
    /// <summary>
    /// FluentValidation validator for CategoryCreateDTO and the base of the rename: the name is required and at most 100 characters once trimmed.
    /// Spaces, digits and symbols are allowed (the legacy letters-only filter was browser-only and never held on the data, PHASE.md 1.1).
    /// </summary>
    public class CategoryCreateDTOValidator: AbstractValidator<CategoryCreateDTO>
    {
        /// <summary>
        /// Declares the rules of a category create.
        /// </summary>
        public CategoryCreateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CategoryName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DonorMessages.CategoryNameRequired).Must(name => name.Trim().Length <= CategoryLimits.NameMaxLength).WithMessage(DonorMessages.CategoryNameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CategoryUpdateDTO (Edit Category): the category id and the name rules.
    /// </summary>
    public class CategoryUpdateDTOValidator: AbstractValidator<CategoryUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of a category rename.
        /// </summary>
        public CategoryUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DonorMessages.CategoryRequired);
            Include(new CategoryCreateDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CategoryStatusDTO (Activate / Deactivate): the category id.
    /// </summary>
    public class CategoryStatusDTOValidator: AbstractValidator<CategoryStatusDTO>
    {
        /// <summary>
        /// Declares the rules of a category status change.
        /// </summary>
        public CategoryStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DonorMessages.CategoryRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CategoryQueryDTO (the category list): the paging rules.
    /// </summary>
    public class CategoryQueryDTOValidator: AbstractValidator<CategoryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the category list query.
        /// </summary>
        public CategoryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
