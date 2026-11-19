namespace CatholicConnect.Event.API.Validators.Badge
{
    /// <summary>
    /// FluentValidation validator for BadgePeopleQueryDTO (the people table of the Badges page): the event, paging, search and sort rules of
    /// EventContentQueryDTOValidator and the role filter, 0 (all), 1 (participants) or 2 (speakers) when sent.
    /// </summary>
    public class BadgePeopleQueryDTOValidator: AbstractValidator<BadgePeopleQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public BadgePeopleQueryDTOValidator()
        {
            Include(new EventContentQueryDTOValidator());
            RuleFor(input => input.Role).InclusiveBetween(BadgeLimits.RoleAll, BadgeLimits.RoleMax).WithMessage(EventMessages.BadgeRoleInvalid).When(input => input.Role.HasValue);
        }
    }

    /// <summary>
    /// FluentValidation validator for BadgeTemplateDTO (the Add Badge Template form, decision P6-8): title 1 to 100 and text 1 to 500 after trimming, a #rrggbb colour,
    /// a font size of 12 to 48, an alignment of 1 to 3, and an optional background image of at most 1 MB with a declared name of at most 100 characters that is a PNG or
    /// JPEG image by both its extension and its first bytes. Whether the title is already used is the procedure's rule.
    /// </summary>
    public class BadgeTemplateDTOValidator: AbstractValidator<BadgeTemplateDTO>
    {
        /// <summary>
        /// Declares the rules of the template form.
        /// </summary>
        public BadgeTemplateDTOValidator()
        {
            RuleFor(input => input.Title).Must(title => title is not null && title.Trim().Length is > 0 and <= BadgeLimits.TitleMaxLength).WithMessage(EventMessages.BadgeTitleRequired);
            RuleFor(input => input.BodyText).Must(text => text is not null && text.Trim().Length is > 0 and <= BadgeLimits.BodyMaxLength).WithMessage(EventMessages.BadgeBodyRequired);
            RuleFor(input => input.TextColor).Matches(BadgeLimits.ColorPattern).WithMessage(EventMessages.BadgeColorInvalid);
            RuleFor(input => input.FontSize).InclusiveBetween(BadgeLimits.FontSizeMin, BadgeLimits.FontSizeMax).WithMessage(EventMessages.BadgeFontSizeInvalid);
            RuleFor(input => input.Alignment).InclusiveBetween(BadgeLimits.AlignmentLeft, BadgeLimits.AlignmentRight).WithMessage(EventMessages.BadgeAlignmentInvalid);
            RuleFor(input => input.Image).Cascade(CascadeMode.Stop).Must(file => file is not null && file.Length <= EventLimits.LogoMaxBytes).WithMessage(EventMessages.BadgeImageTooLarge).Must(file => file is not null && file.FileName.Length <= EventLimits.FileNameMaxLength).WithMessage(EventMessages.EventImageNameTooLong).Must(file =>
            {
                if (file is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(file.FileName);
                Span<byte> header = stackalloc byte[EventLimits.ImageSignatureLength];
                using var stream = file.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(EventLimits.PngSignature) && string.Equals(extension, EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(EventLimits.JpegSignature) && (string.Equals(extension, EventLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, EventLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(EventMessages.BadgeImageInvalidType).When(input => input.Image is { Length: > 0 });
        }
    }

    /// <summary>
    /// FluentValidation validator for BadgePrintDTO (the Print Badges button, decision P6-9): the event and the template are positive identifiers, and 1 to 200 keys,
    /// each the letter A or S followed by a number, none twice. Whether the people are of the event is the procedure's rule.
    /// </summary>
    public partial class BadgePrintDTOValidator: AbstractValidator<BadgePrintDTO>
    {
        /// <summary>
        /// Declares the rules of the print request.
        /// </summary>
        public BadgePrintDTOValidator()
        {
            RuleFor(input => input.EventId).GreaterThan(0).WithMessage(EventMessages.EventIdRequired);
            RuleFor(input => input.TemplateId).GreaterThan(0).WithMessage(EventMessages.BadgeTemplateIdInvalid);
            RuleFor(input => input.Keys).Cascade(CascadeMode.Stop).Must(keys => keys.Count is >= 1 and <= BadgeLimits.KeysMax).WithMessage(EventMessages.BadgeKeysInvalid).Must(keys => keys.All(key => key is not null && KeyFormat.IsMatch(key))).WithMessage(EventMessages.BadgeKeyInvalid).Must(keys => keys.Distinct(StringComparer.Ordinal).Count() == keys.Count).WithMessage(EventMessages.BadgeKeyDuplicate);
        }

        /// <summary>
        /// Gets the compiled pattern of a badge key (BadgeLimits.KeyPattern).
        /// </summary>
        [System.Text.RegularExpressions.GeneratedRegex(BadgeLimits.KeyPattern)]
        private static partial System.Text.RegularExpressions.Regex KeyFormat { get; }
    }
}
