namespace CatholicConnect.Congregation.Infrastructure.Models.Input.Parish
{
    /// <summary>
    /// The query of Parish/GetParishes: paging, search (parish name prefix), sort and the optional presence, kind, status and approval filters.
    /// </summary>
    public class ParishQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the presence, or null for every presence in scope.</summary>
        public int? PresenceId { get; set; }

        /// <summary>Gets or sets the link kind filter (1 Serves In, 2 Entrusted), or null for both.</summary>
        public byte? LinkKind { get; set; }

        /// <summary>Gets or sets the status filter (1 Current, 2 Ended), or null for both.</summary>
        public byte? Status { get; set; }

        /// <summary>Gets or sets the approval filter (1 Pending, 2 Approved, 3 Declined), or null for all.</summary>
        public byte? ApprovalStatus { get; set; }
    }

    /// <summary>
    /// The body of Parish/ProposeParish (RC19): a Serves In or Entrusted link of a presence to a parish of its diocese, Pending until the diocese approves it.
    /// </summary>
    public class ParishProposeDTO
    {
        /// <summary>Gets or sets the presence (dbo.CongregationPresence.Id) in the token's scope.</summary>
        public int PresenceId { get; set; }

        /// <summary>Gets or sets the parish (dbo.Parish.Id) of the presence's diocese.</summary>
        public int ParishId { get; set; }

        /// <summary>Gets or sets the link kind: 1 Serves In, 2 Entrusted (a men's congregation only).</summary>
        public byte LinkKind { get; set; }

        /// <summary>Gets or sets the first day of the link.</summary>
        public DateTime? StartedOn { get; set; }

        /// <summary>Gets or sets the note of the proposal.</summary>
        public string? Notes { get; set; }
    }
}
