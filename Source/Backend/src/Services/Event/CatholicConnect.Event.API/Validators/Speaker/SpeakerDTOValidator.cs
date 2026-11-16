namespace CatholicConnect.Event.API.Validators.Speaker
{
    /// <summary>
    /// FluentValidation validator for SpeakerDTO (add and update): a typed speaker (no user) needs a first name, a last name (letters, spaces, apostrophes, hyphens
    /// and periods, at most 100 each) and an e-mail address (at most 255); an existing-user speaker needs a positive user id and its typed names and e-mail are not
    /// checked (the procedure copies the user's). The optional texts are checked against their column sizes in both cases. Whether the e-mail or the user is free and
    /// whether the user is an active user of the parish are business rules of the procedure.
    /// </summary>
    public class SpeakerDTOValidator: AbstractValidator<SpeakerDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public SpeakerDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.UserId).GreaterThan(0).WithMessage(EventMessages.SpeakerUserInvalid).When(input => input.UserId is not null);
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(EventMessages.SpeakerFirstNameRequired).Must(name => name.Trim().Length <= SpeakerLimits.NameMaxLength).WithMessage(EventMessages.SpeakerFirstNameTooLong).Matches(SpeakerLimits.NamePattern).WithMessage(EventMessages.SpeakerNameInvalid).When(input => input.UserId is null);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(EventMessages.SpeakerLastNameRequired).Must(name => name.Trim().Length <= SpeakerLimits.NameMaxLength).WithMessage(EventMessages.SpeakerLastNameTooLong).Matches(SpeakerLimits.NamePattern).WithMessage(EventMessages.SpeakerNameInvalid).When(input => input.UserId is null);
            RuleFor(input => input.Email).NotEmpty().WithMessage(EventMessages.EmailRequired).Must(email => email.Trim().Length <= SpeakerLimits.EmailMaxLength).WithMessage(EventMessages.SpeakerEmailTooLong).EmailAddress().WithMessage(EventMessages.EmailInvalid).When(input => input.UserId is null);
            RuleFor(input => input.JobTitle).MaximumLength(SpeakerLimits.JobTitleMaxLength).WithMessage(EventMessages.SpeakerJobTitleTooLong);
            RuleFor(input => input.Organization).MaximumLength(SpeakerLimits.OrganizationMaxLength).WithMessage(EventMessages.SpeakerOrganizationTooLong);
            RuleFor(input => input.Profile).MaximumLength(SpeakerLimits.ProfileMaxLength).WithMessage(EventMessages.SpeakerProfileTooLong);
        }
    }
}
