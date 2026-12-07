namespace CatholicConnect.Institution.Infrastructure.Models.Output.SafeEnvironment
{
    /// <summary>
    /// The safe-environment record and status of a person (Institution.usp_SafeEnvironment_Manage ActionId 4). Id is null while the person has no record (status Not Cleared).
    /// The stored file name is never returned: the copy is served by GetSafeEnvironmentFile.
    /// </summary>
    public class SafeEnvironmentResult
    {
        /// <summary>Gets or sets the record identifier, or null when the person has no record.</summary>
        public int? Id { get; set; }

        /// <summary>Gets or sets the date of the background check, or null.</summary>
        public DateTime? BackgroundCheckOn { get; set; }

        /// <summary>Gets or sets the result of the background check (1 Cleared, 2 Pending, 3 Not Cleared), or null.</summary>
        public byte? BackgroundCheckResult { get; set; }

        /// <summary>Gets or sets the training programme, or null.</summary>
        public string? TrainingProgram { get; set; }

        /// <summary>Gets or sets the date the training was completed, or null.</summary>
        public DateTime? TrainingCompletedOn { get; set; }

        /// <summary>Gets or sets the renewal date, or null.</summary>
        public DateTime? RenewalDueOn { get; set; }

        /// <summary>Gets or sets the notes, or null.</summary>
        public string? Notes { get; set; }

        /// <summary>Gets or sets the client's file name of the copy, or null.</summary>
        public string? OriginalFileName { get; set; }

        /// <summary>Gets or sets the content type of the copy, or null.</summary>
        public string? ContentType { get; set; }

        /// <summary>Gets or sets the size of the copy in bytes, or null.</summary>
        public int? SizeBytes { get; set; }

        /// <summary>Gets or sets the time of the last change (UTC), or null.</summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Gets or sets the status: 1 Compliant, 2 Due Soon, 3 Expired, 4 Not Cleared.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets a value indicating whether the person has a current staff row in the institution.</summary>
        public bool IsCurrent { get; set; }
    }

    /// <summary>
    /// The answer of an update or a delete of a staff tracking record that may carry a copy (741 ActionIds 2 and 3, 742 ActionIds 2 and 3): the outcome and the stored name of
    /// the replaced, removed or deleted copy, which the service removes.
    /// </summary>
    public class StaffTrackingWriteResult
    {
        /// <summary>Gets or sets the outcome (StaffTrackingOutcome).</summary>
        public int Result { get; set; }

        /// <summary>Gets or sets the stored name of the copy to remove, or null.</summary>
        public string? FileName { get; set; }
    }

    /// <summary>
    /// The stored copy of a staff tracking record (741 ActionId 5, 742 ActionId 6). Used by the services only; never answered as JSON.
    /// </summary>
    public class StaffTrackingFileResult
    {
        /// <summary>Gets or sets the server-chosen stored file name.</summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name (the download name).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the content type the server found at upload.</summary>
        public string ContentType { get; set; } = string.Empty;
    }
}
