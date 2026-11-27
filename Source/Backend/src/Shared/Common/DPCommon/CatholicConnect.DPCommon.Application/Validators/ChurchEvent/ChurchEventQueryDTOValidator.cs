using CatholicConnect.Core;

namespace CatholicConnect.DPCommon.Application.Validators.ChurchEvent
{
    /// <summary>
    /// FluentValidation validator for ChurchEventQueryDTO (the event list): the shared paging, search and sort rules, the sort whitelist (startDate, title, status, publishAt)
    /// and the ranges of the filters (a category above 0, the status 1 to 3, the source 0 to 2, the time filter 0 to 2). The form validators of the events are shared with
    /// the Parish portal and live in DPCommon.Application.
    /// </summary>
    public class ChurchEventQueryDTOValidator: AbstractValidator<ChurchEventQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ChurchEventQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is ChurchEventLimits.SortByStartDate or NewsLimits.SortByTitle or NewsLimits.SortByPublishAt or NewsLimits.SortByStatus).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.CategoryId is not null);
            RuleFor(input => input.Status).InclusiveBetween(NewsLimits.StatusDraft, NewsLimits.StatusArchived).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.Status is not null);
            RuleFor(input => input.Source).InclusiveBetween(NewsLimits.SourceAll, NewsLimits.SourceDiocese).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.Source is not null);
            RuleFor(input => input.When).InclusiveBetween(ChurchEventLimits.WhenAll, ChurchEventLimits.WhenPast).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.When is not null);
        }
    }
}
