namespace CatholicConnect.DPCommon.Infrastructure.Repositories.CongregationParish
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ICongregationParishRepository for the DPCommon library (the parish links of a congregation present in a diocese, RC13).
    /// Infrastructure Responsibility:
    /// - Calls dbo.usp_CongregationParish_Manage through IDapperHandler with the diocese of UserContextData and the type of the calling menu, never values of the request;
    ///   only Result DTOs leave this layer.
    /// </summary>
    public class CongregationParishRepository(IDapperHandler dapperHandler, UserContextData userContext): ICongregationParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the parish links of a presence.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parishes tab of the Congregation Details page.
        /// Request Flow: ICongregationParishService.GetListAsync() -> ICongregationParishRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: A presence of another diocese or type gives an empty page; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationParishManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationParishListResult.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence, paging, search, sort and filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<CongregationParishListResult>> GetListAsync(CongregationType type, CongregationParishQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.CongregationParish.LinkKind, query.LinkKind, DbType.Byte);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.CongregationParishManage, parameters, async grid => new PagedResult<CongregationParishListResult>
            {
                Items = [.. await grid.ReadAsync<CongregationParishListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the parishes of the diocese that match the search text (without those the presence already links, when one is given).
        /// </summary>
        /// <remarks>
        /// Purpose: The searchable Parish select of the Add Parish dialog and of the house form (never every parish in the browser).
        /// Request Flow: ICongregationParishService.GetParishOptionsAsync() -> ICongregationParishRepository.GetParishOptionsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: At most CongregationLimits.ParishOptionsMaxRows rows (passed as the page size, the TOP of the procedure); a presence of another diocese or type
        /// gives no row.
        /// Repository Interaction: Runs StoredProcedure.CongregationParishManage with ActionId DefaultNumber.Six (parish options) through IDapperHandler.QueryAsync.
        /// Response Details: The parishes ordered by name.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence and the search text.</param>
        /// <returns>The parishes.</returns>
        public async Task<IReadOnlyList<CongregationParishOptionResult>> GetParishOptionsAsync(CongregationType type, CongregationParishOptionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Six, type);
            parameters.Add(Params.Common.PresenceId, query.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.PageSize, CongregationLimits.ParishOptionsMaxRows, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            return [.. await dapperHandler.QueryAsync<CongregationParishOptionResult>(StoredProcedure.CongregationParishManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Links a presence to a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Parish dialog.
        /// Request Flow: ICongregationParishService.AddAsync() -> ICongregationParishRepository.AddAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a presence of another diocese or type (0), a parish outside the diocese (-5), dates out of order (-7), Entrusted on a
        /// women's congregation (-8), a parish already entrusted (-98) and a second open link to the parish (-99); the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationParishManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The presence, the parish and the link fields.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<int> AddAsync(CongregationType type, CongregationParishDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.One, type, input);
            parameters.Add(Params.Common.PresenceId, input.PresenceId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationParishManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish link.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Parish dialog.
        /// Request Flow: ICongregationParishService.UpdateAsync() -> ICongregationParishRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a link of another diocese or type (0), dates out of order (-7), Entrusted on a women's congregation (-8) and a parish
        /// already entrusted to another congregation (-98); the presence and the parish never change; the editor is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.CongregationParishManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 updated, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The link and its fields.</param>
        /// <returns>1 updated, or a refusal code.</returns>
        public async Task<int> UpdateAsync(CongregationType type, CongregationParishUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Fields(DefaultNumber.Two, type, input);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationParishManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Ends a parish link.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the End Link dialog.
        /// Request Flow: ICongregationParishService.EndAsync() -> ICongregationParishRepository.EndAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses a link of another diocese or type (0), an end before the start (-7) and a link already ended (-97).
        /// Repository Interaction: Runs StoredProcedure.CongregationParishManage with ActionId DefaultNumber.Three (end) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 ended, or the refusal code.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The link and its end date.</param>
        /// <returns>1 ended, or a refusal code.</returns>
        public async Task<int> EndAsync(CongregationType type, CongregationParishEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three, type);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.CongregationParish.EndedOn, input.EndedOn, DbType.Date);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationParishManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a parish link.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Parishes tab (a link entered by mistake; a link that ended is ended, not deleted).
        /// Request Flow: ICongregationParishService.DeleteAsync() -> ICongregationParishRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A link of another diocese or type is not found (0).
        /// Repository Interaction: Runs StoredProcedure.CongregationParishManage with ActionId DefaultNumber.Four (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 deleted, 0 not found.
        /// </remarks>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The link identifier.</param>
        /// <returns>1 deleted, 0 not found.</returns>
        public async Task<int> DeleteAsync(CongregationType type, int id)
        {
            var parameters = Scope(DefaultNumber.Four, type);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.CongregationParishManage, parameters, CommandType.StoredProcedure);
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
        /// Starts the parameter set of an insert or update with the scope and the link fields.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The link fields.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Fields(DefaultNumber action, CongregationType type, CongregationParishFieldsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(action, type);
            parameters.Add(Params.CongregationParish.LinkKind, input.LinkKind, DbType.Byte);
            parameters.Add(Params.CongregationParish.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.AgreementValidTo, input.AgreementValidTo, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: CongregationLimits.NotesMaxLength);
            return parameters;
        }

        #endregion Helpers
    }
}
