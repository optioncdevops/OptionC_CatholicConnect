namespace CatholicConnect.Event.Infrastructure.Models.Output.Sponsor
{
    /// <summary>
    /// One sponsor of an event: a row of the sponsor list and the record of the edit form (Event.usp_Sponsor_Manage ActionIds 4 and 5).
    /// </summary>
    public class SponsorResult: ContentLogoResult
    {
        /// <summary>
        /// Gets or sets the sponsor name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the type of sponsorship: 1 Title Sponsor, 2 Associate Sponsor.
        /// </summary>
        public int SponsorshipType { get; set; }

        /// <summary>
        /// Gets or sets the type of donation: 1 Amount, 2 In Kind Gifts.
        /// </summary>
        public int DonationType { get; set; }

        /// <summary>
        /// Gets or sets the donated amount (donation type 1), or null.
        /// </summary>
        public decimal? Amount { get; set; }

        /// <summary>
        /// Gets or sets the donated item (donation type 2), or null.
        /// </summary>
        public string? ItemName { get; set; }

        /// <summary>
        /// Gets or sets the number of donated items (donation type 2), or null.
        /// </summary>
        public int? ItemCount { get; set; }
    }
}
