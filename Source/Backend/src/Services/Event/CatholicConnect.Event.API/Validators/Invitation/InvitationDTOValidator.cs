namespace CatholicConnect.Event.API.Validators.Invitation
{
    /// <summary>
    /// FluentValidation validator for InvitationDTO: the subject (1 to 150 characters), the message (at most 2000), 1 to 50 recipients, each an e-mail address of at
    /// most 255 characters in the legacy form (InvitationLimits.EmailPattern, no comma) and each listed once (any letter case). Whether a recipient is already
    /// invited to the event is a business rule of the procedure.
    /// </summary>
    public class InvitationDTOValidator: AbstractValidator<InvitationDTO>
    {
        /// <summary>
        /// Declares the rules of the invitation.
        /// </summary>
        public InvitationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Subject).NotEmpty().WithMessage(EventMessages.InvitationSubjectRequired).Must(subject => subject.Trim().Length <= InvitationLimits.SubjectMaxLength).WithMessage(EventMessages.InvitationSubjectTooLong);
            RuleFor(input => input.Message).MaximumLength(InvitationLimits.MessageMaxLength).WithMessage(EventMessages.InvitationMessageTooLong);
            RuleFor(input => input.Recipients).NotEmpty().WithMessage(EventMessages.InvitationRecipientsRequired).Must(recipients => recipients.Count <= InvitationLimits.RecipientsMax).WithMessage(EventMessages.InvitationRecipientsTooMany).Must(recipients => recipients.Select(email => (email ?? string.Empty).Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == recipients.Count).WithMessage(EventMessages.InvitationRecipientDuplicate);
            RuleForEach(input => input.Recipients).NotEmpty().WithMessage(EventMessages.InvitationRecipientInvalid).Must(email => email.Trim().Length <= InvitationLimits.EmailMaxLength).WithMessage(EventMessages.InvitationRecipientInvalid).Matches(InvitationLimits.EmailPattern).WithMessage(EventMessages.InvitationRecipientInvalid);
        }
    }
}
