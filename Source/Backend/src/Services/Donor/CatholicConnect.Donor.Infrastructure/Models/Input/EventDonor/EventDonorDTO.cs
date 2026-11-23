namespace CatholicConnect.Donor.Infrastructure.Models.Input.EventDonor
{
    /// <summary>
    /// Query DTO of the donor event cards (legacy GetEventInformation with the donor from the browser and every status, defects 9 and 14): paging,
    /// search (a prefix of the event or organisation name), sort (organization, the default; name; start) and the shown status. The donor is the
    /// token's user, never a field.
    /// </summary>
    public class EventDonorQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the shown status listed: 1 Planning, 2 Active, 3 Completed, or null for Planning and Active (Suspended is never listed).</summary>
        public int? StatusId { get; set; }
    }

    /// <summary>
    /// The event a details read names (legacy get-explore-event-details took any event, defect 13); it must be an event the caller may see.
    /// </summary>
    public class EventDonorKeyDTO
    {
        /// <summary>Gets or sets the event (Donor.Event.EventId).</summary>
        public int EventId { get; set; }
    }

    /// <summary>
    /// The image an image read names: an image of an event the caller may see.
    /// </summary>
    public class EventDonorImageDTO: EventDonorKeyDTO
    {
        /// <summary>Gets or sets the image (Donor.EventImage.EventImageId).</summary>
        public int ImageId { get; set; }
    }
}
