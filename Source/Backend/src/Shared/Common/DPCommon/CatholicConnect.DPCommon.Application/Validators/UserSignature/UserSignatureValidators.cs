namespace CatholicConnect.DPCommon.Application.Validators.UserSignature
{
    /// <summary>
    /// FluentValidation validator for UserSignatureImageDTO (the signed-in user's own signature upload): one image, at most 1 MB, a PNG or JPEG by its signature
    /// and its extension. UserSignatureDTOValidator includes it.
    /// </summary>
    public class UserSignatureImageDTOValidator: AbstractValidator<UserSignatureImageDTO>
    {
        /// <summary>
        /// Declares the rules of the image.
        /// </summary>
        public UserSignatureImageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Image).NotNull().WithMessage(DPCommonMessages.SignatureRequired).Must(image => image is { Length: > 0 }).WithMessage(DPCommonMessages.SignatureRequired).Must(image => image is not null && image.Length <= UserSignatureLimits.ImageMaxBytes).WithMessage(DPCommonMessages.SignatureTooLarge).Must(image =>
            {
                if (image is null)
                {
                    return false;
                }

                string extension = Path.GetExtension(image.FileName);
                Span<byte> header = stackalloc byte[UserSignatureLimits.ImageSignatureLength];
                using var stream = image.OpenReadStream();
                int read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
                ReadOnlySpan<byte> bytes = header[..read];
                bool isPng = bytes.StartsWith(UserSignatureLimits.PngSignature) && string.Equals(extension, UserSignatureLimits.PngExtension, StringComparison.OrdinalIgnoreCase);
                bool isJpeg = bytes.StartsWith(UserSignatureLimits.JpegSignature) && (string.Equals(extension, UserSignatureLimits.JpgExtension, StringComparison.OrdinalIgnoreCase) || string.Equals(extension, UserSignatureLimits.JpegExtension, StringComparison.OrdinalIgnoreCase));
                return isPng || isJpeg;
            }).WithMessage(DPCommonMessages.SignatureInvalidType);
        }
    }

    /// <summary>
    /// FluentValidation validator for UserSignatureDTO (the signature upload of a Staff form): the account and the image rules of UserSignatureImageDTOValidator.
    /// </summary>
    public class UserSignatureDTOValidator: AbstractValidator<UserSignatureDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public UserSignatureDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DPCommonMessages.SignatureUserInvalid);
            Include(new UserSignatureImageDTOValidator());
        }
    }
}
