namespace CatholicConnect.Donor.Infrastructure.Repositories.Subscription
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISubscriptionRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Subscription_Manage through IDapperHandler with the names of Params. Every call passes @UserId = UserContextData.UserId;
    ///   the procedure reads and changes only the caller's own memberships and group rows.
    /// </summary>
    public class SubscriptionRepository(IDapperHandler dapperHandler, UserContextData userContext): ISubscriptionRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's organisations and joined groups with their subscription.
        /// </summary>
        /// <remarks>
        /// Purpose: The Subscribe page.
        /// Request Flow: SubscriptionService.GetListAsync() -> SubscriptionRepository.GetListAsync() -> Donor.usp_Subscription_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller of the token; both lists are bounded by the caller's memberships.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId 1 (DefaultNumber.One) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The organisations and the groups.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<SubscriptionListResult> GetListAsync()
        {
            var parameters = Scoped(DefaultNumber.One);
            var lists = await dapperHandler.QueryMultipleAsync(StoredProcedure.SubscriptionManage, parameters, async grid => new SubscriptionListResult { Organizations = [.. await grid.ReadAsync<SubscriptionOrganizationResult>()], Groups = [.. await grid.ReadAsync<SubscriptionGroupResult>()] }, CommandType.StoredProcedure);
            return lists;
        }

        /// <summary>
        /// Returns the history of one of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of an organisation card.
        /// Request Flow: SubscriptionService.GetOrganizationHistoryAsync() -> SubscriptionRepository.GetOrganizationHistoryAsync() -> Donor.usp_Subscription_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller of the token and the organisation.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId 2 (DefaultNumber.Two) with @OrganizationId.
        /// Response Details: The history, or null when it is not one of the caller's organisations.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The history, or null.</returns>
        public async Task<SubscriptionHistoryResult?> GetOrganizationHistoryAsync(int organizationId)
        {
            var parameters = Scoped(DefaultNumber.Two);
            parameters.Add(Params.Common.OrganizationId, organizationId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<SubscriptionHistoryResult>(StoredProcedure.SubscriptionManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns the history of one of the caller's groups.
        /// </summary>
        /// <remarks>
        /// Purpose: View History of a group card.
        /// Request Flow: SubscriptionService.GetGroupHistoryAsync() -> SubscriptionRepository.GetGroupHistoryAsync() -> Donor.usp_Subscription_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller of the token and the group.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId 3 (DefaultNumber.Three) with @GroupId.
        /// Response Details: The history, or null when the caller has no row in the group.
        /// </remarks>
        /// <param name="groupId">The group.</param>
        /// <returns>The history, or null.</returns>
        public async Task<SubscriptionHistoryResult?> GetGroupHistoryAsync(int groupId)
        {
            var parameters = Scoped(DefaultNumber.Three);
            parameters.Add(Params.Common.GroupId, groupId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<SubscriptionHistoryResult>(StoredProcedure.SubscriptionManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns the stored logo file name of one of the caller's organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo of an organisation card.
        /// Request Flow: SubscriptionService.GetLogoAsync() -> SubscriptionRepository.GetLogoFileNameAsync() -> Donor.usp_Subscription_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the caller of the token and the organisation.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId 6 (DefaultNumber.Six) with @OrganizationId (script 066).
        /// Response Details: The row (FileName null when Donor has no logo file, HasAcutisLogo when one was uploaded in the Acutis portal), or null when it is not
        /// one of the caller's organisations.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The logo row, or null.</returns>
        public async Task<SubscriptionLogoResult?> GetLogoFileNameAsync(int organizationId)
        {
            var parameters = Scoped(DefaultNumber.Six);
            parameters.Add(Params.Common.OrganizationId, organizationId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<SubscriptionLogoResult>(StoredProcedure.SubscriptionManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Sets the caller's subscription to one of his organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of an organisation card.
        /// Request Flow: SubscriptionService.SetOrganizationAsync() -> SubscriptionRepository.SetOrganizationAsync() -> Donor.usp_Subscription_Manage.
        /// Validation Details: None; OrganizationSubscriptionDTOValidator ran before the action.
        /// Business Logic: Passes the caller of the token, the organisation and the new value.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId 4 (DefaultNumber.Four) with @OrganizationId and @IsSubscribed.
        /// Response Details: The outcome row (Outcome, OrganizationId).
        /// </remarks>
        /// <param name="input">The organisation and the new value.</param>
        /// <returns>The outcome.</returns>
        public async Task<SubscriptionSaveResult> SetOrganizationAsync(OrganizationSubscriptionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.Four);
            parameters.Add(Params.Common.OrganizationId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.Subscription.IsSubscribed, input.IsSubscribed, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<SubscriptionSaveResult>(StoredProcedure.SubscriptionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the caller's subscription to a group he joined.
        /// </summary>
        /// <remarks>
        /// Purpose: Subscribe / Unsubscribe of a group card.
        /// Request Flow: SubscriptionService.SetGroupAsync() -> SubscriptionRepository.SetGroupAsync() -> Donor.usp_Subscription_Manage.
        /// Validation Details: None; GroupSubscriptionDTOValidator ran before the action.
        /// Business Logic: Passes the caller of the token, the group and the new value.
        /// Repository Interaction: Donor.usp_Subscription_Manage ActionId 5 (DefaultNumber.Five) with @GroupId and @IsSubscribed.
        /// Response Details: The outcome row (Outcome, GroupId).
        /// </remarks>
        /// <param name="input">The group and the new value.</param>
        /// <returns>The outcome.</returns>
        public async Task<SubscriptionSaveResult> SetGroupAsync(GroupSubscriptionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scoped(DefaultNumber.Five);
            parameters.Add(Params.Common.GroupId, input.GroupId, DbType.Int32);
            parameters.Add(Params.Subscription.IsSubscribed, input.IsSubscribed, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<SubscriptionSaveResult>(StoredProcedure.SubscriptionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// The parameters every call starts with: the action and the caller of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        private DynamicParameters Scoped(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
