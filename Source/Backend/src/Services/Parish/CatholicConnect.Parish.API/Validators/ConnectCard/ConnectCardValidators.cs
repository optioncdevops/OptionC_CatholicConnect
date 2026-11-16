namespace CatholicConnect.Parish.API.Validators.ConnectCard
{
    /// <summary>
    /// FluentValidation validator for ConnectCardBaseDTO: the name required and within its column, one to twenty distinct positive roles, both days required and
    /// Date To not before Date From, a given link within its column and an absolute http or https address, the content and the footer within their bounds, and a
    /// given background at most 2 MB with a file name that fits its column and a JPEG or PNG extension. Whether the image's bytes carry a JPEG or PNG signature is
    /// checked by the service (422); whether the name is free in the parish, the roles are ones a parish may address and the fields fit the card type are rules
    /// of the procedure.
    /// </summary>
    public class ConnectCardBaseDTOValidator: AbstractValidator<ConnectCardBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the connect card forms.
        /// </summary>
        public ConnectCardBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.ConnectCardNameRequired).MaximumLength(ConnectCardLimits.NameMaxLength).WithMessage(ParishMessages.ConnectCardNameTooLong);
            RuleFor(input => input.RoleIds).NotEmpty().WithMessage(ParishMessages.ConnectCardRolesRequired)
                .Must(roleIds => roleIds.Count <= ConnectCardLimits.RolesMax).WithMessage(ParishMessages.ConnectCardRolesTooMany)
                .Must(roleIds => roleIds.Distinct().Count() == roleIds.Count).WithMessage(ParishMessages.ConnectCardRoleInvalid);
            RuleForEach(input => input.RoleIds).GreaterThan(0).WithMessage(ParishMessages.ConnectCardRoleInvalid);
            RuleFor(input => input.DateFrom).NotNull().WithMessage(ParishMessages.ConnectCardDateFromRequired);
            RuleFor(input => input.DateTo).NotNull().WithMessage(ParishMessages.ConnectCardDateToRequired);
            RuleFor(input => input.DateTo).GreaterThanOrEqualTo(input => input.DateFrom).WithMessage(ParishMessages.ConnectCardDateToBeforeDateFrom).When(input => input.DateFrom is not null && input.DateTo is not null);
            RuleFor(input => input.Link).MaximumLength(ConnectCardLimits.LinkMaxLength).WithMessage(ParishMessages.ConnectCardLinkTooLong)
                .Must(link => Uri.TryCreate(link, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)).WithMessage(ParishMessages.ConnectCardLinkInvalid)
                .When(input => !string.IsNullOrEmpty(input.Link));
            RuleFor(input => input.Content).MaximumLength(ConnectCardLimits.ContentMaxLength).WithMessage(ParishMessages.ConnectCardContentTooLong);
            RuleFor(input => input.Footer).MaximumLength(ConnectCardLimits.FooterMaxLength).WithMessage(ParishMessages.ConnectCardFooterTooLong);
            RuleFor(input => input.Background).Must(file => file is not null && file.Length <= ConnectCardLimits.MaxImageBytes).WithMessage(ParishMessages.ConnectCardImageTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= ConnectCardLimits.OriginalFileNameMaxLength).WithMessage(ParishMessages.ConnectCardImageNameTooLong)
                .Must(file =>
                {
                    string extension = file is null ? string.Empty : Path.GetExtension(file.FileName);
                    return string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                }).WithMessage(ParishMessages.ConnectCardImageInvalid)
                .When(input => input.Background is { Length: > 0 });
        }
    }

    /// <summary>
    /// FluentValidation validator for ConnectCardDTO (add): the shared rules, the card type one of the four types, the link required for a Link Card, the content
    /// required for a Page or Quote Card and the background required for every type but the Quote Card.
    /// </summary>
    public class ConnectCardDTOValidator: AbstractValidator<ConnectCardDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public ConnectCardDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.TypeId).Must(typeId => typeId is ConnectCardLimits.PageCardTypeId or ConnectCardLimits.LinkCardTypeId or ConnectCardLimits.QuoteCardTypeId or ConnectCardLimits.GalleryCardTypeId)
                .WithMessage(ParishMessages.ConnectCardTypeRequired);
            Include(new ConnectCardBaseDTOValidator());
            RuleFor(input => input.Link).NotEmpty().WithMessage(ParishMessages.ConnectCardLinkRequired).When(input => input.TypeId == ConnectCardLimits.LinkCardTypeId);
            RuleFor(input => input.Content).NotEmpty().WithMessage(ParishMessages.ConnectCardContentRequired).Must(content => ConversionHelper.ToSafeRichText(content) is not null).WithMessage(ParishMessages.ConnectCardContentRequired)
                .When(input => input.TypeId is ConnectCardLimits.PageCardTypeId or ConnectCardLimits.QuoteCardTypeId);
            RuleFor(input => input.Background).Must(file => file is { Length: > 0 }).WithMessage(ParishMessages.ConnectCardBackgroundRequired)
                .When(input => input.TypeId != ConnectCardLimits.QuoteCardTypeId);
        }
    }

    /// <summary>
    /// FluentValidation validator for ConnectCardUpdateDTO (update): the shared rules and the identifier; the type is the row's, so the fields it needs are checked
    /// by the procedure, and the background is optional (none keeps the current one).
    /// </summary>
    public class ConnectCardUpdateDTOValidator: AbstractValidator<ConnectCardUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ConnectCardUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.ConnectCardInvalid);
            Include(new ConnectCardBaseDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ConnectCardImageDTO: the card and an image of at most 2 MB with a file name that fits its column and a JPEG or PNG
    /// extension. Whether the image's bytes carry a JPEG or PNG signature is checked by the service (422), whether the card is a Gallery Card of the caller with
    /// room for another image by the procedure.
    /// </summary>
    public class ConnectCardImageDTOValidator: AbstractValidator<ConnectCardImageDTO>
    {
        /// <summary>
        /// Declares the rules of the image upload.
        /// </summary>
        public ConnectCardImageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.CardId).GreaterThan(0).WithMessage(ParishMessages.ConnectCardInvalid);
            RuleFor(input => input.File).Must(file => file is { Length: > 0 }).WithMessage(ParishMessages.ConnectCardImageRequired)
                .Must(file => file is not null && file.Length <= ConnectCardLimits.MaxImageBytes).WithMessage(ParishMessages.ConnectCardImageTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= ConnectCardLimits.OriginalFileNameMaxLength).WithMessage(ParishMessages.ConnectCardImageNameTooLong)
                .Must(file =>
                {
                    string extension = file is null ? string.Empty : Path.GetExtension(file.FileName);
                    return string.Equals(extension, ParishSettingLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, ParishSettingLimits.JpegExtension, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(extension, ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                }).WithMessage(ParishMessages.ConnectCardImageInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ConnectCardQueryDTO: the shared paging, search and sort rules and the sort whitelist (name, dateFrom, type).
    /// </summary>
    public class ConnectCardQueryDTOValidator: AbstractValidator<ConnectCardQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ConnectCardQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(sortBy => sortBy is ConnectCardLimits.SortByName or ConnectCardLimits.SortByDateFrom or ConnectCardLimits.SortByType).WithMessage(ValidationMessages.SortByInvalid)
                .When(input => !string.IsNullOrEmpty(input.SortBy));
        }
    }
}
