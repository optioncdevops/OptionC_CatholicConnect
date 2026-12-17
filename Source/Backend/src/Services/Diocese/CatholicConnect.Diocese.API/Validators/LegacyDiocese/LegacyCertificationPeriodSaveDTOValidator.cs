namespace CatholicConnect.Diocese.API.Validators.LegacyDiocese
{
    /// <summary>
    /// FluentValidation validator for LegacyCertificationPeriodSaveDTO (the body of the legacy CertificationPeriods/UpdateCertificationPeriodsList) in
    /// the Diocese microservice: a user id above zero; a period id of zero (add) or more; start and end years whole numbers from
    /// LegacyDioceseWriteLimits.CertificationYearMin to CertificationYearMax, the start not after the end (the legacy API checks none of these).
    /// </summary>
    public class LegacyCertificationPeriodSaveDTOValidator: AbstractValidator<LegacyCertificationPeriodSaveDTO>
    {
        /// <summary>
        /// Initializes the rules of the certification period body.
        /// </summary>
        public LegacyCertificationPeriodSaveDTOValidator()
        {
            RuleFor(input => input.CertificationPageUserID).GreaterThan(0).WithMessage(LegacyDioceseMessages.CertificationUserRequired);
            RuleFor(input => input.CertificationPageID).GreaterThanOrEqualTo(0).WithMessage(LegacyDioceseMessages.CertificationPeriodInvalid);
            RuleFor(input => input.StartYear).Must(year => ConversionHelper.TryToWholeNumber(year, out long value) && value is >= LegacyDioceseWriteLimits.CertificationYearMin and <= LegacyDioceseWriteLimits.CertificationYearMax).WithMessage(LegacyDioceseMessages.CertificationStartYearInvalid);
            RuleFor(input => input.EndYear).Cascade(CascadeMode.Stop).Must(year => ConversionHelper.TryToWholeNumber(year, out long value) && value is >= LegacyDioceseWriteLimits.CertificationYearMin and <= LegacyDioceseWriteLimits.CertificationYearMax).WithMessage(LegacyDioceseMessages.CertificationEndYearInvalid)
                .Must((input, year) => !ConversionHelper.TryToWholeNumber(input.StartYear, out long start) || start <= ConversionHelper.ToInt64(year)).WithMessage(LegacyDioceseMessages.CertificationRangeInvalid);
        }
    }
}
