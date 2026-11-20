namespace CatholicConnect.Event.API.Validators.PhotoGallery
{
    /// <summary>
    /// FluentValidation validator for EventPhotosDTO (the photo gallery upload): one to ten files, each at most 5 MB and 9 MB together (the gateway accepts at most
    /// 10 MB per request), a declared name of at most 100 characters, and a PNG, JPEG or GIF image by both its extension and its first bytes (the content type the client
    /// sends is never trusted).
    /// </summary>
    public class EventPhotosDTOValidator: AbstractValidator<EventPhotosDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public EventPhotosDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Files).Must(files => files.Count > 0).WithMessage(EventMessages.PhotosRequired).Must(files => files.Count <= PhotoGalleryLimits.FilesPerUploadMax).WithMessage(EventMessages.PhotosTooMany).Must(files => files.All(file => file.Length <= PhotoGalleryLimits.PhotoMaxBytes)).WithMessage(EventMessages.PhotoTooLarge).Must(files => files.Sum(file => file.Length) <= PhotoGalleryLimits.UploadMaxBytes).WithMessage(EventMessages.PhotosUploadTooLarge).Must(files => files.All(file => file.FileName.Length <= EventLimits.FileNameMaxLength)).WithMessage(EventMessages.EventImageNameTooLong).Must(files => files.All(file =>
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
}
