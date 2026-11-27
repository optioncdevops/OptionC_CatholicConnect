namespace CatholicConnect.ParishAcutis.API.Validators.Congregation
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of a congregation of the master (Doc/Migration/ReligiousCongregation/README.md section 5.2): the type, name,
    /// canonical right and form are required; Clerical or Lay is required for men and not allowed for women; a congregation of diocesan right needs its home diocese;
    /// the founding year is between 1000 and the current year; the lengths equal the dbo.Congregation columns. Whether the name is free in the type and the home
    /// diocese and country exist are business rules of the procedure.
    /// </summary>
    public class CongregationBaseDTOValidator: AbstractValidator<CongregationBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the congregation form.
        /// </summary>
        public CongregationBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CongregationType).Must(type => type is (byte)CongregationType.Men or (byte)CongregationType.Women).WithMessage(ParishAcutisMessages.CongregationTypeRequired);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishAcutisMessages.CongregationNameRequired).MaximumLength(CongregationLimits.NameMaxLength).WithMessage(ParishAcutisMessages.CongregationNameTooLong);
            RuleFor(input => input.Abbreviation).MaximumLength(CongregationLimits.AbbreviationMaxLength).WithMessage(ParishAcutisMessages.AbbreviationTooLong);
            RuleFor(input => input.CanonicalRight).Must(right => right is (byte)CongregationCanonicalRight.Pontifical or (byte)CongregationCanonicalRight.Diocesan).WithMessage(ParishAcutisMessages.CanonicalRightRequired);
            RuleFor(input => input.InstituteForm).Must(form => form is (byte)CongregationInstituteForm.ReligiousInstitute or (byte)CongregationInstituteForm.SocietyOfApostolicLife).WithMessage(ParishAcutisMessages.InstituteFormRequired);
            RuleFor(input => input.IsClerical).NotNull().WithMessage(ParishAcutisMessages.IsClericalRequired).When(input => input.CongregationType == (byte)CongregationType.Men);
            RuleFor(input => input.IsClerical).Null().WithMessage(ParishAcutisMessages.IsClericalNotForWomen).When(input => input.CongregationType == (byte)CongregationType.Women);
            RuleFor(input => input.HomeDioceseId).NotNull().WithMessage(ParishAcutisMessages.HomeDioceseRequired).GreaterThan(0).WithMessage(ParishAcutisMessages.HomeDioceseRequired).When(input => input.CanonicalRight == (byte)CongregationCanonicalRight.Diocesan);
            RuleFor(input => input.Founder).MaximumLength(CongregationLimits.FounderMaxLength).WithMessage(ParishAcutisMessages.FounderTooLong);
            RuleFor(input => input.FoundedPlace).MaximumLength(CongregationLimits.FoundedPlaceMaxLength).WithMessage(ParishAcutisMessages.FoundedPlaceTooLong);
            RuleFor(input => input.FoundedYear).Must(year => year >= CongregationLimits.FoundedYearMin && year <= DateTime.UtcNow.AddHours(DioceseLimits.LatestUtcOffsetHours).Year).WithMessage(ParishAcutisMessages.FoundedYearInvalid).When(input => input.FoundedYear.HasValue);
            RuleFor(input => input.Charism).MaximumLength(CongregationLimits.CharismMaxLength).WithMessage(ParishAcutisMessages.CharismTooLong);
            RuleFor(input => input.FeastDay).MaximumLength(CongregationLimits.FeastDayMaxLength).WithMessage(ParishAcutisMessages.FeastDayTooLong);
            RuleFor(input => input.GeneralateAddress).MaximumLength(CongregationLimits.AddressMaxLength).WithMessage(ParishAcutisMessages.GeneralateAddressTooLong);
            RuleFor(input => input.GeneralateCity).MaximumLength(CongregationLimits.CityMaxLength).WithMessage(ParishAcutisMessages.GeneralateCityTooLong);
            RuleFor(input => input.GeneralateCountryId).GreaterThan(0).WithMessage(ParishAcutisMessages.CountryInvalidValue).When(input => input.GeneralateCountryId is not null);
            RuleFor(input => input.Website).MaximumLength(CongregationLimits.WebsiteMaxLength).WithMessage(ParishAcutisMessages.WebsiteInvalid).Must(website => Uri.TryCreate(website, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishAcutisMessages.WebsiteInvalid).When(input => !string.IsNullOrEmpty(input.Website));
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationDTO (add): the shared rules of the congregation form.
    /// </summary>
    public class CongregationDTOValidator: AbstractValidator<CongregationDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public CongregationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class CongregationUpdateDTOValidator: AbstractValidator<CongregationUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public CongregationUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new CongregationBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.CongregationIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationQueryDTO: the shared paging, search and sort rules plus valid type and right filters.
    /// </summary>
    public class CongregationQueryDTOValidator: AbstractValidator<CongregationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public CongregationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CongregationType).Must(type => type is (byte)CongregationType.Men or (byte)CongregationType.Women).WithMessage(ParishAcutisMessages.CongregationTypeInvalid).When(input => input.CongregationType.HasValue);
            RuleFor(input => input.CanonicalRight).Must(right => right is (byte)CongregationCanonicalRight.Pontifical or (byte)CongregationCanonicalRight.Diocesan).WithMessage(ParishAcutisMessages.CanonicalRightInvalid).When(input => input.CanonicalRight.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationOptionQueryDTO: the shared paging, search and sort rules (the page size caps the options) plus a valid type.
    /// </summary>
    public class CongregationOptionQueryDTOValidator: AbstractValidator<CongregationOptionQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the options query.
        /// </summary>
        public CongregationOptionQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.CongregationType).Must(type => type is (byte)CongregationType.Men or (byte)CongregationType.Women).WithMessage(ParishAcutisMessages.CongregationTypeInvalid).When(input => input.CongregationType.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for CongregationLogoDTO (the logo upload): the congregation is given and the image is a PNG or JPEG (by its signature and
    /// extension) of at most 1 MB.
    /// </summary>
    public class CongregationLogoDTOValidator: AbstractValidator<CongregationLogoDTO>
    {
        /// <summary>
        /// Declares the rules of the logo upload.
        /// </summary>
        public CongregationLogoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishAcutisMessages.CongregationIdRequired);
            RuleFor(input => input.Image).NotNull().WithMessage(ParishAcutisMessages.LogoRequired).Must(image => image is not null && image.Length > 0).WithMessage(ParishAcutisMessages.LogoRequired).Must(image => image is not null && image.Length <= CongregationLimits.LogoMaxBytes).WithMessage(ParishAcutisMessages.LogoTooLarge).Must(image =>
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
}
