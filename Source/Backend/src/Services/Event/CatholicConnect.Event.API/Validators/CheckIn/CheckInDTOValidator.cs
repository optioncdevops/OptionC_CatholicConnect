namespace CatholicConnect.Event.API.Validators.CheckIn
{
    /// <summary>
    /// FluentValidation validator for CheckInDTO (the scan box, decision P6-6): the attendee code, after trimming, is 1 to 12 letters or digits in any letter case.
    /// Whether the code is one of the event is the procedure's rule.
    /// </summary>
    public partial class CheckInDTOValidator: AbstractValidator<CheckInDTO>
    {
        /// <summary>
        /// Declares the rules of the scan box.
        /// </summary>
        public CheckInDTOValidator()
        {
            RuleFor(input => input.AttendeeCode).Cascade(CascadeMode.Stop).Must(code => code.Trim().Length > 0).WithMessage(EventMessages.AttendeeCodeRequired).Must(code => CodeFormat.IsMatch(code.Trim())).WithMessage(EventMessages.AttendeeCodeInvalid);
        }

        /// <summary>
        /// Gets the compiled pattern of an attendee code (AttendeeLimits.CodePattern).
        /// </summary>
        [System.Text.RegularExpressions.GeneratedRegex(AttendeeLimits.CodePattern)]
        private static partial System.Text.RegularExpressions.Regex CodeFormat { get; }
    }
}
