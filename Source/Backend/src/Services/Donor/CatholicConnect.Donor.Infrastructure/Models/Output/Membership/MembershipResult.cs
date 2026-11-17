namespace CatholicConnect.Donor.Infrastructure.Models.Output.Membership
{
    /// <summary>
    /// One organisation of the signed-in donor's organisation view (Donor.usp_Membership_Manage ActionId 1): a referred (accepted) membership
    /// or an open invitation.
    /// </summary>
    public class MembershipResult
    {
        /// <summary>
        /// Gets or sets the membership row (Donor.Ref_DonorDetails.Ref_DonorId; 0 for the home organisation). An invitation is answered with it.
        /// </summary>
        public int MembershipId { get; set; }

        /// <summary>
        /// Gets or sets the organisation identifier.
        /// </summary>
        public int OrganizationId { get; set; }

        /// <summary>
        /// Gets or sets the organisation name.
        /// </summary>
        public string OrganizationName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the principal's title and name.
        /// </summary>
        public string PrincipalName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the organisation address.
        /// </summary>
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the organisation city.
        /// </summary>
        public string City { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the organisation country.
        /// </summary>
        public string Country { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the organisation zip code.
        /// </summary>
        public string ZipCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the organisation phone number.
        /// </summary>
        public string PhoneNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets when the donor was referred (Referred) or invited (Invited).
        /// </summary>
        public DateTime? Date { get; set; }

        /// <summary>
        /// Gets or sets who referred or invited the donor: "Last, First", "EDV Super Admin" or "-".
        /// </summary>
        public string ReferredBy { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome of the answer to an organisation invitation (Donor.usp_Membership_Manage ActionId 2).
    /// </summary>
    public class MembershipSaveResult: OutcomeResult
    {
        /// <summary>
        /// Gets or sets the membership row answered.
        /// </summary>
        public int MembershipId { get; set; }
    }
}
