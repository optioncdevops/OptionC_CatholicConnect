namespace CatholicConnect.Institution.Infrastructure.Models.Input.SafeEnvironment
{
    /// <summary>
    /// The described fields of a safe-environment record (dbo.InstitutionSafeEnvironment, script 838): the background check, the training, the renewal date and the notes.
    /// Shared by the add, the update and the stored record.
    /// </summary>
    public class SafeEnvironmentFieldsDTO
    {
        /// <summary>Gets or sets the date of the background check, or null; not in the future.</summary>
        public DateTime? BackgroundCheckOn { get; set; }

        /// <summary>Gets or sets the result of the background check (BackgroundCheckResult: 1 Cleared, 2 Pending, 3 Not Cleared), or null.</summary>
        public byte? BackgroundCheckResult { get; set; }

        /// <summary>Gets or sets the training programme (for example the diocese's safe-environment course), or null.</summary>
        public string? TrainingProgram { get; set; }

        /// <summary>Gets or sets the date the training was completed, or null; not in the future.</summary>
        public DateTime? TrainingCompletedOn { get; set; }

        /// <summary>Gets or sets the date the record must be renewed, or null; not before the training date.</summary>
        public DateTime? RenewalDueOn { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// The multipart body of SafeEnvironmentController.SaveSafeEnvironment: the staff row of the person, the described fields and an optional copy (PDF, JPEG or PNG of at
    /// most 5 MB). Checked by SafeEnvironmentDTOValidator.
    /// </summary>
    public class SafeEnvironmentDTO: SafeEnvironmentFieldsDTO
    {
        /// <summary>Gets or sets any live staff row (dbo.InstitutionStaff.Id) of the person in the token's institution.</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the uploaded copy, or null; its client name is only shown, never used as a path.</summary>
        public IFormFile? File { get; set; }
    }

    /// <summary>
    /// The multipart body of SafeEnvironmentController.UpdateSafeEnvironment: the record, the described fields, an optional new copy (it replaces the old one) and RemoveFile.
    /// Checked by SafeEnvironmentUpdateDTOValidator.
    /// </summary>
    public class SafeEnvironmentUpdateDTO: SafeEnvironmentFieldsDTO
    {
        /// <summary>Gets or sets the record (dbo.InstitutionSafeEnvironment.Id) of the token's institution.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the new copy, or null to keep (or remove) the present one.</summary>
        public IFormFile? File { get; set; }

        /// <summary>Gets or sets a value indicating whether the present copy is removed (ignored when a new copy is sent).</summary>
        public bool RemoveFile { get; set; }
    }

    /// <summary>
    /// The row the service writes after storing the copy (Institution.usp_SafeEnvironment_Manage ActionIds 1 and 2): the described fields, the record or staff row, the stored
    /// copy and RemoveFile. Never bound from a request.
    /// </summary>
    public class SafeEnvironmentRecordDTO: SafeEnvironmentFieldsDTO
    {
        /// <summary>Gets or sets the record (update), or 0 (insert).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the staff row of the person (insert), or 0 (update).</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the newly stored copy, or null.</summary>
        public StaffTrackingCopyDTO? Copy { get; set; }

        /// <summary>Gets or sets a value indicating whether the present copy is removed (update only).</summary>
        public bool RemoveFile { get; set; }
    }

    /// <summary>
    /// A copy the service has stored under a server-chosen name (staff tracking records, phase IN5): the stored name, the client's name, the checked content type and the size.
    /// Never bound from a request.
    /// </summary>
    public class StaffTrackingCopyDTO
    {
        /// <summary>Gets or sets the server-chosen stored file name.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name (without folder).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type found from the extension and the first bytes.</summary>
        public string ContentType { get; set; } = string.Empty;

        /// <summary>Gets or sets the size in bytes.</summary>
        public int SizeBytes { get; set; }
    }
}
