namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// The parish logo of a sacramental certificate (decision P29): read under the service file root and sent with the certificate data, so a register user does not
    /// need the right on the parish profile to print it. Shared by the register services.
    /// </summary>
    public static class CertificateLogo
    {
        /// <summary>
        /// Reads the logo named by the parish header into the header (the bytes and the media type).
        /// </summary>
        /// <param name="fileHandler">The file handler of the service file root.</param>
        /// <param name="parish">The parish header of the certificate; its LogoFileName names the stored file, or is null when the parish has no logo.</param>
        /// <returns>False when a logo is named but its file is missing (the caller logs it and the certificate is printed without it); otherwise true.</returns>
        public static async Task<bool> AttachLogoAsync(this IFileHandlerService fileHandler, CertificateParishResult parish)
        {
            ArgumentNullException.ThrowIfNull(fileHandler);
            ArgumentNullException.ThrowIfNull(parish);
            string? logoName = parish.LogoFileName;
            byte[]? logo = logoName is null ? null : await fileHandler.GetFileAsync(ParishFilePaths.LogoFolder, logoName);
            parish.Logo = logo;
            parish.LogoContentType = logo is null ? null : string.Equals(Path.GetExtension(logoName), ParishSettingLimits.PngExtension, StringComparison.OrdinalIgnoreCase) ? ParishFilePaths.PngContentType : ParishFilePaths.JpegContentType;
            return logoName is null || logo is not null;
        }
    }
}
