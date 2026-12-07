namespace CatholicConnect.Seminary.API.Validators.SeminaryProfile
{
    /// <summary>
    /// FluentValidation validator for SeminaryProfileDTO (Administration > Seminary Profile): the name, type, stages, city, country and e-mail are required; the stages fit the type; the
    /// texts fit their columns; the start month is 1 to 12 and the academic year reads like 2026-2027. Whether the name is free is a rule of the procedure.
    /// </summary>
    public class SeminaryProfileDTOValidator: AbstractValidator<SeminaryProfileDTO>
    {
        /// <summary>
        /// Declares the rules of the Seminary Profile form.
        /// </summary>
        public SeminaryProfileDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(SeminaryMessages.NameRequired).MaximumLength(SetupLimits.SeminaryNameMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.Abbreviation).MaximumLength(SetupLimits.AbbreviationMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.SeminaryType).InclusiveBetween(SetupLimits.TypeMinor, SetupLimits.TypeReligious).WithMessage(SeminaryMessages.SeminaryTypeRequired);
            RuleFor(input => input.StageIds).NotEmpty().WithMessage(SeminaryMessages.StagesRequired);
            RuleFor(input => input.StageIds).Must(stages => stages.TrueForAll(stage => stage == SetupLimits.StageMinorPathway)).WithMessage(SeminaryMessages.StagesInvalid).When(input => input.SeminaryType == SetupLimits.TypeMinor && input.StageIds.Count > 0);
            RuleFor(input => input.StageIds).Must(stages => stages.TrueForAll(stage => stage is >= SetupLimits.StageFirstPpf and <= SetupLimits.StageLastPpf)).WithMessage(SeminaryMessages.StagesInvalid).When(input => input.SeminaryType != SetupLimits.TypeMinor && input.StageIds.Count > 0);
            RuleFor(input => input.EstablishedOn).LessThanOrEqualTo(_ => DateTime.UtcNow.Date.AddDays(1)).WithMessage(SeminaryMessages.EstablishedInFuture).When(input => input.EstablishedOn.HasValue);
            RuleFor(input => input.AddressLine1).MaximumLength(SetupLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(SetupLimits.AddressMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.City).Must(city => !string.IsNullOrWhiteSpace(city)).WithMessage(SeminaryMessages.CityRequired).MaximumLength(SetupLimits.CityMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.County).MaximumLength(SetupLimits.CityMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(SeminaryMessages.RecordRequired).When(input => input.StateId.HasValue);
            RuleFor(input => input.ZipCode).MaximumLength(SetupLimits.ZipMaxLength).WithMessage(SeminaryMessages.FieldTooLong);
            RuleFor(input => input.ZipCode).Matches(SetupLimits.UnitedStatesZipPattern).WithMessage(SeminaryMessages.ZipInvalidUnitedStates).When(input => input.CountryId == SetupLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(SeminaryMessages.CountryRequired);
            RuleFor(input => input.Phone).MaximumLength(SetupLimits.PhoneMaxLength).WithMessage(SeminaryMessages.FieldTooLong).Matches(SetupLimits.PhonePattern).WithMessage(SeminaryMessages.ProfilePhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= SetupLimits.PhoneMinDigits).WithMessage(SeminaryMessages.ProfilePhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.Phone));
            RuleFor(input => input.Fax).MaximumLength(SetupLimits.PhoneMaxLength).WithMessage(SeminaryMessages.FieldTooLong).Matches(SetupLimits.PhonePattern).WithMessage(SeminaryMessages.ProfileFaxInvalid).Must(fax => fax is not null && fax.Count(char.IsDigit) >= SetupLimits.PhoneMinDigits).WithMessage(SeminaryMessages.ProfileFaxInvalid).When(input => !string.IsNullOrWhiteSpace(input.Fax));
            RuleFor(input => input.Email).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage(SeminaryMessages.EmailRequired).MaximumLength(SetupLimits.SeminaryEmailMaxLength).WithMessage(SeminaryMessages.ProfileEmailInvalid).Matches(SetupLimits.EmailPattern).WithMessage(SeminaryMessages.ProfileEmailInvalid);
            RuleFor(input => input.Website).MaximumLength(SetupLimits.SeminaryEmailMaxLength).WithMessage(SeminaryMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(SeminaryMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
            RuleFor(input => input.AcademicYearStartMonth).InclusiveBetween(1, 12).WithMessage(SeminaryMessages.StartMonthInvalid);
            RuleFor(input => input.CurrentAcademicYear).Matches(SetupLimits.AcademicYearPattern).WithMessage(SeminaryMessages.AcademicYearInvalid);
        }
    }
}
