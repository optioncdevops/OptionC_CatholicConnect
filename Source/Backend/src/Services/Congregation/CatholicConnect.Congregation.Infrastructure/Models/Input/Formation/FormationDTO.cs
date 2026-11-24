namespace CatholicConnect.Congregation.Infrastructure.Models.Input.Formation
{
    /// <summary>
    /// The query of Formation/GetFormation: paging, search (name prefix), sort and the optional presence and current-stage filters.
    /// </summary>
    public class FormationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the current stage filter, or null for all.</summary>
        public int? FormationStageId { get; set; }
    }

    /// <summary>
    /// The body of Formation/SaveMemberFormation: a new formation row of a member (Id null) or a change of one of its rows.
    /// </summary>
    public class FormationRowDTO
    {
        /// <summary>Gets or sets the member (dbo.CongregationMember.Id) in the token's scope.</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the formation row to change, or null for a new one.</summary>
        public int? Id { get; set; }

        /// <summary>Gets or sets the formation stage (dbo.FormationStage.Id) of the congregation's type.</summary>
        public int FormationStageId { get; set; }

        /// <summary>Gets or sets the institution.</summary>
        public string Institution { get; set; } = string.Empty;

        /// <summary>Gets or sets the head of the institution.</summary>
        public string HeadOfInstitution { get; set; } = string.Empty;

        /// <summary>Gets or sets the first day.</summary>
        public DateTime? DateFrom { get; set; }

        /// <summary>Gets or sets the last day.</summary>
        public DateTime? DateTo { get; set; }

        /// <summary>Gets or sets the place.</summary>
        public string? Place { get; set; }
    }
}
