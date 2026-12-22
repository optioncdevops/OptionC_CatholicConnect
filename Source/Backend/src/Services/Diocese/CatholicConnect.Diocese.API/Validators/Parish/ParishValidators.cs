namespace CatholicConnect.Diocese.API.Validators.Parish
{
    /// <summary>
    /// FluentValidation rules shared by parishes and mission parishes (the legacy forms): name, patron, start and establishment dates (not in
    /// the future, establishment not before start), the address with the legacy zip code format, a mobile number of at least 10 digits, the
    /// e-mail and an http(s) website. Lengths equal the dbo.Parish columns. Whether the state belongs to the country, and duplicates, are
    /// checked by the procedures.
    /// </summary>
    public class ParishPlaceBaseDTOValidator: AbstractValidator<ParishPlaceBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public ParishPlaceBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(DioceseMessages.NameRequired).MaximumLength(ParishLimits.NameMaxLength).WithMessage(DioceseMessages.NameTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.Patron).NotEmpty().WithMessage(DioceseMessages.PatronRequired).MaximumLength(ParishLimits.NameMaxLength).WithMessage(DioceseMessages.PatronTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.StartedOn).NotNull().WithMessage(DioceseMessages.StartDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.StartDateInFuture);
            RuleFor(input => input.EstablishedOn).NotNull().WithMessage(DioceseMessages.EstablishmentDateRequired).Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.EstablishmentDateInFuture);
            RuleFor(input => input.EstablishedOn).GreaterThanOrEqualTo(input => input.StartedOn).WithMessage(DioceseMessages.EstablishmentDateBeforeStart).When(input => input.StartedOn.HasValue && input.EstablishedOn.HasValue);
            RuleFor(input => input.AddressLine1).NotEmpty().WithMessage(DioceseMessages.AddressLine1Required).MaximumLength(ParishLimits.TextMaxLength).WithMessage(DioceseMessages.AddressTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.AddressLine2).MaximumLength(ParishLimits.TextMaxLength).WithMessage(DioceseMessages.AddressTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.City).NotEmpty().WithMessage(DioceseMessages.CityRequired).MaximumLength(ParishLimits.CityMaxLength).WithMessage(DioceseMessages.CityTooLong).MustBeCityName(DioceseMessages.CityNameInvalid);
            RuleFor(input => input.StateId).GreaterThan(0).WithMessage(DioceseMessages.StateRequired);
            RuleFor(input => input.CountryId).GreaterThan(0).WithMessage(DioceseMessages.CountryRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(DioceseMessages.ZipCodeRequired).MaximumLength(ParishLimits.ZipCodeMaxLength).WithMessage(DioceseMessages.ZipCodeInvalid).Matches(DioceseLimits.ZipCodePattern).WithMessage(DioceseMessages.ZipCodeInvalid).MustBePossibleZipCode(DioceseMessages.ZipCodeImpossible);
            RuleFor(input => input.Mobile).NotEmpty().WithMessage(DioceseMessages.MobileRequired).MaximumLength(ParishLimits.PhoneMaxLength).WithMessage(DioceseMessages.MobileInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible);
            RuleFor(input => input.Landline).MaximumLength(ParishLimits.PhoneMaxLength).WithMessage(DioceseMessages.PhoneInvalid).MustBeUsPhoneNumber(DioceseMessages.PhoneNumberImpossible).When(input => !string.IsNullOrEmpty(input.Landline));
            RuleFor(input => input.Email).NotEmpty().WithMessage(DioceseMessages.EmailRequired).MaximumLength(ParishLimits.TextMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid);
            RuleFor(input => input.Website).MaximumLength(ParishLimits.TextMaxLength).WithMessage(DioceseMessages.WebsiteInvalid).MustBeWebsiteAddress(DioceseMessages.WebsiteAddressInvalid).When(input => !string.IsNullOrEmpty(input.Website));
        }
    }

    /// <summary>
    /// FluentValidation rules of every parish save: the shared place rules, the vicariate and the landmark. The parish administrator account is checked by
    /// the add validator only.
    /// </summary>
    public class ParishBaseDTOValidator: AbstractValidator<ParishBaseDTO>
    {
        /// <summary>
        /// Declares the rules every parish save shares.
        /// </summary>
        public ParishBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ParishPlaceBaseDTOValidator());
            RuleFor(input => input.VicariateId).GreaterThan(0).WithMessage(DioceseMessages.ParishVicariateInvalid).When(input => input.VicariateId.HasValue);
            RuleFor(input => input.Landmark).MaximumLength(ParishLimits.TextMaxLength).WithMessage(DioceseMessages.TextTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishDTO (add): the base rules, the code length, the administrator account (first and last name, gender, login
    /// e-mail, and the password: required, the legacy strength rule, typed twice) and a clergy where no priest is chosen twice: the parish priest, the pastors, the associate
    /// and the assistant pastors are each in one list only, and the pastors are valid account ids (script 614). Whether they are free pastors is checked by the procedure.
    /// </summary>
    public class ParishDTOValidator: AbstractValidator<ParishDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public ParishDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ParishBaseDTOValidator());
            RuleFor(input => input.Code).MaximumLength(ParishLimits.CodeMaxLength).WithMessage(DioceseMessages.CodeTooLong).MustBeCodeText(DioceseMessages.CodeTextInvalid);
            RuleFor(input => input.AdminFirstName).NotEmpty().WithMessage(DioceseMessages.FirstNameRequired).MaximumLength(ParishLimits.PersonNameMaxLength).WithMessage(DioceseMessages.PersonNameInvalid).Matches(ParishLimits.PersonNamePattern).WithMessage(DioceseMessages.PersonNameInvalid);
            RuleFor(input => input.AdminLastName).NotEmpty().WithMessage(DioceseMessages.LastNameRequired).MaximumLength(ParishLimits.PersonNameMaxLength).WithMessage(DioceseMessages.PersonNameInvalid).Matches(ParishLimits.PersonNamePattern).WithMessage(DioceseMessages.PersonNameInvalid);
            RuleFor(input => input.AdminGender).NotNull().WithMessage(DioceseMessages.GenderRequired).IsInEnum().WithMessage(DioceseMessages.GenderRequired);
            RuleFor(input => input.AdminEmail).NotEmpty().WithMessage(DioceseMessages.EmailRequired).MaximumLength(AuthenticationLimits.EmailMaxLength).WithMessage(DioceseMessages.EmailTooLong).EmailAddress().WithMessage(DioceseMessages.EmailInvalid);
            RuleFor(input => input.AdminPassword).NotEmpty().WithMessage(DioceseMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DioceseMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DioceseMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DioceseMessages.NewPasswordWeak);
            RuleFor(input => input.AdminConfirmPassword).Equal(input => input.AdminPassword).WithMessage(DioceseMessages.PasswordsDoNotMatch);
            RuleForEach(input => input.PastorIds).GreaterThan(0).WithMessage(DioceseMessages.PastorsInvalid);
            RuleFor(input => input.PastorIds).Must((input, pastorIds) => !input.PastorId.HasValue || !pastorIds.Contains(input.PastorId.Value)).WithMessage(DioceseMessages.ParishPriestInPastors);
            RuleFor(input => input).Must(input => input.PastorIds.Concat(input.AssociatePastorIds).Concat(input.AssistantPastorIds).Concat(input.PastorId.HasValue ? [input.PastorId.Value] : []).GroupBy(id => id).All(group => group.Count() == 1)).WithName(nameof(ParishDTO.AssociatePastorIds)).WithMessage(DioceseMessages.ClergyDuplicate);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishUpdateDTO (update): the base rules and the identifier. An update carries no administrator account (owner
    /// request 2026-11-26: it is asked for only when a parish is added).
    /// </summary>
    public class ParishUpdateDTOValidator: AbstractValidator<ParishUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ParishUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ParishBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.ParishIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishQueryDTO: the shared paging, search and sort rules and a valid vicariate filter.
    /// </summary>
    public class ParishQueryDTOValidator: AbstractValidator<ParishQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ParishQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.VicariateId).GreaterThan(0).WithMessage(DioceseMessages.ParishVicariateInvalid).When(input => input.VicariateId.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for ParishLogoDTO (the logo upload of the Add/Edit Parish form): the parish and one image, a PNG or JPEG by its signature and its
    /// extension (DioceseImageDTOValidator), at most 1 MB.
    /// </summary>
    public class ParishLogoDTOValidator: AbstractValidator<ParishLogoDTO>
    {
        /// <summary>
        /// Declares the rules of the logo upload.
        /// </summary>
        public ParishLogoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DioceseImageDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.ParishIdRequired);
            RuleFor(input => input.Image).Must(image => image is null || image.Length <= ParishLimits.LogoMaxBytes).WithMessage(DioceseMessages.LogoTooLarge);
        }
    }
}
