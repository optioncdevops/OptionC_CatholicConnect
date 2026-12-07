namespace CatholicConnect.Institution.Infrastructure.Models.Input.StaffCredential
{
    /// <summary>
    /// The described fields of a licence or certification (Institution.StaffCredential, script 739): the type, number, issuer, catechist level and hours, dates and notes.
    /// Shared by the add, the update and the stored record.
    /// </summary>
    public class StaffCredentialFieldsDTO
    {
        /// <summary>Gets or sets the credential type (Institution.CredentialType.Id): a type of the record's kind or Other.</summary>
        public int CredentialTypeId { get; set; }

        /// <summary>Gets or sets the licence or certificate number, or null.</summary>
        public string? Number { get; set; }

        /// <summary>Gets or sets the issuing authority or state, or null.</summary>
        public string? IssuedBy { get; set; }

        /// <summary>Gets or sets the catechist level, or null.</summary>
        public string? Level { get; set; }

        /// <summary>Gets or sets the catechist hours, or null.</summary>
        public decimal? Hours { get; set; }

        /// <summary>Gets or sets the issue date, or null; not in the future.</summary>
        public DateTime? IssuedOn { get; set; }

        /// <summary>Gets or sets the expiry (renewal due) date, or null when it does not expire; not before the issue date.</summary>
        public DateTime? ExpiresOn { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The multipart body of StaffCredentialController.SaveStaffCredential: the staff row of the person, the kind, the described fields and an optional copy.
    /// Checked by StaffCredentialDTOValidator.
    /// </summary>
    public class StaffCredentialDTO: StaffCredentialFieldsDTO
    {
        /// <summary>Gets or sets any live staff row (dbo.InstitutionStaff.Id) of the person in the token's institution.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the kind (CredentialKind: 1 Licence, 2 Certification, 3 Catechist); fixed once saved.</summary>
        public byte CredentialKind { get; set; }

        /// <summary>Gets or sets the uploaded copy, or null.</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// The multipart body of StaffCredentialController.UpdateStaffCredential: the record, the described fields (the kind is kept), an optional new copy and RemoveFile.
    /// Checked by StaffCredentialUpdateDTOValidator.
    /// </summary>
    public class StaffCredentialUpdateDTO: StaffCredentialFieldsDTO
    {
        /// <summary>Gets or sets the record (Institution.StaffCredential.Id) of the token's institution.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the new copy, or null to keep (or remove) the present one.</summary>
        public IFormFile? File { get; set; }

        /// <summary>Gets or sets a value indicating whether the present copy is removed (ignored when a new copy is sent).</summary>
        public bool RemoveFile { get; set; }
    }

    /// <summary>
    /// The row the service writes after storing the copy (Institution.usp_StaffCredential_Manage ActionIds 1 and 2). Never bound from a request.
    /// </summary>
    public class StaffCredentialRecordDTO: StaffCredentialFieldsDTO
    {
        /// <summary>Gets or sets the record (update), or 0 (insert).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the staff row of the person (insert), or 0 (update).</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the kind (insert only).</summary>
        public byte CredentialKind { get; set; }

        /// <summary>Gets or sets the newly stored copy, or null.</summary>
        public StaffTrackingCopyDTO? Copy { get; set; }

        /// <summary>Gets or sets a value indicating whether the present copy is removed (update only).</summary>
        public bool RemoveFile { get; set; }
    }

    /// <summary>
    /// The query of a person's licences and certifications: the shared paging, search (prefix of the type or the number) and sort (type, number, issuedOn, expiresOn), the
    /// person's staff row and the optional kind. Bound from the query string of StaffCredentialController.GetStaffCredentials.
    /// </summary>
    public class StaffCredentialQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets any live staff row of the person.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the kind filter, or null for every kind.</summary>
        public byte? CredentialKind { get; set; }
    }
}
