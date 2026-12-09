namespace CatholicConnect.Parish.Infrastructure.Repositories.StoreUnit
{
    /// <summary>
    /// Data access of the Virtual Store units: calls Parish.usp_StoreUnit_Manage with the parish and the user of the token.
    /// </summary>
    public class StoreUnitRepository(IDapperHandler dapperHandler, UserContextData userContext): IStoreUnitRepository
    {
        #region GET Methods

        /// <summary>Reads one unit through ActionId 4 (Four).</summary>
        /// <param name="id">The unit identifier.</param>
        /// <returns>The unit, or null when it is not visible to the parish.</returns>
        public async Task<StoreUnitResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<StoreUnitResult>(StoredProcedure.StoreUnitManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>Reads one page of units through ActionId 5 (Five): the page, then the total count.</summary>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StoreUnitResult>> GetListAsync(StoreUnitQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StoreUnitManage, parameters, async grid => new PagedResult<StoreUnitResult>
            {
                Items = [.. await grid.ReadAsync<StoreUnitResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds a unit through ActionId 1 (One).</summary>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier, or a refusal code.</returns>
        public async Task<StoreOutcomeResult> AddAsync(StoreUnitDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: StoreLimits.UnitNameMaxLength);
            parameters.Add(Params.StoreUnit.IsActive, input.IsActive, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreUnitManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a unit through ActionId 2 (Two).</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>1 when done, or a refusal code.</returns>
        public async Task<StoreOutcomeResult> UpdateAsync(StoreUnitUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: StoreLimits.UnitNameMaxLength);
            parameters.Add(Params.StoreUnit.IsActive, input.IsActive, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreUnitManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a unit through ActionId 3 (Three).</summary>
        /// <param name="id">The unit identifier.</param>
        /// <returns>1 when done, or a refusal code.</returns>
        public async Task<StoreOutcomeResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StoreOutcomeResult>(StoredProcedure.StoreUnitManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>Starts the parameters of one call: the action, the parish and the user of the token.</summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameters.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
