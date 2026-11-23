namespace CatholicConnect.Event.API.Validators.EventFile
{
    /// <summary>
    /// FluentValidation validator for EventImagesDTO (the cover image upload): one to ten files, each at most 2 MB, a declared name of at most 100
    /// characters, and a PNG, JPEG or GIF image by both its extension and its first bytes (the content type the client sends is never trusted).
    /// </summary>
    public class EventImagesDTOValidator: AbstractValidator<EventImagesDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public EventImagesDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Files).Must(files => files.Count > 0).WithMessage(EventMessages.EventImagesRequired).Must(files => files.Count <= EventLimits.ImagesMax).WithMessage(EventMessages.EventImagesTooMany).Must(files => files.All(file => file.Length <= EventLimits.ImageMaxBytes)).WithMessage(EventMessages.EventImageTooLarge).Must(files => files.All(file => file.FileName.Length <= EventLimits.FileNameMaxLength)).WithMessage(EventMessages.EventImageNameTooLong).Must(files => files.All(file =>
            {
                string extension = Path.GetExtension(file.FileName);
                Span<byte> header = stackalloc byte[EventLimits.ImageSignatureLength];
                using var stream = file.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(EventLimits.PngSignature) && string.Equals(extension, EventLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(EventLimits.JpegSignature) && (string.Equals(extension, EventLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, EventLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                bool isGif = (bytes.StartsWith(EventLimits.Gif87aSignature) || bytes.StartsWith(EventLimits.Gif89aSignature)) && string.Equals(extension, EventLimits.GifExtension, StringComparison.OrdinalIgnoreCase);
                return isPng || isJpeg || isGif;
            })).WithMessage(EventMessages.EventImageInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventLogoDTO (the organizer logo upload): a file is sent, at most 1 MB, a declared name of at most 100 characters, and
    /// a PNG, JPEG or GIF image by both its extension and its first bytes.
    /// </summary>
    public class EventLogoDTOValidator: AbstractValidator<EventLogoDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public EventLogoDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.File).NotNull().WithMessage(EventMessages.EventLogoRequired).Must(file => file is not null && file.Length <= EventLimits.LogoMaxBytes).WithMessage(EventMessages.EventLogoTooLarge).Must(file => file is not null && file.FileName.Length <= EventLimits.FileNameMaxLength).WithMessage(EventMessages.EventImageNameTooLong).Must(file =>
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
                bool isGif = (bytes.StartsWith(EventLimits.Gif87aSignature) || bytes.StartsWith(EventLimits.Gif89aSignature)) && string.Equals(extension, EventLimits.GifExtension, StringComparison.OrdinalIgnoreCase);
                return isPng || isJpeg || isGif;
            }).WithMessage(EventMessages.EventImageInvalidType);
        }
    }
}
