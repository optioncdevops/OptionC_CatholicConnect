namespace CatholicConnect.Donor.API.Validators.EventShare
{
    /// <summary>
    /// FluentValidation validator for EventShareKeyDTO (the group picker): a positive event id. That the caller may share the event is checked by
    /// the procedure.
    /// </summary>
    public class EventShareKeyDTOValidator: AbstractValidator<EventShareKeyDTO>
    {
        /// <summary>
        /// Declares the rule of the group picker.
        /// </summary>
        public EventShareKeyDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ShareLinkDTO: a positive event id and the channel 1 Facebook or 2 Twitter.
    /// </summary>
    public class ShareLinkDTOValidator: AbstractValidator<ShareLinkDTO>
    {
        /// <summary>
        /// Declares the rules of a social share link.
        /// </summary>
        public ShareLinkDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
            RuleFor(input => input.Channel).InclusiveBetween(EventShareLimits.ChannelFacebook, EventShareLimits.ChannelTwitter).WithMessage(DonorMessages.ShareChannelInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ShareEmailDTO, the server's rule set (the legacy took up to 100 characters of comma-separated addresses
    /// checked only in the browser): the event; 1 to 10 distinct addresses (case-insensitive), each a valid address of at most 50 characters;
    /// content of 1 to 100 characters.
    /// </summary>
    public class ShareEmailDTOValidator: AbstractValidator<ShareEmailDTO>
    {
        /// <summary>
        /// Declares the rules of an e-mail share.
        /// </summary>
        public ShareEmailDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
            RuleFor(input => input.Emails).NotNull().WithMessage(DonorMessages.ShareEmailsRange).Must(emails => emails.Count is >= EventShareLimits.EmailsMin and <= EventShareLimits.EmailsMax).WithMessage(DonorMessages.ShareEmailsRange).Must(emails => emails.Select(email => (email ?? string.Empty).Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == emails.Count).WithMessage(DonorMessages.ShareEmailsDuplicate);
            RuleForEach(input => input.Emails).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(DonorMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DonorMessages.EmailTooLong).Matches(AuthenticationLimits.EmailPattern).WithMessage(DonorMessages.EmailInvalid);
            RuleFor(input => input.Content).NotEmpty().WithMessage(DonorMessages.ShareContentRequired).MaximumLength(EventShareLimits.ContentMaxLength).WithMessage(DonorMessages.ShareContentTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ShareGroupsDTO: the event; 1 to 50 distinct positive group ids; a description of at most 500 characters.
    /// That the groups are joined groups of the caller in the event's organisation is checked by the procedure.
    /// </summary>
    public class ShareGroupsDTOValidator: AbstractValidator<ShareGroupsDTO>
    {
        /// <summary>
        /// Declares the rules of a group share.
        /// </summary>
        public ShareGroupsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
            RuleFor(input => input.GroupIds).NotNull().WithMessage(DonorMessages.ShareGroupsRange).Must(groups => groups.Count is >= EventShareLimits.GroupsMin and <= EventShareLimits.GroupsMax).WithMessage(DonorMessages.ShareGroupsRange).Must(groups => groups.Distinct().Count() == groups.Count).WithMessage(DonorMessages.ShareGroupsDuplicate).Must(groups => groups.TrueForAll(id => id > 0)).WithMessage(DonorMessages.ShareGroupsRange);
            RuleFor(input => input.Description).MaximumLength(EventShareLimits.DescriptionMaxLength).WithMessage(DonorMessages.ShareDescriptionTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ShareTokenDTO: a token that is not empty and at most 64 characters, refused with the same text as an unknown
    /// link (no hint about the token's format).
    /// </summary>
    public class ShareTokenDTOValidator: AbstractValidator<ShareTokenDTO>
    {
        /// <summary>
        /// Declares the rule of a resolve or an accept.
        /// </summary>
        public ShareTokenDTOValidator()
        {
            RuleFor(input => input.Token).NotEmpty().WithMessage(DonorMessages.ShareLinkInvalid).MaximumLength(EventShareLimits.TokenMaxLength).WithMessage(DonorMessages.ShareLinkInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for GroupSharedEventQueryDTO (Shared Events): the paging rules and a positive group when given.
    /// </summary>
    public class GroupSharedEventQueryDTOValidator: AbstractValidator<GroupSharedEventQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Shared Events query.
        /// </summary>
        public GroupSharedEventQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.GroupId).GreaterThan(0).WithMessage(DonorMessages.ShareGroupsRange).When(input => input.GroupId.HasValue);
        }
    }
}
