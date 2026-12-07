using CatholicConnect.Core;

namespace CatholicConnect.DPCommon.Application.Validators.Circular
{
    /// <summary>
    /// FluentValidation validator for CircularQueryDTO (the circular list): the shared paging, search and sort rules, the sort whitelist (issueDate, number, title, status,
    /// publishAt, category, issuedBy) and the ranges of the filters (a category, an issuer and a language above 0, the status 1 to 3, the year 1900 to 2999, the source 0 to 2). The form validators
    /// of the circulars are shared by the Parish and Diocese portals (this validator is shared as well and lives here).
    /// </summary>
    public class CircularQueryDTOValidator: AbstractValidator<CircularQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CircularQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is NewsletterLimits.SortByIssueDate or CircularLimits.SortByNumber or NewsLimits.SortByTitle or NewsLimits.SortByPublishAt or NewsLimits.SortByStatus or CircularLimits.SortByCategory or CircularLimits.SortByIssuedBy).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.IssuedById).GreaterThan(0).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.IssuedById is not null);
            RuleFor(input => input.LanguageId).GreaterThan(0).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.LanguageId is not null);
            RuleFor(input => input.Status).InclusiveBetween(CircularLimits.StatusDraft, CircularLimits.StatusWithdrawn).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.Status is not null);
            RuleFor(input => input.Year).InclusiveBetween(NewsletterLimits.MinYear, NewsletterLimits.MaxYear).WithMessage(DPCommonMessages.NewsletterYearInvalid).When(input => input.Year is not null);
            RuleFor(input => input.Source).InclusiveBetween(NewsLimits.SourceAll, NewsLimits.SourceDiocese).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.Source is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for CircularSupersedeQueryDTO (the supersede options): the search is at most the shared search length and the circular being edited, when
    /// given, is above 0.
    /// </summary>
    public class CircularSupersedeQueryDTOValidator: AbstractValidator<CircularSupersedeQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the supersede options query.
        /// </summary>
        public CircularSupersedeQueryDTOValidator()
        {
            RuleFor(input => input.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(input => input.ExcludeId).GreaterThan(0).WithMessage(DPCommonMessages.CircularInvalid).When(input => input.ExcludeId is not null);
        }
    }
}