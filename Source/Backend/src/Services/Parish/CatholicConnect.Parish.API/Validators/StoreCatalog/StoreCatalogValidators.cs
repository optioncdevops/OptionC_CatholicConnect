namespace CatholicConnect.Parish.API.Validators.StoreCatalog
{
    /// <summary>
    /// FluentValidation validator for StoreCatalogQueryDTO: the shared paging, search and sort rules, the sort whitelist (featured, name, recent, newest, price) and the filters
    /// (a category, an availability 1 to 3).
    /// </summary>
    public class StoreCatalogQueryDTOValidator: AbstractValidator<StoreCatalogQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the catalogue query.
        /// </summary>
        public StoreCatalogQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is StoreLimits.SortByFeatured or StoreLimits.SortByName or StoreLimits.SortByRecent or StoreLimits.SortByNewest or StoreLimits.SortByPrice)
                .WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.StoreCategoryInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.AvailabilityId).InclusiveBetween(StoreLimits.AvailabilityAvailable, StoreLimits.AvailabilityOutOfStock).WithMessage(ParishMessages.StoreAvailabilityInvalid).When(input => input.AvailabilityId is not null);
        }
    }
}
