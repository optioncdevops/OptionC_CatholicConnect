namespace CatholicConnect.Diocese.Infrastructure.Models.Output.LegacyDiocese
{
    /// <summary>
    /// The outcome of an allowed legacy call: where on the legacy API the call goes and as which legacy diocese and user. It stays on the
    /// server: LegacyDioceseForwarder uses it and never sends it to the browser.
    /// </summary>
    public class LegacyForwardResult
    {
        /// <summary>Gets or sets the legacy route the call is sent to, "/api/v1/{Controller}/{Action}".</summary>
        public string LegacyPath { get; set; } = string.Empty;

        /// <summary>Gets or sets the allowed endpoint, "{Controller}/{Action}" (a key of LegacyDioceseEndpoints.All); LegacyWriteGuard checks the body of a write by it.</summary>
        public string Endpoint { get; set; } = string.Empty;

        /// <summary>Gets or sets the legacy identity of the signed-in user's diocese (dbo.LegacyDioceseXref and the account's own dbo.LegacyUserXref login, owner decision O17; was dbo.Diocese.LegacyDioceseId and LegacyUserId, owner decision O15).</summary>
        public LegacyDioceseLinkResult Link { get; set; } = new();

        /// <summary>
        /// Gets or sets the success message the caller gets in place of the legacy one, set by LegacyWriteGuard when the legacy text names the wrong
        /// outcome ("Updated successfully." for FileLibrary/SaveFile with an existing Id and for CertificationPeriods/UpdateCertificationPeriodsList,
        /// which the legacy API answers "Saved Successfully."); null when the legacy text is mapped to the catalog as it is.
        /// </summary>
        public string? SuccessMessage { get; set; }
    }
}
