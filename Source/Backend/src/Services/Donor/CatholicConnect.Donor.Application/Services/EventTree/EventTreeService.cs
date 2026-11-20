namespace CatholicConnect.Donor.Application.Services.EventTree
{
    /// <summary>
    /// Business-logic implementation of IEventTreeService for the Donor microservice.
    /// Service Responsibility:
    /// - Reads the Invited Tree of the signed-in donor and the Giving Tree of the Admin's organisation (both read set-based in SQL, at most five
    ///   levels below a root, answered as flat rows with the parent of each node; legacy defect 20: JSON built by string concatenation with five
    ///   nested loops) and owns every ResultArgs. An event the caller may not see answers NotFound.
    /// </summary>
    public class EventTreeService(IEventTreeRepository repository, UserContextData userContext, ILogger<EventTreeService> logger): IEventTreeService
    {
        #region GET Methods

        /// <summary>
        /// Returns the events of the caller's Invited Tree picker.
        /// </summary>
        /// <remarks>
        /// Purpose: Invited Tree View (legacy get-invited-event-donors: the donor from the browser, deleted events listed, defects 9 and 19).
        /// Request Flow: EventTreeController.GetInvitedEvents() -> EventTreeService.GetInvitedEventsAsync() -> IEventTreeRepository.GetInvitedEventsAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read; an empty list is a success.
        /// Repository Interaction: Calls IEventTreeRepository.GetInvitedEventsAsync() (Donor.usp_EventTree_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with the events; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the events.</returns>
        public async Task<ResultArgs> GetInvitedEventsAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetInvitedEventsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetTreeEventsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the caller's Invited Tree of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Invited Tree View (legacy get-invited-tree: referral rows of any event, one node per donation row, the tree only when an
        /// invitee had a donation row, defect 19).
        /// Request Flow: EventTreeController.GetInvitedTree() -> EventTreeService.GetInvitedTreeAsync() -> IEventTreeRepository.GetInvitedTreeAsync().
        /// Validation Details: EventTreeKeyDTOValidator ran before the action.
        /// Business Logic: No row (an event the caller may not see) -> NotFound "No Record Found."; else the caller as the root with every person
        /// he referred to the event, down to five levels, each with his counted amount.
        /// Repository Interaction: Calls IEventTreeRepository.GetInvitedTreeAsync() (Donor.usp_EventTree_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with the EventTreeResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the tree.</returns>
        public async Task<ResultArgs> GetInvitedTreeAsync(EventTreeKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var tree = await repository.GetInvitedTreeAsync(key);
                result.ResultData = tree;
                result.StatusCode = tree is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = tree is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetEventTreeFailed, key.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the events of the organisation's Giving Tree picker.
        /// </summary>
        /// <remarks>
        /// Purpose: Giving Tree (legacy get-event-donors: SELECT * with deleted events, the organisation from the browser).
        /// Request Flow: EventTreeController.GetGivingTreeEvents() -> EventTreeService.GetGivingTreeEventsAsync() -> IEventTreeRepository.GetGivingTreeEventsAsync().
        /// Validation Details: None.
        /// Business Logic: None beyond the read; an empty list is a success.
        /// Repository Interaction: Calls IEventTreeRepository.GetGivingTreeEventsAsync() (Donor.usp_EventTree_Manage ActionId 3).
        /// Response Details: Success "Data Retrieved Successfully." with the events; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the events.</returns>
        public async Task<ResultArgs> GetGivingTreeEventsAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetGivingTreeEventsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetTreeEventsFailed, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the Giving Tree of an event of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Giving Tree (legacy get-giving-tree: only the event id passed to the procedure, any organisation, donations of any status,
        /// comma lists split five times per row, defects 9 and 20).
        /// Request Flow: EventTreeController.GetGivingTree() -> EventTreeService.GetGivingTreeAsync() -> IEventTreeRepository.GetGivingTreeAsync().
        /// Validation Details: EventTreeKeyDTOValidator ran before the action.
        /// Business Logic: No row (an event of another organisation, deleted or not fund-raising) -> NotFound "No Record Found."; else the forest
        /// with each donor's counted amount, a branch kept when the node or a descendant gave, and the event total.
        /// Repository Interaction: Calls IEventTreeRepository.GetGivingTreeAsync() (Donor.usp_EventTree_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with the EventTreeResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>ResultArgs with the tree.</returns>
        public async Task<ResultArgs> GetGivingTreeAsync(EventTreeKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var result = new ResultArgs();
            try
            {
                var tree = await repository.GetGivingTreeAsync(key);
                result.ResultData = tree;
                result.StatusCode = tree is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = tree is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.GetEventTreeFailed, key.EventId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
