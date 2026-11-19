namespace CatholicConnect.Donor.Infrastructure.Interfaces.EventTree
{
    /// <summary>
    /// Data access of the Invited Tree and the Giving Tree (Donor.usp_EventTree_Manage). The caller and his organisation are always those of
    /// UserContextData.
    /// </summary>
    public interface IEventTreeRepository
    {
        /// <summary>
        /// Returns the events of the caller's Invited Tree picker.
        /// </summary>
        /// <returns>The events, by name.</returns>
        Task<List<EventTreeEventResult>> GetInvitedEventsAsync();

        /// <summary>
        /// Returns the caller's Invited Tree of an event.
        /// </summary>
        /// <param name="key">The event.</param>
        /// <returns>The tree, or null when the caller may not see the event.</returns>
        Task<EventTreeResult?> GetInvitedTreeAsync(EventTreeKeyDTO key);

        /// <summary>
        /// Returns the events of the organisation's Giving Tree picker.
        /// </summary>
        /// <returns>The events, by name.</returns>
        Task<List<EventTreeEventResult>> GetGivingTreeEventsAsync();

        /// <summary>
        /// Returns the Giving Tree of an event of the organisation.
        /// </summary>
        /// <param name="key">The event.</param>
        /// <returns>The tree, or null when the event is not a fund-raising, not-deleted event of the organisation.</returns>
        Task<EventTreeResult?> GetGivingTreeAsync(EventTreeKeyDTO key);
    }
}
