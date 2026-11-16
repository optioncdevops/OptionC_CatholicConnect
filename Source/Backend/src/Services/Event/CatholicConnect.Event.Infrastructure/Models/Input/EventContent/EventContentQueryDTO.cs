namespace CatholicConnect.Event.Infrastructure.Models.Input.EventContent
{
    /// <summary>
    /// Query of a list of the content of one event (speakers, sponsors, photos) and of the existing-users picker of the speaker form: the shared paging, search and
    /// sort values plus the event. Bound from the query string of SpeakerController.GetSpeakers and GetExistingUsers, SponsorController.GetSponsors and
    /// PhotoGalleryController.GetPhotos. The sort names of each list are in the header of its procedure (scripts 085 to 087); an unknown name falls back to the default.
    /// </summary>
    public class EventContentQueryDTO: PagedQueryDTO
    {
        /// <summary>
        /// Gets or sets the event the list belongs to (an event of the signed-in user's parish).
        /// </summary>
        public int EventId { get; set; }
    }
}
