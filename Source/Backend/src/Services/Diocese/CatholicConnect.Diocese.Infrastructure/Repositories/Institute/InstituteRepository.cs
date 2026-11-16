namespace CatholicConnect.Diocese.Infrastructure.Repositories.Institute
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstituteRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Institute_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class InstituteRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstituteRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's institutes.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the institute list.
        /// Request Flow: IInstituteService.GetInstituteListAsync() -> IInstituteRepository.GetInstituteListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of InstituteSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<InstituteSummaryResult>> GetInstituteListAsync(InstituteQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.InstituteManage, parameters, async grid => new PagedResult<InstituteSummaryResult>
            {
                Items = [.. await grid.ReadAsync<InstituteSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the institute edit form.
        /// Request Flow: IInstituteService.GetInstituteByIdAsync() -> IInstituteRepository.GetInstituteByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so an institute of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The institute, or null.
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>The institute or null.</returns>
        public async Task<InstituteResult?> GetInstituteByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var institute = await dapperHandler.QueryFirstOrDefaultAsync<InstituteResult>(StoredProcedure.InstituteManage, parameters, CommandType.StoredProcedure);
            return institute;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an institute to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IInstituteService.AddInstituteAsync() -> IInstituteRepository.AddInstituteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a negative InstituteSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new institute.</param>
        /// <returns>The new identifier, or a negative status.</returns>
        public async Task<int> AddInstituteAsync(InstituteDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: InstituteLimits.CodeMaxLength);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: InstituteLimits.NameMaxLength);
            parameters.Add(Params.Institute.ManageBy, input.ManageBy, DbType.Byte);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InstituteManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IInstituteService.UpdateInstituteAsync() -> IInstituteRepository.UpdateInstituteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: An InstituteSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<InstituteSaveStatus> UpdateInstituteAsync(InstituteUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: InstituteLimits.CodeMaxLength);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: InstituteLimits.NameMaxLength);
            parameters.Add(Params.Institute.ManageBy, input.ManageBy, DbType.Byte);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InstituteManage, parameters, CommandType.StoredProcedure);
            return (InstituteSaveStatus)status;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) an institute of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IInstituteService.DeleteInstituteAsync() -> IInstituteRepository.DeleteInstituteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.InstituteManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: InstituteSaveStatus.Done or NotFound.
        /// </remarks>
        /// <param name="id">The institute identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<InstituteSaveStatus> DeleteInstituteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.InstituteManage, parameters, CommandType.StoredProcedure);
            return (InstituteSaveStatus)status;
        }

        #endregion DELETE Methods
    }
}
