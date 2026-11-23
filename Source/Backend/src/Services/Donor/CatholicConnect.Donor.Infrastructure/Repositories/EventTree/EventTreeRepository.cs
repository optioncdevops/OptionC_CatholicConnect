namespace CatholicConnect.Donor.Infrastructure.Repositories.EventTree
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventTreeRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_EventTree_Manage through IDapperHandler with the names of Params. Every call passes @UserId, @OrgId and @RoleId of
    ///   UserContextData (legacy get-invited-event-donors, get-invited-tree, get-event-donors and get-giving-tree took them from the browser,
    ///   defect 9); the trees are read set-based in SQL and answered as flat rows (legacy defect 20: JSON built by string concatenation).
    /// </summary>
    public class EventTreeRepository(IDapperHandler dapperHandler, UserContextData userContext): IEventTreeRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the events of the caller's Invited Tree picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The event select of Invited Tree View (legacy Donor.GetInvitedTreeEvents, deleted events included, defect 19).
        /// Request Flow: EventTreeService -> EventTreeRepository.GetInvitedEventsAsync() -> Donor.usp_EventTree_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller.
        /// Repository Interaction: Donor.usp_EventTree_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The events, by name.
        /// </remarks>
        /// <returns>The events.</returns>
        public async Task<List<EventTreeEventResult>> GetInvitedEventsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            List<EventTreeEventResult> events = [.. await dapperHandler.QueryAsync<EventTreeEventResult>(StoredProcedure.EventTreeManage, parameters, CommandType.StoredProcedure)];
            return events;
        }

        /// <summary>
        /// Returns the caller's Invited Tree of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: Invited Tree View (legacy Donor.GetInvitedTreeView: referral rows of any event, one node per donation row, defect 19).
        /// Request Flow: EventTreeService -> EventTreeRepository.GetInvitedTreeAsync() -> Donor.usp_EventTree_Manage.
        /// Validation Details: None; EventTreeKeyDTOValidator ran before the action.
        /// Business Logic: Result set 1 the event (no row when the caller may not see it), 2 the nodes.
        /// Repository Interaction: Donor.usp_EventTree_Manage ActionId 2 (DefaultNumber.Two) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The tree, or null.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>The tree, or null.</returns>
        public async Task<EventTreeResult?> GetInvitedTreeAsync(EventTreeKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.EventId, key.EventId, DbType.Int32);
            var tree = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventTreeManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<EventTreeResult>();
                var nodes = await grid.ReadAsync<EventTreeNodeResult>();
                header?.Nodes = [.. nodes];
                return header;
            }, CommandType.StoredProcedure);
            return tree;
        }

        /// <summary>
        /// Returns the events of the organisation's Giving Tree picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The event select of Giving Tree (legacy Donor.GetEventDOnors: SELECT * with deleted events, the organisation from the browser).
        /// Request Flow: EventTreeService -> EventTreeRepository.GetGivingTreeEventsAsync() -> Donor.usp_EventTree_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the organisation.
        /// Repository Interaction: Donor.usp_EventTree_Manage ActionId 3 (DefaultNumber.Three).
        /// Response Details: The events, by name.
        /// </remarks>
        /// <returns>The events.</returns>
        public async Task<List<EventTreeEventResult>> GetGivingTreeEventsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            List<EventTreeEventResult> events = [.. await dapperHandler.QueryAsync<EventTreeEventResult>(StoredProcedure.EventTreeManage, parameters, CommandType.StoredProcedure)];
            return events;
        }

        /// <summary>
        /// Returns the Giving Tree of an event of the organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Giving Tree (legacy Donor.GetGivingTree with IsthisDonorDonatedOrNot: comma lists split five times per row, donations of any
        /// status, the event of any organisation, defects 9 and 20).
        /// Request Flow: EventTreeService -> EventTreeRepository.GetGivingTreeAsync() -> Donor.usp_EventTree_Manage.
        /// Validation Details: None; EventTreeKeyDTOValidator ran before the action.
        /// Business Logic: Result set 1 the event of the organisation (no row otherwise), 2 the nodes.
        /// Repository Interaction: Donor.usp_EventTree_Manage ActionId 4 (DefaultNumber.Four) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The tree, or null.
        /// </remarks>
        /// <param name="key">The event.</param>
        /// <returns>The tree, or null.</returns>
        public async Task<EventTreeResult?> GetGivingTreeAsync(EventTreeKeyDTO key)
        {
            ArgumentNullException.ThrowIfNull(key);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.EventId, key.EventId, DbType.Int32);
            var tree = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventTreeManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<EventTreeResult>();
                var nodes = await grid.ReadAsync<EventTreeNodeResult>();
                header?.Nodes = [.. nodes];
                return header;
            }, CommandType.StoredProcedure);
            return tree;
        }

        #endregion GET Methods
    }
}
