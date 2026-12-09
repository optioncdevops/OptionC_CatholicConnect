namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the certificate requests (Parish.CertificateRequest, Parish.CertificateRequestItem, script 853), shared by the validators and the repository.
    /// </summary>
    public static class CertificateRequestLimits
    {
        /// <summary>The longest purpose of a request (nvarchar(200)).</summary>
        public const int PurposeMaxLength = 200;

        /// <summary>The longest remarks of a request (nvarchar(500)).</summary>
        public const int RemarksMaxLength = 500;

        /// <summary>The longest note of a decision or a reissue (nvarchar(500)).</summary>
        public const int NoteMaxLength = 500;

        /// <summary>The most certificates one request may ask for.</summary>
        public const int MaxItems = 10;
    }
}
