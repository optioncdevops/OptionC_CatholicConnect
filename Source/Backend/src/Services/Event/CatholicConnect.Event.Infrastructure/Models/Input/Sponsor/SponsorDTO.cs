namespace CatholicConnect.Event.Infrastructure.Models.Input.Sponsor
{
    /// <summary>
    /// Input DTO to add or update a sponsor of an event: the name, the type of sponsorship and the type of donation with its fields (an amount, or an item name and
    /// count). The fields of the other donation type are ignored (stored empty). The event is the eventId of the query string; the parish and the user who saves are
    /// never part of the request. Bound from the JSON body of SponsorController.SaveSponsor and UpdateSponsor. The logo is uploaded afterwards by UploadSponsorLogo.
    /// </summary>
    public class SponsorDTO
    {
        /// <summary>
        /// Gets or sets the sponsor name (1 to 100 characters, without &lt; or &gt;).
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
        /// Gets or sets the donated amount (donation type 1: above 0, at most 9,999,999.99), or null.
        /// </summary>
        public decimal? Amount { get; set; }

        /// <summary>
        /// Gets or sets the donated item (donation type 2: 1 to 150 characters), or null.
        /// </summary>
        public string? ItemName { get; set; }

        /// <summary>
        /// Gets or sets the number of donated items (donation type 2: 1 to 99,999,999), or null.
        /// </summary>
        public int? ItemCount { get; set; }
    }
}
