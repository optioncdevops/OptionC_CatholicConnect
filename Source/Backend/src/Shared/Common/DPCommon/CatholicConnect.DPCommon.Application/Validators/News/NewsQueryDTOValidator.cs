using CatholicConnect.Core;

namespace CatholicConnect.DPCommon.Application.Validators.News
{
    /// <summary>
    /// FluentValidation validator for NewsQueryDTO (the news list): the shared paging, search and sort rules, the sort whitelist (newsDate, title, publishAt, status) and the
    /// ranges of the filters (a category above 0, the status 1 to 3, the type 1 to 3, the source 0 to 2). The form validators of the news are shared with the
    /// Diocese portal and live in DPCommon.Application.
    /// </summary>
    public class NewsQueryDTOValidator: AbstractValidator<NewsQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public NewsQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is NewsLimits.SortByNewsDate or NewsLimits.SortByTitle or NewsLimits.SortByPublishAt or NewsLimits.SortByStatus).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.Status).InclusiveBetween(NewsLimits.StatusDraft, NewsLimits.StatusArchived).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.Status is not null);
            RuleFor(input => input.NewsType).InclusiveBetween(NewsLimits.NewsTypeVatican, NewsLimits.NewsTypeParish).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.NewsType is not null);
            RuleFor(input => input.Source).InclusiveBetween(NewsLimits.SourceAll, NewsLimits.SourceDiocese).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.Source is not null);
        }
    }
}