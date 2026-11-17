namespace CatholicConnect.Donor.Infrastructure.Models.Input.Membership
{
    /// <summary>
    /// Query DTO of the donor's organisation view: paging, search (organisation name prefix or the exact id), sortBy name (default), id or date,
    /// and the list asked for (Referred or Invited).
    /// </summary>
    public class MembershipQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the list: "Referred" (the home organisation and the accepted memberships) or "Invited" (the open invitations).
        /// </summary>
        public string Status { get; set; } = MembershipLimits.Referred;
    }

    /// <summary>
    /// Input DTO of the answer to the caller's own invitation to an organisation.
    /// </summary>
    public class MembershipRespondDTO
    {
        /// <summary>
        /// Gets or sets the invitation (the caller's membership row of the organisation).
        /// </summary>
        public int MembershipId { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the invitation is accepted (Join) or rejected.
        /// </summary>
        public bool Accept { get; set; }
    }
}
