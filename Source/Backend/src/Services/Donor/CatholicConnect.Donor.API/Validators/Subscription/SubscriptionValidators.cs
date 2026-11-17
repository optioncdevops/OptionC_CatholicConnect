namespace CatholicConnect.Donor.API.Validators.Subscription
{
    /// <summary>
    /// FluentValidation validator for OrganizationSubscriptionDTO: an organisation id greater than zero.
    /// </summary>
    public class OrganizationSubscriptionDTOValidator: AbstractValidator<OrganizationSubscriptionDTO>
    {
        /// <summary>
        /// Declares the rule of an organisation subscription change.
        /// </summary>
        public OrganizationSubscriptionDTOValidator()
        {
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for GroupSubscriptionDTO: a group id greater than zero.
    /// </summary>
    public class GroupSubscriptionDTOValidator: AbstractValidator<GroupSubscriptionDTO>
    {
        /// <summary>
        /// Declares the rule of a group subscription change.
        /// </summary>
        public GroupSubscriptionDTOValidator()
        {
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.GroupRequired);
        }
    }
}
