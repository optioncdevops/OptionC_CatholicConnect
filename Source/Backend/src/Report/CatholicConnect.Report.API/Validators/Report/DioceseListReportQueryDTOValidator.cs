namespace CatholicConnect.Report.API.Validators.Report
{
    /// <summary>
    /// FluentValidation validator for DioceseListReportQueryDTO: the search and sort rules of the server lists (PagedQueryDTOValidator), without
    /// paging. The report storage runs it on the filters of the viewer's report URL before the service is called.
    /// </summary>
    public class DioceseListReportQueryDTOValidator: AbstractValidator<DioceseListReportQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the report filters.
        /// </summary>
        public DioceseListReportQueryDTOValidator()
        {
            RuleFor(query => query.Search).MaximumLength(Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.SortBy).MaximumLength(Paging.MaxSortByLength).WithMessage(ValidationMessages.SortByInvalid).Matches(Paging.SortByPattern).WithMessage(ValidationMessages.SortByInvalid).When(query => !string.IsNullOrEmpty(query.SortBy));
        }
    }
}
