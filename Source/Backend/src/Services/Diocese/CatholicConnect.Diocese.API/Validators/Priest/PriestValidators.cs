namespace CatholicConnect.Diocese.API.Validators.Priest
{
    /// <summary>
    /// FluentValidation rules for one sacrament block set (the Sacraments tab): every date is optional and not in the future, the dates of baptism, eucharist, confirmation
    /// and ordination follow each other when given, and every text has the length of its Diocese.PersonSacrament column.
    /// </summary>
    public class PriestSacramentDTOValidator: AbstractValidator<PriestSacramentDTO>
    {
        /// <summary>
        /// Declares the rules of the Sacraments tab.
        /// </summary>
        public PriestSacramentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.BaptismDate).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.PriestSacramentDateInFuture);
            RuleFor(input => input.EucharistDate).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.PriestSacramentDateInFuture);
            RuleFor(input => input.ConfirmationDate).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.PriestSacramentDateInFuture);
            RuleFor(input => input.OrdinationDate).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.PriestSacramentDateInFuture);
            RuleFor(input => input.AnointingDate).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.PriestSacramentDateInFuture);
            RuleFor(input => input).Must(input =>
            {
                var given = new[] { input.BaptismDate, input.EucharistDate, input.ConfirmationDate, input.OrdinationDate }.Where(date => date.HasValue).Select(date => date!.Value.Date).ToList();
                return given.Zip(given.Skip(1)).All(pair => pair.First <= pair.Second);
            }).WithMessage(DioceseMessages.PriestSacramentDateOrder);
            RuleFor(input => input.BaptismGodFather).MaximumLength(PriestLimits.SacramentPersonMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.BaptismGodMother).MaximumLength(PriestLimits.SacramentPersonMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.BaptismPastor).MaximumLength(PriestLimits.SacramentPersonMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.EucharistPastor).MaximumLength(PriestLimits.SacramentPersonMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.ConfirmationPastor).MaximumLength(PriestLimits.SacramentPersonMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.OrdinationBishop).MaximumLength(PriestLimits.SacramentPersonMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.AnointingPastor).MaximumLength(PriestLimits.SacramentPersonMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.BaptismParish).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.BaptismPlace).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.EucharistParish).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.EucharistPlace).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.ConfirmationParish).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.ConfirmationPlace).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.OrdinationParish).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.OrdinationPlace).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.AnointingPlace).MaximumLength(PriestLimits.AnointingPlaceMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.AnointingParish).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.BurialPlace).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.BurialRites).MaximumLength(PriestLimits.SacramentTextMaxLength).WithMessage(DioceseMessages.PriestSacramentTextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
        }
    }

    /// <summary>
    /// FluentValidation rules for one row of the Education tab: the level is required, the program is required for a level above 3 and must be empty for a lower one (the
    /// legacy rule), the institution is required, and the year of passing is between 1900 and this year.
    /// </summary>
    public class PriestEducationDTOValidator: AbstractValidator<PriestEducationDTO>
    {
        /// <summary>
        /// Declares the rules of an education row.
        /// </summary>
        public PriestEducationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.EducationLevelId).GreaterThan(0).WithMessage(DioceseMessages.PriestEducationLevelRequired);
            RuleFor(input => input.EducationProgramId).Must(program => program is > 0).WithMessage(DioceseMessages.PriestEducationProgramRequired).When(input => input.EducationLevelId > PriestLimits.LastLevelWithoutPrograms);
            RuleFor(input => input.EducationProgramId).Null().WithMessage(DioceseMessages.PriestEducationInvalid).When(input => input.EducationLevelId is > 0 and <= PriestLimits.LastLevelWithoutPrograms);
            RuleFor(input => input.Institution).NotEmpty().WithMessage(DioceseMessages.PriestEducationInstitutionRequired).MaximumLength(PriestLimits.InstitutionMaxLength).WithMessage(DioceseMessages.PriestInstitutionTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.YearOfPassing).InclusiveBetween(PriestLimits.EarliestEducationYear, DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Year).WithMessage(DioceseMessages.PriestEducationYearInvalid);
        }
    }

    /// <summary>
    /// FluentValidation rules for one row of the Formation tab: stage, institution, head and both dates are required, the dates are not in the future and the end is not before the
    /// start, the place is optional.
    /// </summary>
    public class PriestFormationDTOValidator: AbstractValidator<PriestFormationDTO>
    {
        /// <summary>
        /// Declares the rules of a formation row.
        /// </summary>
        public PriestFormationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FormationStageId).GreaterThan(0).WithMessage(DioceseMessages.PriestFormationStageRequired);
            RuleFor(input => input.Institution).NotEmpty().WithMessage(DioceseMessages.PriestEducationInstitutionRequired).MaximumLength(PriestLimits.InstitutionMaxLength).WithMessage(DioceseMessages.PriestInstitutionTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Head).NotEmpty().WithMessage(DioceseMessages.PriestFormationHeadRequired).MaximumLength(PriestLimits.FormationHeadMaxLength).WithMessage(DioceseMessages.PriestFormationHeadTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(DioceseMessages.PriestFormationDateFromRequired).Must(date => date!.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.PriestFormationDateInFuture);
            RuleFor(input => input.DateTo).NotNull().WithMessage(DioceseMessages.PriestFormationDateToRequired).Must(date => date!.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.PriestFormationDateInFuture);
            RuleFor(input => input).Must(input => input.DateFrom is null || input.DateTo is null || input.DateTo.Value.Date >= input.DateFrom.Value.Date).WithMessage(DioceseMessages.PriestFormationDatesOrder);
            RuleFor(input => input.Place).MaximumLength(PriestLimits.FormationPlaceMaxLength).WithMessage(DioceseMessages.PriestFormationPlaceTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
        }
    }

    /// <summary>
    /// FluentValidation rules shared by the add and update of a pastor (the legacy Add Pastor form): names, birth date (required, not in the future), blood group and designation
    /// (required as the legacy form required them), contact e-mail, mobile number, both addresses (the mailing one only when it is not the physical one), the sign-in switch with its
    /// login e-mail, and the three tab lists, each row checked by its own validator. Lengths equal the dbo.UserDetails and Diocese.Person columns; uniqueness, parishes, states and
    /// lookups are checked by the procedure.
    /// </summary>
    public class PriestBaseDTOValidator: AbstractValidator<PriestBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the pastor form.
        /// </summary>
        public PriestBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FirstName).NotEmpty().WithMessage(DioceseMessages.PriestFirstNameRequired).MaximumLength(PriestLimits.NameMaxLength).WithMessage(DioceseMessages.PriestFirstNameTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.LastName).NotEmpty().WithMessage(DioceseMessages.PriestLastNameRequired).MaximumLength(PriestLimits.NameMaxLength).WithMessage(DioceseMessages.PriestLastNameTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.MiddleName).MaximumLength(PriestLimits.MiddleNameMaxLength).WithMessage(DioceseMessages.PriestMiddleNameTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.BirthDate).NotNull().WithMessage(DioceseMessages.PriestBirthDateRequired).Must(date => date!.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.PriestBirthDateInFuture);
            RuleFor(input => input.BloodGroupId).Must(id => id is > 0).WithMessage(DioceseMessages.PriestBloodGroupRequired);
            RuleFor(input => input.DesignationId).Must(id => id is > 0).WithMessage(DioceseMessages.PriestDesignationRequired);
            RuleFor(input => input.ContactEmail).NotEmpty().WithMessage(DioceseMessages.EmailRequired).MaximumLength(PriestLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid);
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(DioceseMessages.MobileRequired).Matches(VicariateLimits.MobilePattern).WithMessage(DioceseMessages.MobileInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible);
            RuleFor(input => input.Consecrators).MaximumLength(PriestLimits.ConsecratorsMaxLength).WithMessage(DioceseMessages.PriestConsecratorsTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(DioceseMessages.AddressLine1Required).MaximumLength(PriestLimits.AddressMaxLength).WithMessage(DioceseMessages.PriestAddressLine1TooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.AddressLine2).MaximumLength(PriestLimits.AddressMaxLength).WithMessage(DioceseMessages.PriestAddressLine2TooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.City).NotEmpty().WithMessage(DioceseMessages.CityRequired).MaximumLength(PriestLimits.CityMaxLength).WithMessage(DioceseMessages.PriestCityTooLong).MustBeCityName(DioceseMessages.CityNameInvalid);
            RuleFor(input => input.StateId).Must(id => id is > 0).WithMessage(DioceseMessages.StateRequired);
            RuleFor(input => input.CountryId).Must(id => id is > 0).WithMessage(DioceseMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(DioceseMessages.ZipCodeRequired).MaximumLength(PriestLimits.ZipCodeMaxLength).WithMessage(DioceseMessages.ZipCodeInvalid).Matches(DioceseLimits.ZipCodePattern).WithMessage(DioceseMessages.ZipCodeInvalid).MustBePossibleZipCode(DioceseMessages.ZipCodeImpossible);
            When(input => !input.MailingSameAsAddress, () =>
            {
                RuleFor(input => input.MailingAddressLine1).NotEmpty().WithMessage(DioceseMessages.PriestMailingAddressLine1Required).MaximumLength(PriestLimits.AddressMaxLength).WithMessage(DioceseMessages.PriestAddressLine1TooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
                RuleFor(input => input.MailingAddressLine2).MaximumLength(PriestLimits.AddressMaxLength).WithMessage(DioceseMessages.PriestAddressLine2TooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
                RuleFor(input => input.MailingCity).NotEmpty().WithMessage(DioceseMessages.PriestMailingCityRequired).MaximumLength(PriestLimits.CityMaxLength).WithMessage(DioceseMessages.PriestCityTooLong).MustBeCityName(DioceseMessages.CityNameInvalid);
                RuleFor(input => input.MailingStateId).Must(id => id is > 0).WithMessage(DioceseMessages.PriestMailingStateRequired);
                RuleFor(input => input.MailingCountryId).Must(id => id is > 0).WithMessage(DioceseMessages.PriestMailingCountryRequired);
                RuleFor(input => input.MailingZipCode).NotEmpty().WithMessage(DioceseMessages.PriestMailingZipCodeRequired).MaximumLength(PriestLimits.ZipCodeMaxLength).WithMessage(DioceseMessages.ZipCodeInvalid).Matches(DioceseLimits.ZipCodePattern).WithMessage(DioceseMessages.ZipCodeInvalid).MustBePossibleZipCode(DioceseMessages.ZipCodeImpossible);
            });
            RuleFor(input => input.LoginEmail).NotEmpty().WithMessage(DioceseMessages.PriestLoginEmailRequired).When(input => input.HasPortalAccess);
            RuleFor(input => input.LoginEmail).MaximumLength(PriestLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid).When(input => !string.IsNullOrWhiteSpace(input.LoginEmail));
            RuleFor(input => input.Sacrament).SetValidator(new PriestSacramentDTOValidator()!).When(input => input.Sacrament is not null);
            RuleForEach(input => input.Education).SetValidator(new PriestEducationDTOValidator()).When(input => input.Education is not null);
            RuleForEach(input => input.Formation).SetValidator(new PriestFormationDTOValidator()).When(input => input.Formation is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for PriestDTO (add): the shared rules, the role (Bishop, Pastor, Associate Pastor or Assistant Pastor), a valid parish when one is given and, when the
    /// person may sign in, a password of the usual rules typed twice.
    /// </summary>
    public class PriestDTOValidator: AbstractValidator<PriestDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public PriestDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PriestBaseDTOValidator());
            RuleFor(input => input.RoleId).Must(role => role is PriestLimits.BishopRoleId or PriestLimits.PastorRoleId or PriestLimits.AssociatePastorRoleId or PriestLimits.AssistantPastorRoleId).WithMessage(DioceseMessages.PriestRoleRequired);
            RuleFor(input => input.ParishId).Must(id => id is > 0).WithMessage(DioceseMessages.PriestParishInvalid).When(input => input.ParishId.HasValue);
            When(input => input.HasPortalAccess, () =>
            {
                RuleFor(input => input.Password).NotEmpty().WithMessage(DioceseMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DioceseMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DioceseMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DioceseMessages.NewPasswordWeak);
                RuleFor(input => input.ConfirmPassword).Equal(input => input.Password).WithMessage(DioceseMessages.PasswordsDoNotMatch);
            });
        }
    }

    /// <summary>
    /// FluentValidation validator for PriestUpdateDTO (update): the shared rules, the identifier and, only when a new password is typed, the usual password rules typed twice (an empty
    /// password keeps the current one).
    /// </summary>
    public class PriestUpdateDTOValidator: AbstractValidator<PriestUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public PriestUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PriestBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.PriestIdRequired);
            When(input => !string.IsNullOrEmpty(input.Password), () =>
            {
                RuleFor(input => input.Password).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DioceseMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DioceseMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DioceseMessages.NewPasswordWeak);
                RuleFor(input => input.ConfirmPassword).Equal(input => input.Password).WithMessage(DioceseMessages.PasswordsDoNotMatch);
            });
        }
    }

    /// <summary>
    /// FluentValidation validator for PriestQueryDTO: the shared paging, search and sort rules (PagedQueryDTOValidator).
    /// </summary>
    public class PriestQueryDTOValidator: AbstractValidator<PriestQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public PriestQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PriestPhotoDTO (the photo upload): the pastor is given, and the image is a PNG or JPEG of at most 1 MB.
    /// </summary>
    public class PriestPhotoDTOValidator: AbstractValidator<PriestPhotoDTO>
    {
        /// <summary>
        /// Declares the rules of the photo upload.
        /// </summary>
        public PriestPhotoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DioceseImageDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.PriestIdRequired);
            RuleFor(input => input.Image).Must(image => image is null || image.Length <= PriestLimits.ImageMaxBytes).WithMessage(DioceseMessages.PriestImageTooLarge);
        }
    }

    /// <summary>
    /// FluentValidation validator for PriestSignatureDTO (the signature upload): the pastor is given, and the image is a PNG or JPEG of at most 1 MB.
    /// </summary>
    public class PriestSignatureDTOValidator: AbstractValidator<PriestSignatureDTO>
    {
        /// <summary>
        /// Declares the rules of the signature upload.
        /// </summary>
        public PriestSignatureDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DioceseImageDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.PriestIdRequired);
            RuleFor(input => input.Image).Must(image => image is null || image.Length <= PriestLimits.ImageMaxBytes).WithMessage(DioceseMessages.PriestImageTooLarge);
        }
    }
}
