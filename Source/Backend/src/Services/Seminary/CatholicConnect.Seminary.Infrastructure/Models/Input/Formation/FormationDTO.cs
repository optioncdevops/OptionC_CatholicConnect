namespace CatholicConnect.Seminary.Infrastructure.Models.Input.Formation
{
    /// <summary>
    /// The formation grid: paging, search, sort and the stage, Formator, year level and pending-proposal filters.
    /// </summary>
    public class FormationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the stage filter (1 to 5), or null for all.</summary>
        public byte? StageId { get; set; }

        /// <summary>Gets or sets the Formator filter (Seminary.Staff), or null for all.</summary>
        public int? FormatorStaffId { get; set; }

        /// <summary>Gets or sets the year level filter, or null for all.</summary>
        public int? YearLevelId { get; set; }

        /// <summary>Gets or sets a value indicating whether only the seminarians with a pending proposal are listed.</summary>
        public bool PendingOnly { get; set; }
    }

    /// <summary>
    /// The pending proposals: paging, search and sort (ProposedAt, Name, EffectiveDate).
    /// </summary>
    public class ProposalQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// A seminarian and a stage: the checks of a move (Propose Next Stage, read from the query string) and the base of every move.
    /// </summary>
    public class ProposalChecksQueryDTO
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the stage he moves, or would move, to (1 to 4).</summary>
        public byte StageId { get; set; }
    }

    /// <summary>
    /// A move of a seminarian to a stage: who and the stage (ProposalChecksQueryDTO), its year level and the day it starts.
    /// </summary>
    public class StageMoveDTO: ProposalChecksQueryDTO
    {
        /// <summary>Gets or sets the year level in the new stage, or null.</summary>
        public int? YearLevelId { get; set; }

        /// <summary>Gets or sets the day the new stage starts.</summary>
        public DateTime EffectiveDate { get; set; }
    }

    /// <summary>
    /// Propose Next Stage (his Formator or an Admin): the move and a note for the deciding Admin.
    /// </summary>
    public class ProposeStageDTO: StageMoveDTO
    {
        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// An out-of-order stage change (Formation Decisions group): the move, the reason and the sponsor's approval it needs.
    /// </summary>
    public class SkipStageDTO: StageMoveDTO
    {
        /// <summary>Gets or sets the reason.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets who gave the sponsor's approval (name and office).</summary>
        public string SponsorApprovedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the day of the sponsor's approval.</summary>
        public DateTime SponsorApprovedOn { get; set; }
    }

    /// <summary>
    /// Approve a pending proposal (Formation Decisions group).
    /// </summary>
    public class ProposalDecisionDTO
    {
        /// <summary>Gets or sets the proposal (Seminary.StageRecord).</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Reject a pending proposal (Formation Decisions group) with a reason.
    /// </summary>
    public class RejectProposalDTO: ProposalDecisionDTO
    {
        /// <summary>Gets or sets the reason.</summary>
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>
    /// Assign a Formator to one or more seminarians (Formation Decisions group).
    /// </summary>
    public class AssignFormatorDTO
    {
        /// <summary>Gets or sets the seminarians.</summary>
        public List<int> SeminarianIds { get; set; } = [];

        /// <summary>Gets or sets the Formator (Seminary.Staff).</summary>
        public int StaffId { get; set; }

        /// <summary>Gets or sets the first day of the assignment.</summary>
        public DateTime FromDate { get; set; }
    }

    /// <summary>
    /// Record a spiritual director (Admin): a staff member or a name, and the dates. Nothing else is stored (internal forum).
    /// </summary>
    public class SpiritualDirectorDTO
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the staff member who is the director, or null.</summary>
        public int? StaffId { get; set; }

        /// <summary>Gets or sets the director's name when he is not on the staff, or null.</summary>
        public string? DirectorName { get; set; }

        /// <summary>Gets or sets the first day.</summary>
        public DateTime FromDate { get; set; }

        /// <summary>Gets or sets the last day, or null.</summary>
        public DateTime? ToDate { get; set; }
    }

    /// <summary>
    /// One year level change: the seminarian and his new year level.
    /// </summary>
    public class YearLevelChangeDTO
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the year level (of his current stage).</summary>
        public int YearLevelId { get; set; }
    }

    /// <summary>
    /// Set Year Levels (Admin): the changes, saved all or nothing.
    /// </summary>
    public class YearLevelChangesDTO
    {
        /// <summary>Gets or sets the changes.</summary>
        public List<YearLevelChangeDTO> Changes { get; set; } = [];
    }

    /// <summary>
    /// The sponsor's decision on the leave that waits for it (Formation Decisions group), recorded by the Admin on the sponsor's behalf.
    /// </summary>
    public class LeaveDecisionDTO
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets a value indicating whether the sponsor approved the leave.</summary>
        public bool IsApproved { get; set; }

        /// <summary>Gets or sets who decided for the sponsor (name and office).</summary>
        public string SponsorApprovedBy { get; set; } = string.Empty;

        /// <summary>Gets or sets the day of the decision.</summary>
        public DateTime SponsorApprovedOn { get; set; }
    }
}
