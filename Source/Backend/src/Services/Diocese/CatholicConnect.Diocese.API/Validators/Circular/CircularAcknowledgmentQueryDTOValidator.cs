namespace CatholicConnect.Diocese.API.Validators.Circular
{
    /// <summary>
    /// FluentValidation validator for CircularAcknowledgmentQueryDTO (the acknowledgment report of a diocese circular): the shared paging, search and sort rules, the sort
    /// whitelist (parishName, acknowledgedAt), the circular above 0 and the status 1 Acknowledged, 2 Pending or 3 Overdue. Whether the circular is a diocese circular of the
    /// caller requiring acknowledgment is a business rule of the procedure.
    /// </summary>
    public class CircularAcknowledgmentQueryDTOValidator: AbstractValidator<CircularAcknowledgmentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the report query.
        /// </summary>
        public CircularAcknowledgmentQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is CircularLimits.SortByParishName or CircularLimits.SortByAcknowledgedAt).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.CircularId).GreaterThan(0).WithMessage(DPCommonMessages.CircularInvalid);
            RuleFor(input => input.Status).InclusiveBetween(CircularLimits.AcknowledgmentAcknowledged, CircularLimits.AcknowledgmentOverdue).WithMessage(DPCommonMessages.NewsFilterInvalid).When(input => input.Status is not null);
        }
    }
}