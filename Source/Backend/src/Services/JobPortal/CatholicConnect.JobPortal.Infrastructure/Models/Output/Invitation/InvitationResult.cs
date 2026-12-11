namespace CatholicConnect.JobPortal.Infrastructure.Models.Output.Invitation
{
    /// <summary>
    /// The columns every invitation row shows (phase JP7, PHASE.md D7-12): the invitations of a person on the talent profile, and the base of Sent Invitations and
    /// My Invitations.
    /// </summary>
    public class InvitationRowResult
    {
        /// <summary>Gets or sets the invitation id.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the job id.</summary>
        public int JobId { get; set; }

        /// <summary>Gets or sets the job title.</summary>
        public string JobTitle { get; set; } = string.Empty;

        /// <summary>Gets or sets the shown status (InvitationShownStatus: 1 Pending, 2 Applied, 3 Not Interested, 4 Withdrawn, 5 Closed).</summary>
        public int Status { get; set; }

        /// <summary>Gets or sets when the invitation was sent (UTC).</summary>
        public DateTime SentAt { get; set; }
    }

    /// <summary>
    /// One row of Sent Invitations (usp_Invitation_Manage 5).
    /// </summary>
    public class SentInvitationResult: InvitationRowResult
    {
        /// <summary>Gets or sets the person's account id.</summary>
        public int SeekerId { get; set; }

        /// <summary>Gets or sets the person's name (read live).</summary>
        public string SeekerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the poster who sent it.</summary>
        public string SentByName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the person answered Not Interested (UTC), or null.</summary>
        public DateTime? AnsweredAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the unit may withdraw it (Pending, not applied).</summary>
        public bool CanWithdraw { get; set; }
    }

    /// <summary>
    /// One row of My Invitations (usp_Invitation_Manage 6); a withdrawn invitation is never listed.
    /// </summary>
    public class MyInvitationResult: InvitationRowResult
    {
        /// <summary>Gets or sets the hiring unit's name of the job.</summary>
        public string HiringName { get; set; } = string.Empty;

        /// <summary>Gets or sets the kind of the employer (the unit) that invited (1 diocese, 2 parish, 3 organization).</summary>
        public int EmployerKind { get; set; }

        /// <summary>Gets or sets the id of the employer.</summary>
        public int EmployerId { get; set; }

        /// <summary>Gets or sets the name of the employer, as it was at the invite.</summary>
        public string EmployerName { get; set; } = string.Empty;

        /// <summary>Gets or sets the plain-text note, or null.</summary>
        public string? Message { get; set; }

        /// <summary>Gets or sets a value indicating whether the person may see the job now (View Job).</summary>
        public bool CanViewJob { get; set; }

        /// <summary>Gets or sets a value indicating whether the person may answer (Pending, not applied, the job Open).</summary>
        public bool CanAnswer { get; set; }
    }

    /// <summary>
    /// One employer the person blocked (usp_Invitation_Manage 7, Blocked Employers).
    /// </summary>
    public class BlockedEmployerResult
    {
        /// <summary>Gets or sets the kind of the employer (1 diocese, 2 parish, 3 organization).</summary>
        public int EmployerKind { get; set; }

        /// <summary>Gets or sets the id of the employer.</summary>
        public int EmployerId { get; set; }

        /// <summary>Gets or sets the name of the employer, as it was at the block.</summary>
        public string EmployerName { get; set; } = string.Empty;

        /// <summary>Gets or sets when the block was made (UTC).</summary>
        public DateTime BlockedAt { get; set; }
    }
}
