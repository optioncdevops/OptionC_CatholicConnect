namespace CatholicConnect.Parish.API.Validators.Institution
{
    /// <summary>
    /// FluentValidation validator for InstitutionDTO (add): the code, name, dates (start not in the future, establishment not before the start and not in the
    /// future), motto, vision, mission, the address (the United States zip format for country 1; the legacy checked it for every country), the phones (at least
    /// 10 digits), the e-mail, the website and the notes. Whether the state belongs to the country, and whether the code and the e-mail are free, are rules of
    /// the procedure.
    /// </summary>
    public class InstitutionDTOValidator: AbstractValidator<InstitutionDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public InstitutionDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Code).NotEmpty().WithMessage(ParishMessages.InstitutionCodeRequired).MaximumLength(InstitutionLimits.CodeMaxLength).WithMessage(ParishMessages.InstitutionCodeTooLong);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.InstitutionNameRequired).MaximumLength(InstitutionLimits.NameMaxLength).WithMessage(ParishMessages.InstitutionNameTooLong);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(ParishMessages.StartDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.StartDateInFuture);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(ParishMessages.EstablishmentDateRequired).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date).WithMessage(ParishMessages.EstablishmentDateInFuture).GreaterThanOrEqualTo(input => input.StartedOn).WithMessage(ParishMessages.EstablishmentBeforeStart).When(input => input.StartedOn is not null, ApplyConditionTo.CurrentValidator);
            RuleFor(input => input.Motto).MaximumLength(InstitutionLimits.MottoMaxLength).WithMessage(ParishMessages.MottoTooLong);
            RuleFor(input => input.Vision).MaximumLength(InstitutionLimits.StatementMaxLength).WithMessage(ParishMessages.VisionTooLong);
            RuleFor(input => input.Mission).MaximumLength(InstitutionLimits.StatementMaxLength).WithMessage(ParishMessages.MissionTooLong);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(ParishMessages.Address1Required).MaximumLength(InstitutionLimits.AddressMaxLength).WithMessage(ParishMessages.ParishAddressTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(InstitutionLimits.AddressMaxLength).WithMessage(ParishMessages.ParishAddressTooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(ParishMessages.CityRequired).MaximumLength(InstitutionLimits.CityMaxLength).WithMessage(ParishMessages.ParishCityTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(ParishMessages.StateInvalidValue).When(input => input.StateId is not null);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(ParishMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(ParishMessages.ZipRequired).MaximumLength(InstitutionLimits.ZipMaxLength).WithMessage(ParishMessages.ZipTooLong);
            RuleFor(input => input.ZipCode).Matches(ProfileLimits.UnitedStatesZipPattern).WithMessage(ParishMessages.ZipInvalidUnitedStates).When(input => input.CountryId == ProfileLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(ParishMessages.MobileRequired).MaximumLength(InstitutionLimits.PhoneMaxLength).WithMessage(ParishMessages.MobileInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.MobileInvalid).Must(phone => phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.MobileInvalid);
            RuleFor(input => input.Landline).MaximumLength(InstitutionLimits.PhoneMaxLength).WithMessage(ParishMessages.LandlineInvalid).Matches(ProfileLimits.PhonePattern).WithMessage(ParishMessages.LandlineInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= ProfileLimits.PhoneMinDigits).WithMessage(ParishMessages.LandlineInvalid).When(input => !string.IsNullOrWhiteSpace(input.Landline));
            RuleFor(input => input.Email).NotEmpty().WithMessage(ParishMessages.ParishEmailRequired).MaximumLength(InstitutionLimits.EmailMaxLength).WithMessage(ParishMessages.ParishEmailInvalid).EmailAddress().WithMessage(ParishMessages.ParishEmailInvalid);
            RuleFor(input => input.Website).MaximumLength(InstitutionLimits.EmailMaxLength).WithMessage(ParishMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
            RuleFor(input => input.Notes).MaximumLength(InstitutionLimits.NotesMaxLength).WithMessage(ParishMessages.InstitutionNotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionUpdateDTO (update): the add rules and the identifier.
    /// </summary>
    public class InstitutionUpdateDTOValidator: AbstractValidator<InstitutionUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public InstitutionUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new InstitutionDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.InstitutionInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for InstitutionQueryDTO: the shared paging, search and sort rules.
    /// </summary>
    public class InstitutionQueryDTOValidator: AbstractValidator<InstitutionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public InstitutionQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }
}
