namespace CatholicConnect.Donor.Infrastructure.Repositories.Membership
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMembershipRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Membership_Manage through IDapperHandler with the names of Params. Every call passes @UserId = UserContextData.UserId;
    ///   the procedure reads and answers only the caller's own memberships.
    /// </summary>
    public class MembershipRepository(IDapperHandler dapperHandler, UserContextData userContext): IMembershipRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's referred organisations or open invitations.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation view of the donor.
        /// Request Flow: MembershipService.GetListAsync() -> MembershipRepository.GetListAsync() -> Donor.usp_Membership_Manage.
        /// Validation Details: None; MembershipQueryDTOValidator ran before the action (Referred or Invited).
        /// Business Logic: "Invited" becomes @Status 2, anything else 1 (Referred); paging, search and sort as given.
        /// Repository Interaction: Donor.usp_Membership_Manage ActionId 1 (DefaultNumber.One) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of MembershipResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the list.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<MembershipResult>> GetListAsync(MembershipQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Membership.Status, string.Equals(query.Status, MembershipLimits.Invited, StringComparison.OrdinalIgnoreCase) ? MembershipLimits.InvitedStatus : MembershipLimits.ReferredStatus, DbType.Int32);
            OrganizationRepository.AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.MembershipManage, parameters, async grid => new PagedResult<MembershipResult> { Items = [.. await grid.ReadAsync<MembershipResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers the caller's own invitation to an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Join / Reject of Invited Organization.
        /// Request Flow: MembershipService.RespondAsync() -> MembershipRepository.RespondAsync() -> Donor.usp_Membership_Manage.
        /// Validation Details: None; MembershipRespondDTOValidator ran before the action.
        /// Business Logic: Passes the caller of the token, the invitation and the answer.
        /// Repository Interaction: Donor.usp_Membership_Manage ActionId 2 (DefaultNumber.Two) with @MembershipId and @Accept.
        /// Response Details: The outcome row (Outcome, MembershipId).
        /// </remarks>
        /// <param name="input">The invitation and the answer.</param>
        /// <returns>The outcome.</returns>
        public async Task<MembershipSaveResult> RespondAsync(MembershipRespondDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Membership.MembershipId, input.MembershipId, DbType.Int32);
            parameters.Add(Params.Common.Accept, input.Accept, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<MembershipSaveResult>(StoredProcedure.MembershipManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
