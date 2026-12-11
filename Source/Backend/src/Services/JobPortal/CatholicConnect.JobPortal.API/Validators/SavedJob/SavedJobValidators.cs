namespace CatholicConnect.JobPortal.API.Validators.SavedJob
{
    /// <summary>
    /// FluentValidation validator for SeekerPageQueryDTO (Saved Jobs, Recently Viewed): the shared paging, search and sort rules (PagedQueryDTOValidator) and a
    /// page size of at most JobSearchLimits.PageSizeMax on top. Always newest first (no search, no sort).
    /// </summary>
    public class SeekerPageQueryDTOValidator: AbstractValidator<SeekerPageQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the page.
        /// </summary>
        public SeekerPageQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.PageSize).LessThanOrEqualTo(JobSearchLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
        }
    }
}
