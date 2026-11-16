namespace CatholicConnect.Event.Infrastructure.Models.Input.PublicEvent
{
    /// <summary>
    /// The query of the public find-events list: paging and the search (start of the event name); the events that are public, not ended and not Completed, by start.
    /// </summary>
    public class PublicEventQueryDTO: PagedQueryDTO
    {
    }

    /// <summary>
    /// The kind of a public image of an event (PublicEventController.GetEventFile, decision P5-15); the numbers are the @Kind values of Event.usp_PublicEvent_Manage.
    /// </summary>
    public enum PublicFileKind
    {
        /// <summary>An image of the event (Event.EventImage).</summary>
        Image = 1,

        /// <summary>The organizer logo of the event (Event.EventDetail.OrganizerLogoFileName).</summary>
        OrganizerLogo = 2,

        /// <summary>The logo of a speaker of the event.</summary>
        Speaker = 3,

        /// <summary>The logo of a sponsor of the event.</summary>
        Sponsor = 4,

        /// <summary>A photo of the event's gallery.</summary>
        Photo = 5
    }
}
