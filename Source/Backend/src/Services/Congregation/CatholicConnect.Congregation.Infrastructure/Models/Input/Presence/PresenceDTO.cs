namespace CatholicConnect.Congregation.Infrastructure.Models.Input.Presence
{
    /// <summary>
    /// The query of Presence/GetPresences: paging, search (a diocese name prefix), sort (diocese, province, arrivedOn, status, agreementValidTo) and an optional status.
    /// The congregation and the province come from the token, never from the query.
    /// </summary>
    public class PresenceQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the status filter (1 Present, 2 Withdrawn), or null for every presence.</summary>
        public byte? Status { get; set; }
    }
}
