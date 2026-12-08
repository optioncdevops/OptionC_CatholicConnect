namespace CatholicConnect.Institution.Infrastructure.Models.Output.StaffCredential
{
    /// <summary>
    /// A licence or certification of a person's list (Institution.usp_StaffCredential_Manage ActionId 5). The stored file name is never returned.
    /// </summary>
    public class StaffCredentialResult
    {
        /// <summary>Gets or sets the record identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the kind (1 Licence, 2 Certification, 3 Catechist).</summary>
        public byte CredentialKind { get; set; }

        /// <summary>Gets or sets the type.</summary>
        public int CredentialTypeId { get; set; }

        /// <summary>Gets or sets the name of the type.</summary>
        public string CredentialTypeName { get; set; } = string.Empty;

        /// <summary>Gets or sets the number, or null.</summary>
        public string? Number { get; set; }

        /// <summary>Gets or sets the issuing authority or state, or null.</summary>
        public string? IssuedBy { get; set; }

        /// <summary>Gets or sets the catechist level, or null.</summary>
        public string? Level { get; set; }

        /// <summary>Gets or sets the catechist hours, or null.</summary>
        public decimal? Hours { get; set; }

        /// <summary>Gets or sets the issue date, or null.</summary>
        public DateTime? IssuedOn { get; set; }

        /// <summary>Gets or sets the expiry date, or null when it does not expire.</summary>
        public DateTime? ExpiresOn { get; set; }

        /// <summary>Gets or sets the expiry status: 1 Valid, 2 Due Soon, 3 Expired.</summary>
        public byte ExpiryStatus { get; set; }

        /// <summary>Gets or sets the client's file name of the copy, or null.</summary>
        public string? OriginalFileName { get; set; }

        /// <summary>Gets or sets the content type of the copy, or null.</summary>
        public string? ContentType { get; set; }

        /// <summary>Gets or sets the size of the copy in bytes, or null.</summary>
        public int? SizeBytes { get; set; }
    }

    /// <summary>
    /// One licence or certification with its notes (Institution.usp_StaffCredential_Manage ActionId 4).
    /// </summary>
    public class StaffCredentialDetailResult: StaffCredentialResult
    {
        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// An option of a staff tracking list (an exit reason, Institution.usp_StaffExit_Manage ActionId 4): the identifier and the name. The base of CredentialTypeResult.
    /// </summary>
    public class StaffTrackingOptionResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// An active credential type (Institution.usp_StaffCredential_Manage ActionId 7).
    /// </summary>
    public class CredentialTypeResult: StaffTrackingOptionResult
    {
        /// <summary>Gets or sets the kind of the type, or null for Other (every kind).</summary>
        public byte? CredentialKind { get; set; }
    }
}
