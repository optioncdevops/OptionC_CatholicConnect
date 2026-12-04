namespace CatholicConnect.ParishAcutis.API.Validators.Organization
{
    /// <summary>
    /// FluentValidation validator for OrganizationPaymentDTO (the Payment Settings tab of Edit Organization): the organisation and MattMoney's organisation id above 0, an
    /// Organization Key of at most 200 and an Application Key of at most 64 characters (an empty key keeps the stored one). Donor's former rules and texts. That MattMoney
    /// accepts the key is checked by the service.
    /// </summary>
    public class OrganizationPaymentDTOValidator: AbstractValidator<OrganizationPaymentDTO>
    {
        /// <summary>
        /// Declares the rules of the Payment Settings tab.
        /// </summary>
        public OrganizationPaymentDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(OrganizationMessages.OrganizationRequired);
            RuleFor(input => input.ProviderOrganizationId).GreaterThan(0).WithMessage(OrganizationMessages.ProviderOrganizationRequired);
            RuleFor(input => input.OrgKey).MaximumLength(OrganizationPaymentLimits.OrgKeyMaxLength).WithMessage(OrganizationMessages.OrgKeyTooLong);
            RuleFor(input => input.AppKey).MaximumLength(OrganizationPaymentLimits.AppKeyMaxLength).WithMessage(OrganizationMessages.AppKeyTooLong);
        }
    }
}
