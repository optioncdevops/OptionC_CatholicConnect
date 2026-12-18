namespace CatholicConnect.Diocese.Infrastructure.Models.Input.LegacyDiocese
{
    /// <summary>
    /// The JSON body of the legacy CertificationPeriods/UpdateCertificationPeriodsList (UpdateCertificationPeriodsRequest), read by the Diocese API
    /// to check it before the call is forwarded unchanged (Doc/Migration/OptionCDioceseApi/Inventory/E_filelibrary_training_support.md section 21).
    /// The legacy property names are kept.
    /// </summary>
    public class LegacyCertificationPeriodSaveDTO
    {
        /// <summary>Gets or sets the period id (0 adds a period).</summary>
        public int CertificationPageID { get; set; }

        /// <summary>Gets or sets the staff member's user id.</summary>
        public int CertificationPageUserID { get; set; }

        /// <summary>Gets or sets the first year, as text.</summary>
        public string? StartYear { get; set; }

        /// <summary>Gets or sets the last year, as text.</summary>
        public string? EndYear { get; set; }
    }
}
