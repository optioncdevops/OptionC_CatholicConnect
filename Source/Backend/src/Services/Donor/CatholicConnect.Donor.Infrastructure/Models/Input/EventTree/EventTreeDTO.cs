namespace CatholicConnect.Donor.Infrastructure.Models.Input.EventTree
{
    /// <summary>
    /// The event a tree read names (legacy get-invited-tree and get-giving-tree took the donor and the organisation from the browser and read
    /// any event, defect 9); it must be an event the caller may see.
    /// </summary>
    public class EventTreeKeyDTO
    {
        /// <summary>Gets or sets the event (Donor.Event.EventId).</summary>
        public int EventId { get; set; }
    }
}
