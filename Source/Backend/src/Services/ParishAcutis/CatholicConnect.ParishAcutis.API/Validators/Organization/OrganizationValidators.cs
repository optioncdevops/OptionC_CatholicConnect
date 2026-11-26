namespace CatholicConnect.ParishAcutis.API.Validators.Organization
{
    /// <summary>
    /// FluentValidation validator for OrganizationQueryDTO (the Organizations list and the Organization Access Rights list): the shared paging, search and sort rules of
    /// PagedQueryDTOValidator; the lists have no filter of their own.
    /// </summary>
    public class OrganizationQueryDTOValidator: AbstractValidator<OrganizationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public OrganizationQueryDTOValidator()
        {
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation rules shared by the add and the edit of an organisation: Donor's rules (the Donor OrganizationBaseDTOValidator) with Donor's texts
    /// (OrganizationMessages) and the column sizes of dbo.Organizations (OrganizationLimits). Whether the state and country exist is checked by the procedure (outcome 12).
    /// </summary>
    public class OrganizationBaseDTOValidator: AbstractValidator<OrganizationBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the organisation form.
        /// </summary>
        public OrganizationBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrganizationName).NotEmpty().WithMessage(OrganizationMessages.NameRequired).MaximumLength(OrganizationLimits.NameMaxLength).WithMessage(OrganizationMessages.NameTooLong);
            RuleFor(input => input.Address).NotEmpty().WithMessage(OrganizationMessages.AddressRequired).MaximumLength(OrganizationLimits.AddressMaxLength).WithMessage(OrganizationMessages.AddressTooLong);
            RuleFor(input => input.City).NotEmpty().WithMessage(OrganizationMessages.CityRequired).MaximumLength(OrganizationLimits.CityMaxLength).WithMessage(OrganizationMessages.CityTooLong).Matches(OrganizationLimits.NoDigitsPattern).WithMessage(OrganizationMessages.CityNoDigits);
            RuleFor(input => input.State).NotEmpty().WithMessage(OrganizationMessages.StateRequired).Length(OrganizationLimits.StateLength).WithMessage(OrganizationMessages.StateRequired);
            RuleFor(input => input.ZipCode).NotEmpty().WithMessage(OrganizationMessages.ZipCodeRequired).Matches(OrganizationLimits.ZipCodePattern).WithMessage(OrganizationMessages.ZipCodeInvalid);
            RuleFor(input => input.Country).NotEmpty().WithMessage(OrganizationMessages.CountryRequired).MaximumLength(OrganizationLimits.CountryMaxLength).WithMessage(OrganizationMessages.CountryTooLong);
            RuleFor(input => input.PhoneNumber).NotEmpty().WithMessage(OrganizationMessages.PhoneNumberRequired).Matches(OrganizationLimits.PhonePattern).WithMessage(OrganizationMessages.PhoneNumberInvalid);
            RuleFor(input => input.Fax).NotEmpty().WithMessage(OrganizationMessages.FaxRequired).Matches(OrganizationLimits.PhonePattern).WithMessage(OrganizationMessages.FaxInvalid);
            RuleFor(input => input.DmsStartDate).NotNull().WithMessage(OrganizationMessages.StartDateRequired);
            RuleFor(input => input.DmsEndDate).NotNull().WithMessage(OrganizationMessages.EndDateRequired).GreaterThanOrEqualTo(input => input.DmsStartDate).WithMessage(OrganizationMessages.EndDateBeforeStartDate).When(input => input.DmsStartDate.HasValue, ApplyConditionTo.CurrentValidator);
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationCreateDTO (add): the shared rules, a start date that is not before today, the organisation e-mail and the first Admin's
    /// password with Donor's password rule (the account signs in to Donor).
    /// </summary>
    public class OrganizationCreateDTOValidator: AbstractValidator<OrganizationCreateDTO>
    {
        /// <summary>
        /// Declares the rules of the add.
        /// </summary>
        public OrganizationCreateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new OrganizationBaseDTOValidator());
            RuleFor(input => input.DmsStartDate).GreaterThanOrEqualTo(_ => DateTime.Today).WithMessage(OrganizationMessages.StartDateInPast).When(input => input.DmsStartDate.HasValue);
            RuleFor(input => input.Email).NotEmpty().WithMessage(OrganizationMessages.EmailRequired).MaximumLength(OrganizationLimits.EmailMaxLength).WithMessage(OrganizationMessages.EmailTooLong).Matches(OrganizationLimits.EmailPattern).WithMessage(OrganizationMessages.EmailInvalid);
            RuleFor(input => input.AdminPassword).NotEmpty().WithMessage(OrganizationMessages.PasswordRequired).MinimumLength(OrganizationLimits.PasswordMinLength).WithMessage(OrganizationMessages.PasswordTooShort).MaximumLength(OrganizationLimits.PasswordMaxLength).WithMessage(OrganizationMessages.PasswordTooLong).Matches(OrganizationLimits.PasswordPattern).WithMessage(OrganizationMessages.PasswordWeak);
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationUpdateDTO (edit): a positive organisation id and the shared rules.
    /// </summary>
    public class OrganizationUpdateDTOValidator: AbstractValidator<OrganizationUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit.
        /// </summary>
        public OrganizationUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(OrganizationMessages.OrganizationRequired);
            Include(new OrganizationBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationLogoDTO (the logo upload): a positive organisation id and a PNG or JPEG image (checked by its content and its extension)
    /// of at most 1 MB, the Acutis portal's logo rule (as CongregationLogoDTOValidator).
    /// </summary>
    public class OrganizationLogoDTOValidator: AbstractValidator<OrganizationLogoDTO>
    {
        /// <summary>
        /// Declares the rules of the logo upload.
        /// </summary>
        public OrganizationLogoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.OrganizationId).GreaterThan(0).WithMessage(OrganizationMessages.OrganizationRequired);
            RuleFor(input => input.Image).NotNull().WithMessage(ParishAcutisMessages.LogoRequired).Must(image => image is not null && image.Length > 0).WithMessage(ParishAcutisMessages.LogoRequired).Must(image => image is not null && image.Length <= OrganizationLimits.LogoMaxBytes).WithMessage(ParishAcutisMessages.LogoTooLarge).Must(image =>
            {
                if (image is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(image.FileName);
                Span<byte> header = stackalloc byte[UserLimits.PhotoSignatureLength];
                using var stream = image.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(UserLimits.PngSignature) && string.Equals(extension, UserLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(UserLimits.JpegSignature) && (string.Equals(extension, UserLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, UserLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(ParishAcutisMessages.LogoInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for OrganizationAccessDTO (the access-rights save): 1 to 100 rows, each organisation once, each id positive.
    /// </summary>
    public class OrganizationAccessDTOValidator: AbstractValidator<OrganizationAccessDTO>
    {
        /// <summary>
        /// Declares the rules of the access-rights save.
        /// </summary>
        public OrganizationAccessDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Items).NotNull().WithMessage(OrganizationMessages.AccessItemsRequired).Must(items => items.Count >= OrganizationLimits.AccessItemsMin).WithMessage(OrganizationMessages.AccessItemsRequired).Must(items => items.Count <= OrganizationLimits.AccessItemsMax).WithMessage(OrganizationMessages.AccessItemsTooMany).Must(items => items.Select(item => item.OrganizationId).Distinct().Count() == items.Count).WithMessage(OrganizationMessages.AccessItemsDuplicate);
            RuleForEach(input => input.Items).ChildRules(item => item.RuleFor(row => row.OrganizationId).GreaterThan(0).WithMessage(OrganizationMessages.OrganizationRequired));
        }
    }
}
