namespace CatholicConnect.Congregation.Infrastructure.Models.Output.Presence
{
    /// <summary>
    /// One row of Presence/GetPresences: a diocese where the congregation is present (Congregation.usp_Portal_Manage ActionId 2).
    /// </summary>
    public class PresenceListResult
    {
        /// <summary>Gets or sets the presence identifier (dbo.CongregationPresence.Id).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the diocese.</summary>
        public int DioceseId { get; set; }

        /// <summary>Gets or sets the name of the diocese.</summary>
        public string DioceseName { get; set; } = string.Empty;

        /// <summary>Gets or sets the province of the presence, or null.</summary>
        public int? ProvinceId { get; set; }

        /// <summary>Gets or sets the name of the province, or null.</summary>
        public string? ProvinceName { get; set; }

        /// <summary>Gets or sets the arrival date, or null.</summary>
        public DateTime? ArrivedOn { get; set; }

        /// <summary>Gets or sets the status (1 Present, 2 Withdrawn).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets the end of the agreement with the diocese, or null.</summary>
        public DateTime? AgreementValidTo { get; set; }

        /// <summary>Gets or sets the number of houses of the presence.</summary>
        public int HouseCount { get; set; }

        /// <summary>Gets or sets the number of members of the presence.</summary>
        public int MemberCount { get; set; }

        /// <summary>Gets or sets the number of members away now.</summary>
        public int AwayNowCount { get; set; }
    }

    /// <summary>
    /// The answer of Presence/GetPresence: the list columns plus the details the diocese keeps (Congregation.usp_Portal_Manage ActionId 3). Read only in the portal.
    /// </summary>
    public class PresenceResult: PresenceListResult
    {
        /// <summary>Gets or sets the withdrawal date, or null.</summary>
        public DateTime? WithdrawnOn { get; set; }

        /// <summary>Gets or sets the date the agreement was signed, or null.</summary>
        public DateTime? AgreementSignedOn { get; set; }

        /// <summary>Gets or sets the contact person in the diocese, or null.</summary>
        public string? ContactName { get; set; }

        /// <summary>Gets or sets the contact e-mail, or null.</summary>
        public string? ContactEmail { get; set; }

        /// <summary>Gets or sets the contact phone, or null.</summary>
        public string? ContactPhone { get; set; }

        /// <summary>Gets or sets the notes of the diocese, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the number of open parish links.</summary>
        public int ParishCount { get; set; }
    }
}
