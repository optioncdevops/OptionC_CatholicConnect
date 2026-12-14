namespace CatholicConnect.AIAssistant.API.Validators.AICustomerKey
{
    /// <summary>
    /// FluentValidation validator for AIKeyQueryDTO (the list of all keys): the shared paging rules, positive account and provider filters, a source of 1 or 2, a status of 1 to 3 and a sort
    /// column of the key list.
    /// </summary>
    public class AIKeyQueryDTOValidator: AbstractValidator<AIKeyQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKeyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.AccountId).GreaterThan(0).When(input => input.AccountId.HasValue).WithMessage(AICustomerKeyMessages.FilterInvalid);
            RuleFor(input => input.ProviderId).GreaterThan(0).When(input => input.ProviderId.HasValue).WithMessage(AICustomerKeyMessages.FilterInvalid);
            RuleFor(input => input.Source).Must(source => source is AIKeyStatus.PlatformSource or AIKeyStatus.ClientSource).When(input => input.Source.HasValue).WithMessage(AICustomerKeyMessages.FilterInvalid);
            RuleFor(input => input.Status).Must(status => status is AIKeyStatus.Active or AIKeyStatus.Invalid or AIKeyStatus.Disabled).When(input => input.Status.HasValue).WithMessage(AICustomerKeyMessages.FilterInvalid);
            RuleFor(input => input.SortBy).Must(column => AIKeyStatus.ListSortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKeyStatusDTO (enable or disable a key): a positive key and a status of 1 Active or 3 Disabled only; Invalid (2) is set by a connection test, never by staff.
    /// </summary>
    public class AIKeyStatusDTOValidator: AbstractValidator<AIKeyStatusDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKeyStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AICustomerKeyMessages.KeyIdRequired);
            RuleFor(input => input.Status).Must(status => status is AIKeyStatus.Active or AIKeyStatus.Disabled).WithMessage(AICustomerKeyMessages.StatusInvalid);
        }
    }
}
