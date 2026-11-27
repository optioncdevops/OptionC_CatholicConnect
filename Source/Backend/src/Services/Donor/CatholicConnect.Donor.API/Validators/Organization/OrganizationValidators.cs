namespace CatholicConnect.Donor.API.Validators.Organization
{
    /// <summary>
    /// FluentValidation validator for OrganizationBaseDTO, the fields a create and an update share (legacy add-organization.js, now on the
    /// server): name (250), address (300) and city (100, no digits) required, a 2-letter state abbreviation, a zip code of 5 digits or zip+4, a country
    /// name (50), phone and fax of 10 digits (fax required, legacy), start and end date required, the end not before the start. The state and
    /// country are checked against the look-up lists by the procedure.
    /// </summary>
    public class OrganizationBaseDTOValidator: AbstractValidator<OrganizationBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the organisation form.
        /// </summary>
        public OrganizationBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrganizationName).NotEmpty().WithMessage(DonorMessages.OrganizationNameRequired).MaximumLength(OrganizationLimits.NameMaxLength).WithMessage(DonorMessages.OrganizationNameTooLong);
            RuleFor(input => input.Address).NotEmpty().WithMessage(DonorMessages.AddressRequired).MaximumLength(OrganizationLimits.AddressMaxLength).WithMessage(DonorMessages.OrganizationAddressTooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(DonorMessages.CityRequired).MaximumLength(OrganizationLimits.CityMaxLength).WithMessage(DonorMessages.OrganizationCityTooLong).Matches(AuthenticationLimits.NoDigitsPattern).WithMessage(DonorMessages.CityNoDigits);
            RuleFor(input => input.State).NotEmpty().WithMessage(DonorMessages.StateRequired).Length(OrganizationLimits.StateLength).WithMessage(DonorMessages.StateRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(DonorMessages.ZipCodeRequired).Matches(ProfileLimits.ZipCodePattern).WithMessage(DonorMessages.ZipCodeInvalid);
            RuleFor(input => input.Country).NotEmpty().WithMessage(DonorMessages.CountryRequired).MaximumLength(OrganizationLimits.CountryMaxLength).WithMessage(DonorMessages.CountryTooLong);
            RuleFor(input => input.PhoneNumber).NotEmpty().WithMessage(DonorMessages.PhoneNumberRequired).Matches(ProfileLimits.PhonePattern).WithMessage(DonorMessages.PhoneNumberInvalid);
            RuleFor(input => input.Fax).NotEmpty().WithMessage(DonorMessages.FaxRequired).Matches(ProfileLimits.PhonePattern).WithMessage(DonorMessages.FaxInvalid);
            RuleFor(input => input.DmsStartDate).NotNull().WithMessage(DonorMessages.StartDateRequired);
            RuleFor(input => input.DmsEndDate).NotNull().WithMessage(DonorMessages.EndDateRequired).GreaterThanOrEqualTo(input => input.DmsStartDate).WithMessage(DonorMessages.EndDateBeforeStartDate).When(input => input.DmsStartDate.HasValue, ApplyConditionTo.CurrentValidator);
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationCreateDTO: the shared rules, a start date not before today (server clock, legacy), the
    /// organisation e-mail (50) and the first Admin's password (the strength rule of the Donor app).
    /// </summary>
    public class OrganizationCreateDTOValidator: AbstractValidator<OrganizationCreateDTO>
    {
        /// <summary>
        /// Declares the rules of Add Organization.
        /// </summary>
        public OrganizationCreateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new OrganizationBaseDTOValidator());
            RuleFor(input => input.DmsStartDate).GreaterThanOrEqualTo(_ => DateTime.Today).WithMessage(DonorMessages.StartDateInPast).When(input => input.DmsStartDate.HasValue);
            RuleFor(input => input.Email).NotEmpty().WithMessage(DonorMessages.EmailRequired).MaximumLength(OrganizationLimits.EmailMaxLength).WithMessage(DonorMessages.EmailTooLong).Matches(AuthenticationLimits.EmailPattern).WithMessage(DonorMessages.EmailInvalid);
            RuleFor(input => input.AdminPassword).NotEmpty().WithMessage(DonorMessages.PasswordRequired).MinimumLength(AuthenticationLimits.PasswordMinLength).WithMessage(DonorMessages.NewPasswordTooShort).MaximumLength(AuthenticationLimits.PasswordMaxLength).WithMessage(DonorMessages.PasswordTooLong).Matches(AuthenticationLimits.PasswordPattern).WithMessage(DonorMessages.NewPasswordWeak);
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationUpdateDTO: an organisation id greater than zero and the shared rules (an existing licence may
    /// keep a start date in the past).
    /// </summary>
    public class OrganizationUpdateDTOValidator: AbstractValidator<OrganizationUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of Edit Organization.
        /// </summary>
        public OrganizationUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
            Include(new OrganizationBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationQueryDTO: the shared paging, search and sort rules (the procedure maps sortBy name, id or
    /// endDate and falls back to the name for anything else).
    /// </summary>
    public class OrganizationQueryDTOValidator: AbstractValidator<OrganizationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the organisation list queries.
        /// </summary>
        public OrganizationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationAccessDTO: 1 to 100 rows, each with an organisation id greater than zero and its
    /// Donor and Event access switches (booleans, false when left out), no organisation twice.
    /// </summary>
    public class OrganizationAccessDTOValidator: AbstractValidator<OrganizationAccessDTO>
    {
        /// <summary>
        /// Declares the rules of an organisation access-rights save.
        /// </summary>
        public OrganizationAccessDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Items).NotNull().WithMessage(DonorMessages.AccessItemsRequired).Must(items => items.Count >= DirectoryLimits.AccessItemsMin).WithMessage(DonorMessages.AccessItemsRequired).Must(items => items.Count <= DirectoryLimits.AccessItemsMax).WithMessage(DonorMessages.AccessItemsTooMany).Must(items => items.Select(item => item.OrganizationId).Distinct().Count() == items.Count).WithMessage(DonorMessages.AccessItemsDuplicate);
            RuleForEach(input => input.Items).ChildRules(item => item.RuleFor(row => row.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired));
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationLogoDTO: an organisation id greater than zero and the image rules of ImageUploadDTOValidator.
    /// </summary>
    public class OrganizationLogoDTOValidator: AbstractValidator<OrganizationLogoDTO>
    {
        /// <summary>
        /// Declares the rules of a logo upload.
        /// </summary>
        public OrganizationLogoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(DonorMessages.OrganizationRequired);
            Include(new ImageUploadDTOValidator());
        }
    }
}
