namespace CatholicConnect.JobPortal.Infrastructure.Models.Input.Invitation
{
    /// <summary>
    /// Body of TalentController.InviteToApply (PHASE.md D7-6): the person, the job of the unit and an optional plain-text note.
    /// </summary>
    public class InvitationDTO
    {
        /// <summary>
        /// Gets or sets the person's account id.
        /// </summary>
        public int SeekerId { get; set; }

        /// <summary>
        /// Gets or sets the job id (an Open job of the poster's unit).
        /// </summary>
        public int JobId { get; set; }

        /// <summary>
        /// Gets or sets the note to the person (up to InvitationLimits.MessageMaxLength characters after trimming), or null.
        /// </summary>
        public string? Message { get; set; }
    }

    /// <summary>
    /// Query of InvitationController.GetMyInvitations (phase JP7, PHASE.md D7-12): Pending only (the default) or all, and the paging (page size at most
    /// InvitationLimits.PageSizeMax). Always newest first.
    /// </summary>
    public class MyInvitationQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets a value indicating whether only the Pending invitations are listed (true by default).
        /// </summary>
        public bool PendingOnly { get; set; } = true;
    }

    /// <summary>
    /// Query of InvitationController.GetBlockedEmployers (PHASE.md D7-11): the paging of PagedQueryDTO only (page size at most InvitationLimits.PageSizeMax), its
    /// own type so that its validator applies to this action alone. Always newest first.
    /// </summary>
    public class BlockedEmployerQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// Body of InvitationController.DeclineInvitation (PHASE.md D7-11): the invitation and "Do Not Invite Me Again From This Employer".
    /// </summary>
    public class InvitationDeclineDTO
    {
        /// <summary>
        /// Gets or sets the invitation id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the employer (the unit) may no longer find, open or invite the person.
        /// </summary>
        public bool BlockEmployer { get; set; }
    }

    /// <summary>
    /// Body of InvitationController.UnblockEmployer (PHASE.md D7-11): the employer (the unit) of a block.
    /// </summary>
    public class EmployerBlockDTO
    {
        /// <summary>
        /// Gets or sets the kind of the employer (1 diocese, 2 parish, 3 organization).
        /// </summary>
        public int EmployerKind { get; set; }

        /// <summary>
        /// Gets or sets the id of the employer.
        /// </summary>
        public int EmployerId { get; set; }
    }
}
