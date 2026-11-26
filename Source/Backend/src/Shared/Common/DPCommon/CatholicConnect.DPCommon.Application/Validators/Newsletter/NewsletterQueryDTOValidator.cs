using CatholicConnect.Core;

namespace CatholicConnect.DPCommon.Application.Validators.Newsletter
{
    /// <summary>
    /// FluentValidation validator for NewsletterQueryDTO (the newsletter list): the shared paging, search and sort rules, the sort whitelist (issueDate, title, status, publishAt)
    /// and the ranges of the filters (a publication above 0, the status 1 to 3, the year 1900 to 2999, the source 0 to 2). The form validators of the newsletters are shared with
    /// the Diocese portal and live in DPCommon.Application.
    /// </summary>
    public class NewsletterQueryDTOValidator: AbstractValidator<NewsletterQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public NewsletterQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is NewsletterLimits.SortByIssueDate or NewsLimits.SortByTitle or NewsLimits.SortByPublishAt or NewsLimits.SortByStatus).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.PublicationId).GreaterThan(0).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.PublicationId is not null);
            RuleFor(input => input.Status).InclusiveBetween(NewsLimits.StatusDraft, NewsLimits.StatusArchived).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.Status is not null);
            RuleFor(input => input.Year).InclusiveBetween(NewsletterLimits.MinYear, NewsletterLimits.MaxYear).WithMessage(DPCommonMessages.NewsletterYearInvalid).When(input => input.Year is not null);
            RuleFor(input => input.Source).InclusiveBetween(NewsLimits.SourceAll, NewsLimits.SourceDiocese).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.Source is not null);
        }
    }
}
