namespace CatholicConnect.Donor.API.Validators.Membership
{
    /// <summary>
    /// FluentValidation validator for MembershipQueryDTO (the organisation view): the shared paging, search and sort rules and a list that is
    /// Referred or Invited (any case).
    /// </summary>
    public class MembershipQueryDTOValidator: AbstractValidator<MembershipQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the organisation view query.
        /// </summary>
        public MembershipQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Status).Must(status => string.Equals(status, MembershipLimits.Referred, StringComparison.OrdinalIgnoreCase) || string.Equals(status, MembershipLimits.Invited, StringComparison.OrdinalIgnoreCase)).WithMessage(DonorMessages.MembershipStatusInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MembershipRespondDTO (Join / Reject of an organisation invitation): an invitation id greater than zero.
    /// </summary>
    public class MembershipRespondDTOValidator: AbstractValidator<MembershipRespondDTO>
    {
        /// <summary>
        /// Declares the rule of the answer to an organisation invitation.
        /// </summary>
        public MembershipRespondDTOValidator()
        {
            RuleFor(input => input.MembershipId).GreaterThan(0).WithMessage(DonorMessages.InvitationRequired);
        }
    }
}
