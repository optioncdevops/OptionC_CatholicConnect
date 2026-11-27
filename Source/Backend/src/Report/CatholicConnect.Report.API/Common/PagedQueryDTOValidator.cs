namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// FluentValidation rules of <see cref="PagedQueryDTO"/>: page number, page size, search text and sort column. A list query
    /// validator includes it with <c>Include(new PagedQueryDTOValidator())</c> and adds the rules of its own filters.
    /// </summary>
    public class PagedQueryDTOValidator: AbstractValidator<PagedQueryDTO>
    {
        /// <summary>
        /// Initializes the rules: the page starts at 1 and ends at the maximum page number (so the OFFSET cannot overflow), the page size is between 1 and the maximum, the search text and the sort column
        /// have a maximum length and the sort column holds only letters, digits and underscores.
        /// </summary>
        public PagedQueryDTOValidator()
        {
            RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(Paging.DefaultPageNumber).WithMessage(ValidationMessages.PageNumberInvalid).LessThanOrEqualTo(Paging.MaxPageNumber).WithMessage(ValidationMessages.PageNumberTooLarge);
            RuleFor(query => query.PageSize).InclusiveBetween(Paging.MinPageSize, Paging.MaxPageSize).WithMessage(ValidationMessages.PageSizeInvalid);
            RuleFor(query => query.Search).MaximumLength(Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.SortBy).MaximumLength(Paging.MaxSortByLength).WithMessage(ValidationMessages.SortByInvalid).Matches(Paging.SortByPattern).WithMessage(ValidationMessages.SortByInvalid).When(query => !string.IsNullOrEmpty(query.SortBy));
        }
    }
}
