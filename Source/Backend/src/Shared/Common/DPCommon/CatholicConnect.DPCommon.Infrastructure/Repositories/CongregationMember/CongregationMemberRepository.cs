namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationMember
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationMemberRepository for the DPCommon library (the members of a congregation present in a diocese).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationMember_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the request;
    ///   only Result DTOs leave this layer.
    /// </summary>
    public class CongregationMemberRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationMemberRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the members of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Members tab of the Congregation Details page.
        /// Request Flow: ICongregationMemberService.GetListAsync() -> ICongregationMemberRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A presence of another diocese or type gives an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationMemberManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationMemberListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationMemberListResult>> GetListAsync(CongregationType type, CongregationMemberQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.CongregationMember.MemberStatus, query.MemberStatus, DbType.Byte);
            parameters.Add(Params.Common.HouseId, query.HouseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationMemberManage, parameters, async grid => new PagedResult<CongregationMemberListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationMemberListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one member with the person summary.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Member Details page.
        /// Request Flow: ICongregationMemberService.GetByIdAsync() -> ICongregationMemberRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A member of another diocese or type gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationMemberManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The member, or null.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member, or null.</returns>
        public async Task<CongregationMemberDetailResult?> GetByIdAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Four, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<CongregationMemberDetailResult>(StoredProcedure.CongregationMemberManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the persons of the diocese and type who are not yet members of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: The searchable Person select of the Add Member dialog (never every person in the browser).
        /// Request Flow: ICongregationMemberService.GetPersonOptionsAsync() -> ICongregationMemberRepository.GetPersonOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: At most CongregationLimits.PersonOptionsMaxRows rows (passed as the page size, the TOP of the procedure); Men: religious men, seminarians and pastors,
        /// Women: religious women.
        /// Repository Interaction: Runs StoredProcedure.CongregationMemberManage with ActionId DefaultNumber.Six (person options) through IDapperHandler.QueryAsync.
        /// Response Details: The persons ordered by last and first name.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The search text.</param>
        /// <returns>The persons.</returns>
        public async Task<IReadOnlyList<CongregationMemberPersonOptionResult>> GetPersonOptionsAsync(CongregationType type, CongregationMemberPersonQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six, type);
            parameters.Add(Params.Common.PageSize, CongregationLimits.PersonOptionsMaxRows, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            return [.. await dapperHandler.QueryAsync<CongregationMemberPersonOptionResult>(StoredProcedure.CongregationMemberManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an existing person to a presence as a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Member dialog.
        /// Request Flow: ICongregationMemberService.AddAsync() -> ICongregationMemberRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a presence of another diocese or type (0), a person who is not a live person or pastor of the diocese (-5), a person of the
        /// other type (-6), dates out of order (-7) and a person who is already a member (-99); the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationMemberManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence, the person and the member fields.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(CongregationType type, CongregationMemberDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, type, input);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.CongregationMember.ReligiousPersonId, input.ReligiousPersonId, DbType.Int32);
            parameters.Add(Params.CongregationMember.UserId, input.UserId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationMemberManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the member fields of a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Details tab of the Member Details page.
        /// Request Flow: ICongregationMemberService.UpdateAsync() -> ICongregationMemberRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a member of another diocese or type (0) and dates out of order (-7); the presence and the person never change; the editor is
        /// the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationMemberManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 updated, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and its fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        public async Task<int> UpdateAsync(CongregationType type, CongregationMemberUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, type, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationMemberManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks (soft delete) a member.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Members tab.
        /// Request Flow: ICongregationMemberService.DeleteAsync() -> ICongregationMemberRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A member of another diocese or type is not found (0); the person stays and may join another congregation.
        /// Repository Interaction: Runs StoredProcedure.CongregationMemberManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, 0 not found.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The member identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        public async Task<int> DeleteAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Three, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationMemberManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the diocese of the signed-in user and the type of the menu.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, CongregationType type)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.CongregationType, (byte)type, DbType.Byte);
            return parameters;
        }

        /// <summary>
        /// Starts the parameter set of an insert or update with the scope and every member field.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member fields.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationType type, CongregationMemberFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action, type);
            parameters.Add(Params.CongregationMember.EntryDate, input.EntryDate, DbType.Date);
            parameters.Add(Params.CongregationMember.FirstProfessionDate, input.FirstProfessionDate, DbType.Date);
            parameters.Add(Params.CongregationMember.PerpetualProfessionDate, input.PerpetualProfessionDate, DbType.Date);
            parameters.Add(Params.CongregationMember.MemberStatus, input.MemberStatus, DbType.Byte);
            parameters.Add(Params.CongregationMember.StatusDate, input.StatusDate, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.MemberNotesMaxLength);
            return parameters;
        }

        #endregion Helpers
    }
}
