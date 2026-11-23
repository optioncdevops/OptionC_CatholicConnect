namespace CatholicConnect.Congregation.API.Validators.Presence
{
    /// <summary>
    /// FluentValidation validator for PresenceQueryDTO (Presence/GetPresences): the shared paging, search and sort rules and a valid status filter.
    /// </summary>
    public class PresenceQueryDTOValidator: AbstractValidator<PresenceQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PresenceQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Status).Must(status => status is (byte)CongregationPresenceStatus.Active or (byte)CongregationPresenceStatus.Withdrawn).WithMessage(CongregationMessages.PresenceStatusInvalid).When(input => input.Status.HasValue);
        }
    }
}
