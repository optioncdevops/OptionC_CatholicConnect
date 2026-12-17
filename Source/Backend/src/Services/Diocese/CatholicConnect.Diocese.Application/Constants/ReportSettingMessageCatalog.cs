namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// User-facing texts (ResultArgs.StatusMessage and validator messages) of the Administration pages Report Settings and Data Acquisition of the Diocese
    /// microservice, added after DioceseMessages was written; the older texts of those pages stay in DioceseMessages. Title Case, like the rest of the Diocese catalog.
    /// </summary>
    public static class ReportSettingMessages
    {
        /// <summary>Report Settings validation: no sacrament was chosen (the value 0).</summary>
        public const string CertificateSacramentRequired = "Sacrament Is Required.";

        /// <summary>Data Acquisition validation: the trimmed name is longer than SupportDataLimits.GeneralListNameMaxLength (a news or event category, a newsletter publication, a circular issuer or a circular category).</summary>
        public const string SupportDataListNameTooLong = "Name Must Be At Most 100 Characters.";
    }

    /// <summary>
    /// Log templates of the Administration pages Report Settings and Data Acquisition of the Diocese microservice, added after DioceseLogMessages was written.
    /// </summary>
    public static class ReportSettingLogMessages
    {
        /// <summary>A diocese template was created but its banner could not be stored, and removing the new template again failed too.</summary>
        public const string CertificateTemplateRollbackFailed = "The certificate template {TemplateId} of diocese {DioceseId} could not be removed after its banner failed to be stored";
    }
}
