namespace CatholicConnect.Report.Application.Services.Report
{
    /// <summary>
    /// Implementation of ICertificateImageService for the Report microservice: reads the parish logo (Parishes/Logos) and the parish priest's signature
    /// (Users/Signatures) of a certificate row through ISharedFileReader, read-only, from the Diocese/Parish portal folder ({ApplicationFilePath:Doc_BasePath}\DPCommon).
    /// A picture never stops a certificate: like the Parish API's certificate logo, a named file that cannot be printed is logged and the certificate is printed without it.
    /// </summary>
    /// <param name="fileReader">The read-only reader of the shared folder.</param>
    /// <param name="userContext">The signed-in user of the request (its parish is logged).</param>
    /// <param name="logger">The logger of this service.</param>
    public class CertificateImageService(ISharedFileReader fileReader, UserContextData userContext, ILogger<CertificateImageService> logger): ICertificateImageService
    {
        #region GET Methods

        /// <summary>
        /// Attaches the parish logo and the parish priest's signature named by the certificate row's parish header to the row.
        /// </summary>
        /// <remarks>
        /// Purpose: The two pictures of a sacrament certificate (ParishLogo, PastorSignature), which the built-in layouts and the parish templates bind.
        /// Request Flow: ReportService.Get{X}CertificateReportAsync() -> CertificateImageService.AttachImagesAsync() -> ISharedFileReader.GetFileAsync().
        /// Validation Details: None; the file names come from the parish header of the Parish procedure, and the reader keeps only their name part.
        /// Business Logic: Each picture is read on its own. No file named: nothing is read and nothing is logged. A named file that is missing or empty is
        /// logged as a warning; an empty ApplicationFilePath:Doc_BasePath (a configuration fault, rule 0.18) is logged as an error; an unreadable folder or file
        /// is logged as a warning. In every such case the picture stays null and the certificate is printed without it.
        /// Repository Interaction: None; ISharedFileReader.GetFileAsync over SharedFilePaths.ParishLogoFolder and SharedFilePaths.UserSignatureFolder.
        /// Response Details: The row's ParishLogo and PastorSignature hold the bytes, or null.
        /// </remarks>
        /// <param name="certificate">The certificate row; its LogoFileName and PastorSignatureFileName name the files.</param>
        /// <returns>A task that completes when both pictures were read or left out.</returns>
        /// <exception cref="ArgumentException">A folder would leave the shared root (a programming fault, not caught here).</exception>
        public async Task AttachImagesAsync(CertificateBaseResult certificate)
        {
            ArgumentNullException.ThrowIfNull(certificate);
            try
            {
                certificate.ParishLogo = await fileReader.GetFileAsync(SharedFilePaths.ParishLogoFolder, certificate.LogoFileName);
                if (!string.IsNullOrWhiteSpace(certificate.LogoFileName) && certificate.ParishLogo is null)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.CertificateLogoFileMissing, certificate.LogoFileName, userContext.ParishId);
                }
            }
            catch (InvalidOperationException ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.CertificateImageFolderNotConfigured, certificate.LogoFileName, userContext.ParishId);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLogger.LogWarning(logger, ex, ReportLogMessages.CertificateImageUnreadable, certificate.LogoFileName, userContext.ParishId);
            }

            try
            {
                certificate.PastorSignature = await fileReader.GetFileAsync(SharedFilePaths.UserSignatureFolder, certificate.PastorSignatureFileName);
                if (!string.IsNullOrWhiteSpace(certificate.PastorSignatureFileName) && certificate.PastorSignature is null)
                {
                    AppLogger.LogWarning(logger, null, ReportLogMessages.CertificateSignatureFileMissing, certificate.PastorSignatureFileName, userContext.ParishId);
                }
            }
            catch (InvalidOperationException ex)
            {
                AppLogger.LogError(logger, ex, ReportLogMessages.CertificateImageFolderNotConfigured, certificate.PastorSignatureFileName, userContext.ParishId);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLogger.LogWarning(logger, ex, ReportLogMessages.CertificateImageUnreadable, certificate.PastorSignatureFileName, userContext.ParishId);
            }
        }

        #endregion GET Methods
    }
}
