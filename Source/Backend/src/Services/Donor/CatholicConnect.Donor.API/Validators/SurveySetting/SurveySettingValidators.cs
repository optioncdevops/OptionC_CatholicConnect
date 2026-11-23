namespace CatholicConnect.Donor.API.Validators.SurveySetting
{
    /// <summary>
    /// FluentValidation validator for SurveySettingDTO: exactly one of the two kinds is enabled (legacy "enable any one.", checked only in the
    /// browser, defect 15).
    /// </summary>
    public class SurveySettingDTOValidator: AbstractValidator<SurveySettingDTO>
    {
        /// <summary>
        /// Declares the rule of the Survey Settings save.
        /// </summary>
        public SurveySettingDTOValidator()
        {
            RuleFor(input => input).Must(input => input.IsDefaultEnabled != input.IsEventEnabled).WithName(nameof(SurveySettingDTO.IsDefaultEnabled)).WithMessage(DonorMessages.SurveySettingExactlyOne);
        }
    }
}
