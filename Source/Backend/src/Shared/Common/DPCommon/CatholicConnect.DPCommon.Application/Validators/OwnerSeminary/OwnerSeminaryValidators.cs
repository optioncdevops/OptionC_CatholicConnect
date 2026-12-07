using CatholicConnect.Core;

namespace CatholicConnect.DPCommon.Application.Validators.OwnerSeminary
{
    /// <summary>
    /// FluentValidation rules of the seminary fields shared by the Add and the Edit Seminary validator (URD 7.1): the name, type, stages, located-in diocese, city, country and e-mail
    /// are required; the stages fit the type (a Minor Seminary only the Minor Seminary pathway, any other type one or more of the four PPF stages); the establishment date is not in the
    /// future; the texts fit their columns. Whether the name is free is a rule of the procedure (-1).
    /// </summary>
    public class OwnerSeminaryBaseDTOValidator: AbstractValidator<OwnerSeminaryBaseDTO>
    {
        /// <summary>
        /// Declares the rules of the seminary fields.
        /// </summary>
        public OwnerSeminaryBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.SeminaryNameRequired).MaximumLength(OwnerSeminaryLimits.NameMaxLength).WithMessage(DPCommonMessages.SeminaryNameTooLong);
            RuleFor(input => input.Abbreviation).MaximumLength(OwnerSeminaryLimits.AbbreviationMaxLength).WithMessage(DPCommonMessages.SeminaryAbbreviationTooLong);
            RuleFor(input => input.SeminaryType).InclusiveBetween(OwnerSeminaryLimits.TypeMinor, OwnerSeminaryLimits.TypeReligious).WithMessage(DPCommonMessages.SeminaryTypeRequired);
            RuleFor(input => input.StageIds).NotEmpty().WithMessage(DPCommonMessages.SeminaryStagesRequired);
            RuleFor(input => input.StageIds).Must(stages => stages.TrueForAll(stage => stage == OwnerSeminaryLimits.StageMinorPathway)).WithMessage(DPCommonMessages.SeminaryStagesInvalid).When(input => input.SeminaryType == OwnerSeminaryLimits.TypeMinor && input.StageIds.Count > 0);
            RuleFor(input => input.StageIds).Must(stages => stages.TrueForAll(stage => stage is >= OwnerSeminaryLimits.StageFirstPpf and <= OwnerSeminaryLimits.StageLastPpf)).WithMessage(DPCommonMessages.SeminaryStagesInvalid).When(input => input.SeminaryType != OwnerSeminaryLimits.TypeMinor && input.StageIds.Count > 0);
            RuleFor(input => input.LocatedInDioceseId).GreaterThan(0).WithMessage(DPCommonMessages.SeminaryLocatedInRequired);
            RuleFor(input => input.EstablishedOn).LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(CongregationLimits.LatestUtcOffsetHours).Date).WithMessage(DPCommonMessages.SeminaryEstablishedInFuture).When(input => input.EstablishedOn.HasValue);
            RuleFor(input => input.AddressLine1).MaximumLength(OwnerSeminaryLimits.AddressMaxLength).WithMessage(DPCommonMessages.SeminaryFieldTooLong);
            RuleFor(input => input.AddressLine2).MaximumLength(OwnerSeminaryLimits.AddressMaxLength).WithMessage(DPCommonMessages.SeminaryFieldTooLong);
            RuleFor(input => input.City).Must(city => !string.IsNullOrWhiteSpace(city)).WithMessage(DPCommonMessages.SeminaryCityRequired).MaximumLength(OwnerSeminaryLimits.CityMaxLength).WithMessage(DPCommonMessages.CityTooLong);
            RuleFor(input => input.County).MaximumLength(OwnerSeminaryLimits.CityMaxLength).WithMessage(DPCommonMessages.SeminaryFieldTooLong);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid).When(input => input.StateId.HasValue);
            RuleFor(input => input.ZipCode).MaximumLength(OwnerSeminaryLimits.ZipMaxLength).WithMessage(DPCommonMessages.SeminaryFieldTooLong);
            RuleFor(input => input.ZipCode).Matches(OwnerSeminaryLimits.UnitedStatesZipPattern).WithMessage(DPCommonMessages.ZipInvalidUnitedStates).When(input => input.CountryId == OwnerSeminaryLimits.UnitedStatesCountryId && !string.IsNullOrEmpty(input.ZipCode));
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(DPCommonMessages.SeminaryCountryRequired);
            RuleFor(input => input.Phone).MaximumLength(OwnerSeminaryLimits.PhoneMaxLength).WithMessage(DPCommonMessages.SeminaryFieldTooLong).Matches(CongregationLimits.PhonePattern).WithMessage(DPCommonMessages.SeminaryPhoneInvalid).Must(phone => phone is not null && phone.Count(char.IsDigit) >= OwnerSeminaryLimits.PhoneMinDigits).WithMessage(DPCommonMessages.SeminaryPhoneInvalid).When(input => !string.IsNullOrWhiteSpace(input.Phone));
            RuleFor(input => input.Fax).MaximumLength(OwnerSeminaryLimits.PhoneMaxLength).WithMessage(DPCommonMessages.SeminaryFieldTooLong).Matches(CongregationLimits.PhonePattern).WithMessage(DPCommonMessages.SeminaryFaxInvalid).Must(fax => fax is not null && fax.Count(char.IsDigit) >= OwnerSeminaryLimits.PhoneMinDigits).WithMessage(DPCommonMessages.SeminaryFaxInvalid).When(input => !string.IsNullOrWhiteSpace(input.Fax));
            RuleFor(input => input.Email).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage(DPCommonMessages.SeminaryEmailRequired).MaximumLength(OwnerSeminaryLimits.EmailMaxLength).WithMessage(DPCommonMessages.EmailInvalid).Matches(OwnerSeminaryLimits.EmailPattern).WithMessage(DPCommonMessages.EmailInvalid);
            RuleFor(input => input.Website).MaximumLength(OwnerSeminaryLimits.EmailMaxLength).WithMessage(DPCommonMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(DPCommonMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
        }
    }

    /// <summary>
    /// FluentValidation validator for OwnerSeminaryDTO (Add Seminary): the seminary fields (no Religious Seminary for a Diocese portal user: UserContextData without a congregation) and the first Administrator (first and last name, a sign-in e-mail, a password of 8 to 40
    /// characters with an upper-case letter, a lower-case letter, a digit and a symbol, the rule of the other portals).
    /// </summary>
    public class OwnerSeminaryDTOValidator: AbstractValidator<OwnerSeminaryDTO>
    {
        /// <summary>
        /// Declares the rules of the Add Seminary form.
        /// </summary>
        /// <param name="userContext">The signed-in user: the owner is a diocese when the token carries no congregation.</param>
        public OwnerSeminaryDTOValidator(UserContextData userContext)
        {
            ArgumentNullException.ThrowIfNull(userContext);
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new OwnerSeminaryBaseDTOValidator());
            RuleFor(input => input.SeminaryType).NotEqual(OwnerSeminaryLimits.TypeReligious).WithMessage(DPCommonMessages.SeminaryReligiousOwner).When(_ => userContext.CongregationId <= 0);
            RuleFor(input => input.AdminFirstName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.SeminaryAdminFirstNameRequired).MaximumLength(OwnerSeminaryLimits.PersonNameMaxLength).WithMessage(DPCommonMessages.SeminaryFieldTooLong);
            RuleFor(input => input.AdminLastName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(DPCommonMessages.SeminaryAdminLastNameRequired).MaximumLength(OwnerSeminaryLimits.PersonNameMaxLength).WithMessage(DPCommonMessages.SeminaryFieldTooLong);
            RuleFor(input => input.AdminEmail).Must(email => !string.IsNullOrWhiteSpace(email)).WithMessage(DPCommonMessages.SeminaryAdminEmailRequired).MaximumLength(OwnerSeminaryLimits.AdminEmailMaxLength).WithMessage(DPCommonMessages.SeminaryAdminEmailInvalid).Matches(OwnerSeminaryLimits.EmailPattern).WithMessage(DPCommonMessages.SeminaryAdminEmailInvalid);
            RuleFor(input => input.AdminMobile).MaximumLength(OwnerSeminaryLimits.PhoneMaxLength).WithMessage(DPCommonMessages.SeminaryFieldTooLong).Matches(CongregationLimits.PhonePattern).WithMessage(DPCommonMessages.MobileInvalid).Must(mobile => mobile is not null && mobile.Count(char.IsDigit) >= OwnerSeminaryLimits.PhoneMinDigits).WithMessage(DPCommonMessages.MobileInvalid).When(input => !string.IsNullOrWhiteSpace(input.AdminMobile));
            RuleFor(input => input.AdminPassword).MinimumLength(ReligiousPersonLimits.PasswordMinLength).WithMessage(DPCommonMessages.PasswordInvalid).MaximumLength(ReligiousPersonLimits.PasswordMaxLength).WithMessage(DPCommonMessages.PasswordInvalid).Matches(ReligiousPersonLimits.PasswordPattern).WithMessage(DPCommonMessages.PasswordInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for OwnerSeminaryUpdateDTO (Edit Seminary): a seminary is named, and the seminary fields (no Religious Seminary for a Diocese portal user).
    /// </summary>
    public class OwnerSeminaryUpdateDTOValidator: AbstractValidator<OwnerSeminaryUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the Edit Seminary form.
        /// </summary>
        /// <param name="userContext">The signed-in user: the owner is a diocese when the token carries no congregation.</param>
        public OwnerSeminaryUpdateDTOValidator(UserContextData userContext)
        {
            ArgumentNullException.ThrowIfNull(userContext);
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
            Include(new OwnerSeminaryBaseDTOValidator());
            RuleFor(input => input.SeminaryType).NotEqual(OwnerSeminaryLimits.TypeReligious).WithMessage(DPCommonMessages.SeminaryReligiousOwner).When(_ => userContext.CongregationId <= 0);
        }
    }

    /// <summary>
    /// FluentValidation validator for OwnerSeminaryStatusDTO (Activate / Deactivate): a seminary is named.
    /// </summary>
    public class OwnerSeminaryStatusDTOValidator: AbstractValidator<OwnerSeminaryStatusDTO>
    {
        /// <summary>
        /// Declares the rule of the status change.
        /// </summary>
        public OwnerSeminaryStatusDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SelectionInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for OwnerSeminaryQueryDTO (the Seminaries list): the shared paging, search and sort rules and the sort whitelist (Name, Type, City, Seminarians, Status).
    /// </summary>
    public class OwnerSeminaryQueryDTOValidator: AbstractValidator<OwnerSeminaryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public OwnerSeminaryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is OwnerSeminaryLimits.SortByName or OwnerSeminaryLimits.SortByType or OwnerSeminaryLimits.SortByCity or OwnerSeminaryLimits.SortBySeminarians or OwnerSeminaryLimits.SortByStatus).WithMessage(ValidationMessages.SortByInvalid).When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
