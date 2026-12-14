namespace CatholicConnect.Parish.Infrastructure.Models.Input.SacramentApplication
{
    /// <summary>
    /// The sacrament an application is for (Parish.SacramentApplication.Kind).
    /// </summary>
    public enum SacramentApplicationKind: byte
    {
        /// <summary>Baptism.</summary>
        Baptism = 1,

        /// <summary>First Holy Communion (the holy eucharist register).</summary>
        FirstHolyCommunion = 2,

        /// <summary>Confirmation.</summary>
        Confirmation = 3
    }

    /// <summary>
    /// The state of an application (Parish.SacramentApplication.Status).
    /// </summary>
    public enum SacramentApplicationState: byte
    {
        /// <summary>Waiting for a decision.</summary>
        Pending = 1,

        /// <summary>Approved.</summary>
        Approved = 2,

        /// <summary>Rejected.</summary>
        Rejected = 3
    }

    /// <summary>
    /// Input DTO of an application of the Head of Family for a sacrament of a member of the family. Bound from the JSON body of
    /// MySacramentApplicationController.AddMySacramentApplication.
    /// </summary>
    public class SacramentApplicationDTO
    {
        /// <summary>Gets or sets the member the sacrament is for (a member of the head's family other than the head).</summary>
        public int MemberId { get; set; }

        /// <summary>Gets or sets the sacrament (1 baptism, 2 first holy communion, 3 confirmation).</summary>
        public byte Kind { get; set; }

        /// <summary>Gets or sets the preferred date, or null.</summary>
        public DateTime? PreferredDate { get; set; }

        /// <summary>Gets or sets the notes for the parish office, or null.</summary>
        public string? Notes { get; set; }
    }

    /// <summary>
    /// Input DTO of the approval of an application: the application and an optional note to the head. Bound from the JSON body of
    /// SacramentApplicationController.ApproveSacramentApplication.
    /// </summary>
    public class SacramentApplicationDecisionDTO
    {
        /// <summary>Gets or sets the identifier of the application.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the note sent to the head, or null.</summary>
        public string? Note { get; set; }
    }

    /// <summary>
    /// Input DTO of the rejection of an application: the application and the reason, which is required. Bound from the JSON body of
    /// SacramentApplicationController.RejectSacramentApplication.
    /// </summary>
    public class SacramentApplicationRejectDTO: SacramentApplicationDecisionDTO
    {
    }

    /// <summary>
    /// Query of the sacrament applications: the paging, the search (member, family, sacrament, status, notes or requester) and the optional sacrament and status.
    /// Bound from the query string of SacramentApplicationController.GetSacramentApplications and MySacramentApplicationController.GetMySacramentApplications.
    /// </summary>
    public class SacramentApplicationQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the sacrament (1 to 3), or null for every sacrament.</summary>
        public byte? Kind { get; set; }

        /// <summary>Gets or sets the status (1 pending, 2 approved, 3 rejected), or null for every status.</summary>
        public byte? Status { get; set; }
    }
}
