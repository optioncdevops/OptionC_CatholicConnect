namespace CatholicConnect.JobPortal.API.Validators.Notice
{
    /// <summary>
    /// FluentValidation validator for NoticeQueryDTO (the Notices page, D5-11): the shared paging rules (PagedQueryDTOValidator) and a page size of at most
    /// HiringLimits.PageSizeMax on top. Always newest first.
    /// </summary>
    public class NoticeQueryDTOValidator: AbstractValidator<NoticeQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the notice query.
        /// </summary>
        public NoticeQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.PageSize).LessThanOrEqualTo(HiringLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
        }
    }
}
