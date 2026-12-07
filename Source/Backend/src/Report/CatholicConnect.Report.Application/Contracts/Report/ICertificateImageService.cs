namespace CatholicConnect.Report.Application.Contracts.Report
{
    /// <summary>
    /// Reads the pictures a sacrament certificate prints (the parish logo and the parish priest's signature) from the Diocese/Parish shared folder.
    /// </summary>
    public interface ICertificateImageService
    {
        #region GET Methods

        /// <summary>
        /// Attaches the parish logo and the parish priest's signature named by the certificate row's parish header to the row.
        /// </summary>
        /// <param name="certificate">The certificate row; its LogoFileName and PastorSignatureFileName name the files.</param>
        /// <returns>A task that completes when both pictures were read or left out (a picture that cannot be read is logged and stays null).</returns>
        Task AttachImagesAsync(CertificateBaseResult certificate);

        #endregion GET Methods
    }
}
