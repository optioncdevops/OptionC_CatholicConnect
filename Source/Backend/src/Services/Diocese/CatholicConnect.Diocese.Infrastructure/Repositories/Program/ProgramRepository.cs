namespace CatholicConnect.Diocese.Infrastructure.Repositories.Program
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IProgramRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Program_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class ProgramRepository(IDapperHandler dapperHandler, UserContextData userContext): IProgramRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's programs.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the program list.
        /// Request Flow: IProgramService.GetProgramListAsync() -> IProgramRepository.GetProgramListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ProgramSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ProgramSummaryResult>> GetProgramListAsync(ProgramQueryDTO query)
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
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ProgramManage, parameters, async grid => new PagedResult<ProgramSummaryResult>
            {
                Items = [.. await grid.ReadAsync<ProgramSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the program edit form.
        /// Request Flow: IProgramService.GetProgramByIdAsync() -> IProgramRepository.GetProgramByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so a program of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The program, or null.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The program or null.</returns>
        public async Task<ProgramResult?> GetProgramByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var program = await dapperHandler.QueryFirstOrDefaultAsync<ProgramResult>(StoredProcedure.ProgramManage, parameters, CommandType.StoredProcedure);
            return program;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a program to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IProgramService.AddProgramAsync() -> IProgramRepository.AddProgramAsync() -> SQL Server.
        /// Validation Details: None; the validators checked the shape, the procedure checks the name.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as CreatedBy.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id when positive, or -99 when the name exists.
        /// </remarks>
        /// <param name="input">The values of the new program.</param>
        /// <returns>The new id or a negative code.</returns>
        public async Task<int> AddProgramAsync(ProgramDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = ProgramParameters.ForSave(input, (int)DefaultNumber.One, userContext.DioceseId);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ProgramManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a program of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IProgramService.UpdateProgramAsync() -> IProgramRepository.UpdateProgramAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or NameExists.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome.</returns>
        public async Task<ProgramSaveStatus> UpdateProgramAsync(ProgramUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = ProgramParameters.ForSave(input, (int)DefaultNumber.Two, userContext.DioceseId);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ProgramManage, parameters, CommandType.StoredProcedure);
            return (ProgramSaveStatus)status;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a program of the diocese (soft delete) unless it has live activities.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IProgramService.DeleteProgramAsync() -> IProgramRepository.DeleteProgramAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ProgramManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: Done, NotFound or HasActivities.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<ProgramSaveStatus> DeleteProgramAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ProgramManage, parameters, CommandType.StoredProcedure);
            return (ProgramSaveStatus)status;
        }

        #endregion DELETE Methods
    }
}
