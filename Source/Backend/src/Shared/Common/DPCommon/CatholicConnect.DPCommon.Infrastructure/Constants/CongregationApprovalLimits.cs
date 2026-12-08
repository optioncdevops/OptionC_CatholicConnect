namespace CatholicConnect.DPCommon.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Diocese Approvals inbox (phase RC8, decision RC19): the column sizes of the decision the API checks before the procedure.
    /// </summary>
    public static class CongregationApprovalLimits
    {
        /// <summary>The longest approval or decline note (dbo.CongregationAssignment.ApprovalNote, dbo.CongregationParish.ApprovalNote, nvarchar(1000)).</summary>
        public const int ApprovalNoteMaxLength = 1000;
    }

    /// <summary>
    /// The kind of an item of the Approvals inbox (@ItemKind of dbo.usp_CongregationApproval_Manage).
    /// </summary>
    public enum CongregationApprovalItemKind: byte
    {
        /// <summary>An assignment of kind 3, 4 or 5 (dbo.CongregationAssignment).</summary>
        Assignment = 1,

        /// <summary>A Serves In or Entrusted parish link (dbo.CongregationParish).</summary>
        ParishLink = 2
    }

    /// <summary>
    /// The approval status of a proposed item (ApprovalStatus of dbo.CongregationAssignment and dbo.CongregationParish, script 390 of phase RC7); NULL on the row means no
    /// approval needed.
    /// </summary>
    public enum CongregationApprovalStatus: byte
    {
        /// <summary>Proposed from the Congregation portal, waiting for the diocese.</summary>
        Pending = 1,

        /// <summary>Approved by the diocese.</summary>
        Approved = 2,

        /// <summary>Declined by the diocese (with a note).</summary>
        Declined = 3
    }

    /// <summary>
    /// The outcome of an approve or a decline (the Result of dbo.usp_CongregationApproval_Manage ActionIds 3 and 4).
    /// </summary>
    public enum CongregationApprovalOutcome
    {
        /// <summary>Approving a kind 2 Institution assignment would give the member a second current staff row with the same job role in the institution (-3, version 5 of the
        /// procedure, script 642).</summary>
        JobRoleHeld = -3,

        /// <summary>The decline note is missing (-2).</summary>
        NoteRequired = -2,

        /// <summary>The item is no longer Pending (-1).</summary>
        NotPending = -1,

        /// <summary>No item of the diocese and type with an approval status has the identifier (0).</summary>
        NotFound = 0,

        /// <summary>The decision was saved (1).</summary>
        Done = 1
    }

    /// <summary>
    /// The kind of record the read-only switch is asked about (@ItemKind of dbo.usp_CongregationPresence_PortalManaged, decision RC20).
    /// </summary>
    public enum CongregationPortalItemKind: byte
    {
        /// <summary>A presence (dbo.CongregationPresence.Id), for an insert under it.</summary>
        Presence = 1,

        /// <summary>A house (dbo.CongregationHouse.Id).</summary>
        House = 2,

        /// <summary>A member (dbo.CongregationMember.Id), also for an insert under the member.</summary>
        Member = 3,

        /// <summary>An assignment (dbo.CongregationAssignment.Id).</summary>
        Assignment = 4,

        /// <summary>An absence (dbo.CongregationAbsence.Id).</summary>
        Absence = 5,

        /// <summary>A work: a live kind 3 institution of the register (dbo.Institution.Id, script 812; before IN1 a dbo.CongregationWork row).</summary>
        Work = 6
    }
}
