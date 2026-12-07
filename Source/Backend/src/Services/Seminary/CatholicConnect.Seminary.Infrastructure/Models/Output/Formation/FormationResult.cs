namespace CatholicConnect.Seminary.Infrastructure.Models.Output.Formation
{
    /// <summary>
    /// The columns a row of the grid and a proposal share: the identifier, the sponsor and the year level.
    /// </summary>
    public class FormationBaseResult
    {
        /// <summary>Gets or sets the identifier (the seminarian in the grid, the proposal in the proposals).</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the sponsor's name.</summary>
        public string? SponsorName { get; set; }

        /// <summary>Gets or sets the year level, or null.</summary>
        public string? YearLevel { get; set; }
    }

    /// <summary>
    /// One row of the formation grid.
    /// </summary>
    public class FormationRowResult: FormationBaseResult
    {
        /// <summary>Gets or sets the number (SEM-00001).</summary>
        public string SeminarianNumber { get; set; } = string.Empty;

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the current stage, or null.</summary>
        public byte? StageId { get; set; }

        /// <summary>Gets or sets the name of the current stage, or null.</summary>
        public string? StageName { get; set; }

        /// <summary>Gets or sets the current year level, or null.</summary>
        public int? YearLevelId { get; set; }

        /// <summary>Gets or sets the Formator (Seminary.Staff), or null.</summary>
        public int? FormatorStaffId { get; set; }

        /// <summary>Gets or sets the Formator's name, or null.</summary>
        public string? FormatorName { get; set; }

        /// <summary>Gets or sets the status: 1 Active, 2 On Leave.</summary>
        public byte Status { get; set; }

        /// <summary>Gets or sets the days in the current stage, without the days of leave, or null.</summary>
        public int? DaysInStage { get; set; }

        /// <summary>Gets or sets the recommendation of the last released evaluation (1 Advance to 6 Withdrawal), or null.</summary>
        public byte? LastRecommendation { get; set; }

        /// <summary>Gets or sets the pending proposal, or null.</summary>
        public int? PendingProposalId { get; set; }

        /// <summary>Gets or sets the leave that waits for the sponsor's approval, or null.</summary>
        public int? PendingLeaveId { get; set; }

        /// <summary>Gets or sets the spiritual director's name (name only), or null.</summary>
        public string? SpiritualDirector { get; set; }

        /// <summary>Gets or sets the next PPF stage, or null (Vocational Synthesis, Minor Seminary Pathway).</summary>
        public byte? NextStageId { get; set; }

        /// <summary>Gets or sets why Propose Next Stage is closed: 0 it is open, 1 to 6 the FormationLimits.Block values.</summary>
        public byte ProposeBlock { get; set; }

        /// <summary>Gets or sets the text of ProposeBlock for the tooltip (written by the API), or null when the caller can propose.</summary>
        public string? ProposeReason { get; set; }
    }

    /// <summary>
    /// One pending proposal of a next stage.
    /// </summary>
    public class ProposalResult: FormationBaseResult
    {
        /// <summary>Gets or sets the seminarian.</summary>
        public int SeminarianId { get; set; }

        /// <summary>Gets or sets the seminarian's name.</summary>
        public string SeminarianName { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of his current stage, or null.</summary>
        public string? FromStageName { get; set; }

        /// <summary>Gets or sets the proposed stage.</summary>
        public byte ToStageId { get; set; }

        /// <summary>Gets or sets the name of the proposed stage.</summary>
        public string ToStageName { get; set; } = string.Empty;

        /// <summary>Gets or sets the day the proposed stage would start.</summary>
        public DateTime? EffectiveDate { get; set; }

        /// <summary>Gets or sets the note of the proposal, or null.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets who proposed it.</summary>
        public string? ProposedBy { get; set; }

        /// <summary>Gets or sets when it was proposed.</summary>
        public DateTime? ProposedAt { get; set; }
    }

    /// <summary>
    /// What the caller may do on the Formation page.
    /// </summary>
    public class FormationCallerResult
    {
        /// <summary>Gets or sets a value indicating whether the caller is an Admin (year levels, spiritual director).</summary>
        public bool IsAdmin { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller is an Admin with Formation Decisions (approve, reject, assign, out-of-order change, leave decision).</summary>
        public bool CanDecide { get; set; }
    }

    /// <summary>
    /// The lists of the Formation page and what the caller may do.
    /// </summary>
    public class FormationLookupsResult
    {
        /// <summary>Gets or sets what the caller may do.</summary>
        public FormationCallerResult Caller { get; set; } = new();

        /// <summary>Gets or sets the stages.</summary>
        public List<AdmissionOptionResult> Stages { get; set; } = [];

        /// <summary>Gets or sets the active year levels with their stage.</summary>
        public List<YearLevelOptionResult> YearLevels { get; set; } = [];

        /// <summary>Gets or sets the active Formators.</summary>
        public List<AdmissionOptionResult> Formators { get; set; } = [];

        /// <summary>Gets or sets the active staff (a spiritual director on the staff).</summary>
        public List<AdmissionOptionResult> Staff { get; set; } = [];
    }

    /// <summary>
    /// One check of a move.
    /// </summary>
    public class ProposalCheckResult
    {
        /// <summary>Gets or sets the check: 1 evaluation, 2 philosophy credits, 3 theology credits, 4 Diaconate.</summary>
        public byte CheckType { get; set; }

        /// <summary>Gets or sets the label of the check (written by the API).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the check is met.</summary>
        public bool Passed { get; set; }

        /// <summary>Gets or sets the credit hours earned (checks 2 and 3), or null.</summary>
        public decimal? Have { get; set; }

        /// <summary>Gets or sets the credit hours needed (checks 2 and 3), or null.</summary>
        public decimal? Need { get; set; }

        /// <summary>Gets or sets the recommendation of the last released evaluation (check 1), or null.</summary>
        public byte? Recommendation { get; set; }

        /// <summary>Gets or sets the day of the Diaconate ordination (check 4), or null.</summary>
        public DateTime? On { get; set; }
    }

    /// <summary>
    /// The answer of the checks: the outcome (1, or -6 not a seminarian the caller sees) and the checks.
    /// </summary>
    public class ProposalChecksResult
    {
        /// <summary>Gets or sets the outcome.</summary>
        [JsonIgnore]
        public int Result { get; set; }

        /// <summary>Gets or sets the checks.</summary>
        public List<ProposalCheckResult> Checks { get; set; } = [];
    }
}
