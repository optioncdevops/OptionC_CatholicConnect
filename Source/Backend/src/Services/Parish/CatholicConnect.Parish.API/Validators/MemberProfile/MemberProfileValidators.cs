namespace CatholicConnect.Parish.API.Validators.MemberProfile
{
    /// <summary>
    /// FluentValidation validator for MemberProfileContactDTO (the Edit Contact dialog of My Profile for a member, script 885): the mobile number required with at
    /// least 10 digits and the e-mail optional, with the member form's limits. Whether the member may change the contact is a business rule of the procedure.
    /// </summary>
    public class MemberProfileContactDTOValidator: AbstractValidator<MemberProfileContactDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Contact dialog.
        /// </summary>
        public MemberProfileContactDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(ParishMessages.MobileRequired).MaximumLength(MemberLimits.PhoneMaxLength).WithMessage(ParishMessages.MobileInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.MobileInvalid);
            RuleFor(input => input.Email).MaximumLength(MemberLimits.EmailMaxLength).WithMessage(ParishMessages.ParishEmailInvalid).EmailAddress().WithMessage(ParishMessages.ParishEmailInvalid).When(input => !string.IsNullOrEmpty(input.Email));
        }
    }
}
