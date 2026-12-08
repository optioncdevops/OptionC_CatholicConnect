namespace CatholicConnect.JobPortal.API.Validators.Hiring
{
    /// <summary>
    /// FluentValidation validator for MessageQueryDTO (the thread of both sides, D5-8): an application id above 0, the shared paging rules
    /// (PagedQueryDTOValidator) and a page size of at most HiringLimits.PageSizeMax on top. Always newest first.
    /// </summary>
    public class MessageQueryDTOValidator: AbstractValidator<MessageQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the thread query.
        /// </summary>
        public MessageQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
            RuleFor(query => query.ApplicationId).GreaterThan(0).WithMessage(JobPortalMessages.ApplicationIdRequired);
            RuleFor(query => query.PageSize).LessThanOrEqualTo(HiringLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MessageDTO (a message of both sides, D5-8): an application id above 0 and a body of 1 to HiringLimits.MessageMaxLength
    /// characters after trimming, without a control character other than tab, LF and CR. The procedure checks it again with the state and the rate limits.
    /// </summary>
    public class MessageDTOValidator: AbstractValidator<MessageDTO>
    {
        /// <summary>
        /// Declares the rules of the message.
        /// </summary>
        public MessageDTOValidator()
        {
            RuleFor(input => input.ApplicationId).GreaterThan(0).WithMessage(JobPortalMessages.ApplicationIdRequired);
            RuleFor(input => input.Body).Must(body => !string.IsNullOrWhiteSpace(body) && body.Trim().Length <= HiringLimits.MessageMaxLength && body.All(character => !char.IsControl(character) || character is '\t' or '\n' or '\r')).WithMessage(JobPortalMessages.MessageInvalid);
        }
    }
}
