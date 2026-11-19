namespace CatholicConnect.Donor.Application.Contracts.EventTree
{
    /// <summary>
    /// Service contract of the Invited Tree and the Giving Tree in the Donor microservice (D-A.37, D-B.26, PHASE.md 1.1 Q3, Q10).
    /// Acts as the business-logic layer between EventTreeController and IEventTreeRepository.
    /// Responsibility:
    /// - Declares the two event pickers and the two trees, and wraps every outcome in ResultArgs.
    /// </summary>
    public interface IEventTreeService
    {
        #region GET Methods

        /// <summary>
        /// Returns the events of the caller's Invited Tree picker.
        /// </summary>
        /// <remarks>
        /// Purpose: Invited Tree View.
        /// Request Flow: EventTreeController.GetInvitedEvents() -> IEventTreeService.GetInvitedEventsAsync() -> IEventTreeRepository.GetInvitedEventsAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IEventTreeRepository.GetInvitedEventsAsync().
        /// Response Details: Success with the events, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the events.</returns>
        Task<ResultArgs> GetInvitedEventsAsync();

        /// <summary>
        /// Returns the caller's Invited Tree of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Invited Tree View.
        /// Request Flow: EventTreeController.GetInvitedTree() -> IEventTreeService.GetInvitedTreeAsync() -> IEventTreeRepository.GetInvitedTreeAsync().
        /// Validation Details: EventTreeKeyDTOValidator ran before the action.
        /// Business Logic: An event the caller may not see is NotFound.
        /// Repository Interaction: Calls IEventTreeRepository.GetInvitedTreeAsync().
        /// Response Details: Success with the tree, NotFound, or InternalServerError.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the tree.</returns>
        Task<ResultArgs> GetInvitedTreeAsync(EventTreeKeyDTO key);

        /// <summary>
        /// Returns the events of the organisation's Giving Tree picker.
        /// </summary>
        /// <remarks>
        /// Purpose: Giving Tree.
        /// Request Flow: EventTreeController.GetGivingTreeEvents() -> IEventTreeService.GetGivingTreeEventsAsync() -> IEventTreeRepository.GetGivingTreeEventsAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read.
        /// Repository Interaction: Calls IEventTreeRepository.GetGivingTreeEventsAsync().
        /// Response Details: Success with the events, or InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs with the events.</returns>
        Task<ResultArgs> GetGivingTreeEventsAsync();

        /// <summary>
        /// Returns the Giving Tree of an event of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Giving Tree.
        /// Request Flow: EventTreeController.GetGivingTree() -> IEventTreeService.GetGivingTreeAsync() -> IEventTreeRepository.GetGivingTreeAsync().
        /// Validation Details: EventTreeKeyDTOValidator ran before the action.
        /// Business Logic: An event of another organisation, deleted or not fund-raising is NotFound.
        /// Repository Interaction: Calls IEventTreeRepository.GetGivingTreeAsync().
        /// Response Details: Success with the tree, NotFound, or InternalServerError.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the tree.</returns>
        Task<ResultArgs> GetGivingTreeAsync(EventTreeKeyDTO key);

        #endregion GET Methods
    }
}
