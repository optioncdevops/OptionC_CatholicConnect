namespace CatholicConnect.Diocese.Infrastructure.Repositories.CongregationPortal
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPortalMemberRepository for the Diocese microservice (Congregation portal, RC7).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationPortalMember_Manage through IDapperHandler with the scope of the token (UserContextData); the procedure writes the religious person and runs the
    ///   Diocese member procedure for the membership; only Result DTOs leave this layer.
    /// </summary>
    public class PortalMemberRepository(IDapperHandler dapperHandler, UserContextData userContext): IPortalMemberRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the members in the token's scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members page of the portal.
        /// Request Flow: PortalMemberService.GetMemberListAsync() -> PortalMemberRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; PortalMemberQueryDTOValidator ran before the action.
        /// Business Logic: Page and total count in one round trip; a Local Superior sees the current residents of the house.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalMemberManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PortalMemberListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort, presence, house and status values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PortalMemberListResult>> GetListAsync(PortalMemberQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.PortalMember.FilterHouseId, query.HouseId, DbType.Int32);
            parameters.Add(Params.PortalMember.MemberStatus, query.MemberStatus, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationPortalMemberManage, parameters, async grid => new PagedResult<PortalMemberListResult>
            {
                Items = [.. await grid.ReadAsync<PortalMemberListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one member with the religious person.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Details page and the member form of the portal.
        /// Request Flow: PortalMemberService.GetMemberByIdAsync() -> PortalMemberRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A member outside the scope (a Local Superior: not a current resident) is not found.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalMemberManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The member, or null.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member, or null when it is not in scope.</returns>
        public async Task<PortalMemberResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<PortalMemberResult>(StoredProcedure.CongregationPortalMemberManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the moves of a member between dioceses, newest first.
        /// </summary>
        /// <remarks>
        /// Purpose: The transfer history of the Member Details page.
        /// Request Flow: PortalMemberService.GetTransferHistoryAsync() -> PortalMemberRepository.GetTransferHistoryAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A member outside the scope gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalMemberManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryAsync.
        /// Response Details: The moves.
        /// </remarks>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The moves (empty when the member is not in scope).</returns>
        public async Task<IReadOnlyList<PortalMemberTransferResult>> GetTransferHistoryAsync(int memberId)
        {
            var parameters = Scope(DefaultNumber.Seven);
            parameters.Add(Params.Common.Id, memberId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<PortalMemberTransferResult>(StoredProcedure.CongregationPortalMemberManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates the religious person in the presence's diocese and the membership in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Add Member form of the portal (RC18: the congregation owns the person record).
        /// Request Flow: PortalMemberService.AddMemberAsync() -> PortalMemberRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; PortalMemberDTOValidator ran before the action.
        /// Business Logic: The procedure refuses a presence outside the scope (0), a kind of the other type (-6), an incomplete diocese (-8), a missing or used e-mail (-9) and the
        /// Diocese membership rules (-7); nothing is kept on a refusal.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalMemberManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new member identifier or a PortalMemberOutcome.
        /// </remarks>
        /// <param name="input">The presence, the person and the membership fields.</param>
        /// <returns>The new member identifier, or a PortalMemberOutcome.</returns>
        public async Task<int> AddAsync(PortalMemberDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, input);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalMemberManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the person and the membership of a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Member form of the portal (a Local Superior: the current residents).
        /// Request Flow: PortalMemberService.UpdateMemberAsync() -> PortalMemberRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; PortalMemberUpdateDTOValidator ran before the action.
        /// Business Logic: A pastor member keeps the person record; only the membership changes.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalMemberManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: A PortalMemberOutcome.
        /// </remarks>
        /// <param name="input">The member and its new fields.</param>
        /// <returns>A PortalMemberOutcome.</returns>
        public async Task<int> UpdateAsync(PortalMemberUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalMemberManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Moves a member to another presence of the congregation (RC18).
        /// </summary>
        /// <remarks>
        /// Purpose: The Transfer dialog of the Member Details page.
        /// Request Flow: PortalMemberService.TransferMemberAsync() -> PortalMemberRepository.TransferAsync() -> SQL Server.
        /// Validation Details: None; PortalMemberTransferDTOValidator ran before the action.
        /// Business Logic: One transaction: the old diocese's open assignments end, the person row and the membership move, a history row is written.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalMemberManage with ActionId DefaultNumber.Six through IDapperHandler.QuerySingleAsync.
        /// Response Details: A PortalTransferOutcome.
        /// </remarks>
        /// <param name="input">The member, the target presence, the day and a note.</param>
        /// <returns>A PortalTransferOutcome.</returns>
        public async Task<int> TransferAsync(PortalMemberTransferDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.PortalMember.TransferDate, input.TransferDate, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationPortalLimits.TransferNotesMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalMemberManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks a member in scope.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Members page.
        /// Request Flow: PortalMemberService.DeleteMemberAsync() -> PortalMemberRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The Diocese unlink: the open assignments end; the person row stays.
        /// Repository Interaction: Runs StoredProcedure.CongregationPortalMemberManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationMemberOutcome.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>A CongregationMemberOutcome.</returns>
        public async Task<int> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationPortalMemberManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Builds the parameters every call of the procedure takes: the action and the token's scope.
        /// </summary>
        /// <param name="action">The action (ActionId) of the procedure.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.CongregationId, userContext.CongregationId, DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, userContext.ProvinceId > 0 ? userContext.ProvinceId : null, DbType.Int32);
            parameters.Add(Params.Common.HouseId, userContext.HouseId > 0 ? userContext.HouseId : null, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the parameters of an insert or update: the scope, the person fields and the membership fields.
        /// </summary>
        /// <param name="action">The action (ActionId) of the procedure.</param>
        /// <param name="input">The member fields.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Fields(DefaultNumber action, PortalMemberFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action);
            parameters.Add(Params.PortalMember.MemberKind, input.MemberKind, DbType.Byte);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: CongregationPortalLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: CongregationPortalLimits.NameMaxLength);
            parameters.Add(Params.PortalMember.DateOfBirth, input.DateOfBirth, DbType.Date);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: CongregationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: CongregationPortalLimits.MobileMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: CongregationLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: CongregationLimits.CityMaxLength);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: CongregationPortalLimits.PersonZipMaxLength);
            parameters.Add(Params.PortalMember.EntryDate, input.EntryDate, DbType.Date);
            parameters.Add(Params.PortalMember.FirstProfessionDate, input.FirstProfessionDate, DbType.Date);
            parameters.Add(Params.PortalMember.PerpetualProfessionDate, input.PerpetualProfessionDate, DbType.Date);
            parameters.Add(Params.PortalMember.MemberStatus, input.MemberStatus, DbType.Byte);
            parameters.Add(Params.PortalMember.StatusDate, input.StatusDate, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.MemberNotesMaxLength);
            return parameters;
        }

        #endregion Helpers
    }
}
