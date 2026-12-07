namespace CatholicConnect.ParishAcutis.API.Validators.Seminary
{
    /// <summary>
    /// FluentValidation rules of the seminary fields shared by the Acutis Add and Edit Seminary validators (URD 7.1, the rules of the owner-side OwnerSeminaryBaseDTOValidator):
    /// the name, type, stages, located-in diocese, city, country and e-mail are required; the stages fit the type (a Minor Seminary only the Minor Seminary pathway, any other
    /// type one or more of the four PPF stages); the establishment date is not in the future; the texts fit their columns. Whether the name is free is a rule of the procedure (-1).
    /// </summary>
    public class AcutisSeminaryBaseDTOValidator: AbstractValidator<AcutisSeminaryBaseDTO>
    {
        /// <summary>
        /// Declares the rules of the seminary fields.
        /// </summary>
        public AcutisSeminaryBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(ParishAcutisMessages.SeminaryNameRequired).MaximumLength(AcutisSeminaryLimits.NameMaxLength).WithMessage(ParishAcutisMessages.SeminaryNameTooLong);
            RuleFor(input => input.Abbreviation).MaximumLength(AcutisSeminaryLimits.AbbreviationMaxLength).WithMessage(ParishAcutisMessages.SeminaryAbbreviationTooLong);
            RuleFor(input => input.SeminaryType).InclusiveBetween(AcutisSeminaryLimits.TypeMinor, AcutisSeminaryLimits.TypeReligious).WithMessage(ParishAcutisMessages.SeminaryTypeRequired);
            RuleFor(input => input.StageIds).NotEmpty().WithMessage(ParishAcutisMessages.SeminaryStagesRequired);
            RuleFor(input => input.StageIds).Must(stages => stages.TrueForAll(stage => stage == AcutisSeminaryLimits.StageMinorPathway)).WithMessage(ParishAcutisMessages.SeminaryStagesInvalid).When(input => input.SeminaryType == AcutisSeminaryLimits.TypeMinor && input.StageIds.Count > 0);
            RuleFor(input => input.StageIds).Must(stages => stages.TrueForAll(stage => stage is >= AcutisSeminaryLimits.StageFirstPpf and <= AcutisSeminaryLimits.StageLastPpf)).WithMessage(ParishAcutisMessages.SeminaryStagesInvalid).When(input => input.SeminaryType != AcutisSeminaryLimits.TypeMinor && input.StageIds.Count > 0);
            RuleFor(input => input.LocatedInDioceseId).GreaterThan(0).WithMessage(ParishAcutisMessages.SeminaryLocatedInRequired);
            RuleFor(input => input.EstablishedOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(DioceseLimits.LatestUtcOffsetHours).Date).WithMessage(ParishAcutisMessages.SeminaryEstablishedInFuture).When(input => input.EstablishedOn.HasValue);
            RuleFor(input => input.AddressLine1).MaximumLength(AcutisSeminaryLimits.AddressMaxLength).WithMessage(ParishAcutisMessages.SeminaryFieldTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(AcutisSeminaryLimits.AddressMaxLength).WithMessage(ParishAcutisMessages.SeminaryFieldTooLong);
            RuleFor(input => input.City).Must(city => !string.IsNullOrWhiteSpace(city)).WithMessage(ParishAcutisMessages.CityRequired).MaximumLength(AcutisSeminaryLimits.CityMaxLength).WithMessage(ParishAcutisMessages.CityTooLong);
            RuleFor(input => input.County).MaximumLength(AcutisSeminaryLimits.CityMaxLength).WithMessage(ParishAcutisMessages.SeminaryFieldTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(ParishAcutisMessages.StateInvalidValue).When(input => input.StateId.HasValue);
            RuleFor(input => input.ZipCode).MaximumLength(AcutisSeminaryLimits.ZipMaxLength).WithMessage(ParishAcutisMessages.SeminaryFieldTooLong);
            RuleFor(input => input.ZipCode).Matches(UserLimits.UnitedStatesZipPattern).WithMessage(ParishAcutisMessages.ZipInvalidUnitedStates).When(input => input.CountryId == UserLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(ParishAcutisMessages.CountryRequired);
            RuleFor(input => input.Phone).MaximumLength(AcutisSeminaryLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.SeminaryFieldTooLong).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.SeminaryPhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.SeminaryPhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.Phone));
            RuleFor(input => input.Fax).MaximumLength(AcutisSeminaryLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.SeminaryFieldTooLong).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.SeminaryFaxInvalid).Must(fax => fax is not null && fax.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.SeminaryFaxInvalid).When(input => !string.IsNullOrWhiteSpace(input.Fax));
            RuleFor(input => input.Email).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage(ParishAcutisMessages.EmailRequired).MaximumLength(AcutisSeminaryLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.EmailInvalid).Matches(AcutisSeminaryLimits.EmailPattern).WithMessage(ParishAcutisMessages.EmailInvalid);
            RuleFor(input => input.Website).MaximumLength(AcutisSeminaryLimits.EmailMaxLength).WithMessage(ParishAcutisMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishAcutisMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
        }
    }

    /// <summary>
    /// FluentValidation rules of the owner chosen on the Add Seminary and Transfer Ownership forms: the owner type is Diocese (1) or Congregation (2); a diocese owner names its
    /// diocese, a congregation owner its congregation; a province is only given with a congregation owner. Whether the owner exists and is active is a rule of the procedure (-6).
    /// </summary>
    public class AcutisSeminaryOwnerDTOValidator: AbstractValidator<IAcutisSeminaryOwner>
    {
        /// <summary>
        /// Declares the rules of the owner fields.
        /// </summary>
        public AcutisSeminaryOwnerDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OwnerType).Must(type => type is AcutisSeminaryLimits.OwnerDiocese or AcutisSeminaryLimits.OwnerCongregation).WithMessage(ParishAcutisMessages.SeminaryOwnerTypeRequired);
            RuleFor(input => input.OwnerDioceseId).NotNull().WithMessage(ParishAcutisMessages.SeminaryOwnerDioceseRequired).GreaterThan(0).WithMessage(ParishAcutisMessages.SeminaryOwnerDioceseRequired).When(input => input.OwnerType == AcutisSeminaryLimits.OwnerDiocese);
            RuleFor(input => input.OwnerCongregationId).NotNull().WithMessage(ParishAcutisMessages.SeminaryOwnerCongregationRequired).GreaterThan(0).WithMessage(ParishAcutisMessages.SeminaryOwnerCongregationRequired).When(input => input.OwnerType == AcutisSeminaryLimits.OwnerCongregation);
            RuleFor(input => input.OwnerProvinceId).Must((input, province) => province > 0 && input.OwnerType == AcutisSeminaryLimits.OwnerCongregation && input.OwnerCongregationId > 0).WithMessage(ParishAcutisMessages.SeminaryProvinceWithoutCongregation).When(input => input.OwnerProvinceId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for AcutisSeminaryDTO (Add Seminary): the owner, the seminary fields (a Religious Seminary only with a Congregation owner) and the first Administrator (first and last name, a sign-in e-mail, a password
    /// of 8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a symbol, the rule of the other portals).
    /// </summary>
    public class AcutisSeminaryDTOValidator: AbstractValidator<AcutisSeminaryDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Seminary form.
        /// </summary>
        public AcutisSeminaryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AcutisSeminaryOwnerDTOValidator());
            Include(new AcutisSeminaryBaseDTOValidator());
            RuleFor(input => input.SeminaryType).NotEqual(AcutisSeminaryLimits.TypeReligious).WithMessage(ParishAcutisMessages.SeminaryReligiousOwner).When(input => input.OwnerType == AcutisSeminaryLimits.OwnerDiocese);
            RuleFor(input => input.AdminFirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(ParishAcutisMessages.SeminaryAdminFirstNameRequired).MaximumLength(AcutisSeminaryLimits.PersonNameMaxLength).WithMessage(ParishAcutisMessages.SeminaryFieldTooLong);
            RuleFor(input => input.AdminLastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(ParishAcutisMessages.SeminaryAdminLastNameRequired).MaximumLength(AcutisSeminaryLimits.PersonNameMaxLength).WithMessage(ParishAcutisMessages.SeminaryFieldTooLong);
            RuleFor(input => input.AdminEmail).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage(ParishAcutisMessages.SeminaryAdminEmailRequired).MaximumLength(AcutisSeminaryLimits.AdminEmailMaxLength).WithMessage(ParishAcutisMessages.SeminaryAdminEmailInvalid).Matches(AcutisSeminaryLimits.EmailPattern).WithMessage(ParishAcutisMessages.SeminaryAdminEmailInvalid);
            RuleFor(input => input.AdminMobile).MaximumLength(AcutisSeminaryLimits.PhoneMaxLength).WithMessage(ParishAcutisMessages.SeminaryFieldTooLong).Matches(UserLimits.PhonePattern).WithMessage(ParishAcutisMessages.MobileInvalid).Must(mobile => mobile is not null && mobile.Count(char.IsDigit) >= UserLimits.PhoneMinDigits).WithMessage(ParishAcutisMessages.MobileInvalid).When(input => !string.IsNullOrWhiteSpace(input.AdminMobile));
            RuleFor(input => input.AdminPassword).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(ParishAcutisMessages.SeminaryAdminPasswordInvalid).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(ParishAcutisMessages.SeminaryAdminPasswordInvalid).Matches(AuthenticationLimits.PasswordPattern).WithMessage(ParishAcutisMessages.SeminaryAdminPasswordInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AcutisSeminaryUpdateDTO (Edit Seminary): a seminary is named, and the seminary fields.
    /// </summary>
    public class AcutisSeminaryUpdateDTOValidator: AbstractValidator<AcutisSeminaryUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Seminary form.
        /// </summary>
        public AcutisSeminaryUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.SeminaryIdRequired);
            Include(new AcutisSeminaryBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for AcutisSeminaryStatusDTO (Activate / Deactivate): a seminary is named.
    /// </summary>
    public class AcutisSeminaryStatusDTOValidator: AbstractValidator<AcutisSeminaryStatusDTO>
    {
        /// <summary>
        /// Declares the rule of the status change.
        /// </summary>
        public AcutisSeminaryStatusDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.SeminaryIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AcutisSeminaryTransferDTO (Transfer Ownership): a seminary is named, the new owner is complete, the reason is given (at most 500 characters)
    /// and the effective date is given.
    /// </summary>
    public class AcutisSeminaryTransferDTOValidator: AbstractValidator<AcutisSeminaryTransferDTO>
    {
        /// <summary>
        /// Declares the rules of the Transfer Ownership form.
        /// </summary>
        public AcutisSeminaryTransferDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.SeminaryIdRequired);
            Include(new AcutisSeminaryOwnerDTOValidator());
            RuleFor(input => input.Reason).Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage(ParishAcutisMessages.SeminaryTransferReasonRequired).MaximumLength(AcutisSeminaryLimits.ReasonMaxLength).WithMessage(ParishAcutisMessages.SeminaryTransferReasonTooLong);
            RuleFor(input => input.EffectiveDate).NotNull().WithMessage(ParishAcutisMessages.SeminaryTransferEffectiveDateRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AcutisSeminaryQueryDTO (the Acutis Seminaries list): the shared paging, search and sort rules, the sort whitelist (Name, Type, OwnerType, Owner,
    /// City, Diocese, Seminarians, Status) and a valid owner type filter.
    /// </summary>
    public class AcutisSeminaryQueryDTOValidator: AbstractValidator<AcutisSeminaryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public AcutisSeminaryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is AcutisSeminaryLimits.SortByName or AcutisSeminaryLimits.SortByType or AcutisSeminaryLimits.SortByOwnerType or AcutisSeminaryLimits.SortByOwner or AcutisSeminaryLimits.SortByCity or AcutisSeminaryLimits.SortByDiocese or AcutisSeminaryLimits.SortBySeminarians or AcutisSeminaryLimits.SortByStatus).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
            RuleFor(input => input.OwnerType).Must(type => type is AcutisSeminaryLimits.OwnerDiocese or AcutisSeminaryLimits.OwnerCongregation).WithMessage(ParishAcutisMessages.SeminaryOwnerTypeInvalid).When(input => input.OwnerType.HasValue);
        }
    }
}
