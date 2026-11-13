namespace CatholicConnect.Parish.Infrastructure.Models.Output.Confirmation
{
    /// <summary>
    /// One row of the confirmation list (Parish.usp_Confirmation_Manage ActionId 5): the shared list columns, the confirmation name, the date and the sponsor.
    /// </summary>
    public class ConfirmationListResult: SacramentListResult
    {
        /// <summary>Gets or sets the confirmation name, or null.</summary>
        public string? ConfirmationName { get; set; }

        /// <summary>Gets or sets the date of the confirmation.</summary>
        public DateTime ConfirmationDate { get; set; }

        /// <summary>Gets or sets the sponsor's name, or null.</summary>
        public string? SponsorName { get; set; }
    }

    /// <summary>
    /// One confirmation entry read whole (Parish.usp_Confirmation_Manage ActionId 4, and the entry of the certificate, ActionId 7), with the baptism of the linked
    /// member that the certificate prints (the live baptism entry, else the member's sacrament summary; null for a non-member).
    /// </summary>
    public class ConfirmationResult: SacramentParentsResult
    {
        /// <summary>Gets or sets the confirmation name, or null.</summary>
        public string? ConfirmationName { get; set; }

        /// <summary>Gets or sets the date of the confirmation.</summary>
        public DateTime ConfirmationDate { get; set; }

        /// <summary>Gets or sets the sponsor's name, or null.</summary>
        public string? SponsorName { get; set; }

        /// <summary>Gets or sets the Christian name of the member's baptism entry, or null.</summary>
        public string? BaptismName { get; set; }

        /// <summary>Gets or sets the member's baptism date (of the entry, else of the sacrament summary), or null.</summary>
        public DateTime? BaptismDate { get; set; }

        /// <summary>Gets or sets the place of the member's baptism, or null.</summary>
        public string? BaptismPlace { get; set; }

        /// <summary>Gets or sets the parish of the member's baptism (the parish of the entry, else the summary), or null.</summary>
        public string? BaptismParishName { get; set; }
    }
}
