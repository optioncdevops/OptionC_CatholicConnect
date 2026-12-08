namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Applicant
{
    /// <summary>
    /// Query of ApplicantController.GetApplicants (PHASE.md D5-3): the job, the filters, the paging (page size at most HiringLimits.PageSizeMax), the name search
    /// (Search, 1 to 100) and the sort (SortBy "1" newest, "2" oldest, "3" name, "4" status; none = "1").
    /// </summary>
    public class ApplicantQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the job.
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets the status filter (ApplicationStatus 1 to 5), or null for the active ones (1 to 4).
        /// </summary>
        public int? Status { get; set; }

        /// <summary>
        /// Gets or sets the "not qualified" filter: true only the not qualified, false only the others, null both.
        /// </summary>
        public bool? NotQualified { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether only the applications not yet opened are listed.
        /// </summary>
        public bool? NotViewed { get; set; }
    }

    /// <summary>
    /// Input DTO of ApplicantController.AddApplicantNote (PHASE.md D5-7): the application and the note (1 to HiringLimits.NoteMaxLength characters).
    /// </summary>
    public class ApplicantNoteDTO: ApplicationRefDTO
    {
        /// <summary>
        /// Gets or sets the note (plain text), or null.
        /// </summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// Input DTO of ApplicantController.ChangeApplicantStatus (PHASE.md D5-5, D5-6): the application, the status the poster saw, the new status (2 to 4) and an
    /// optional note.
    /// </summary>
    public class ApplicantStatusDTO: ApplicantNoteDTO
    {
        /// <summary>
        /// Gets or sets the status the poster saw (ApplicationStatus); a different current status answers 409.
        /// </summary>
        public int ExpectedStatus { get; set; }

        /// <summary>
        /// Gets or sets the new status (2 Shortlisted, 3 Selected, 4 Not Selected).
        /// </summary>
        public int NewStatus { get; set; }
    }
}
