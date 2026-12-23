namespace CatholicConnect.Parish.Infrastructure.Repositories.ParishProgram
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IParishProgramRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_ParishProgram_Manage through IDapperHandler for the parish of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class ParishProgramRepository(IDapperHandler dapperHandler, UserContextData userContext): IParishProgramRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the programs of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Programs grid.
        /// Request Flow: IParishProgramService.GetProgramsAsync() -> IParishProgramRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the paging, search and sort as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParishProgramManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParishProgramListResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ParishProgramListResult>> GetListAsync(ParishProgramQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.ParishProgramManage, parameters, async grid => new PagedResult<ParishProgramListResult>
            {
                Items = [.. await grid.ReadAsync<ParishProgramListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one program of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IParishProgramService.GetProgramAsync() -> IParishProgramRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A program of another parish is not found.
        /// Repository Interaction: Runs StoredProcedure.ParishProgramManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The program, or null.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The program, or null.</returns>
        public async Task<ParishProgramResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var program = await dapperHandler.QueryFirstOrDefaultAsync<ParishProgramResult>(StoredProcedure.ParishProgramManage, parameters, CommandType.StoredProcedure);
            return program;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a program to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IParishProgramService.AddProgramAsync() -> IParishProgramRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the name in the parish.
        /// Repository Interaction: Runs StoredProcedure.ParishProgramManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a ParishProgramSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<ParishProgramSaveResult> AddAsync(ParishProgramDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            AddProgramParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ParishProgramSaveResult>(StoredProcedure.ParishProgramManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a program of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IParishProgramService.UpdateProgramAsync() -> IParishProgramRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.ParishProgramManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ParishProgramSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<ParishProgramSaveResult> UpdateAsync(ParishProgramUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddProgramParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ParishProgramSaveResult>(StoredProcedure.ParishProgramManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a program of the signed-in user's parish with its activities.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IParishProgramService.DeleteProgramAsync() -> IParishProgramRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy (the legacy deleted by bare id); the activities of the program are deleted in the same transaction (script 951).
        /// Repository Interaction: Runs StoredProcedure.ParishProgramManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ParishProgramSaveStatus.
        /// </remarks>
        /// <param name="id">The program identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<ParishProgramSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<ParishProgramSaveResult>(StoredProcedure.ParishProgramManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action and the parish of the token.
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the columns an add and an update share.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddProgramParameters(DynamicParameters parameters, ParishProgramDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: ParishProgramLimits.NameMaxLength);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.ParishProgram.Status, input.Status, DbType.Byte);
            parameters.Add(Params.ParishProgram.Vision, input.Vision, DbType.String, size: ParishProgramLimits.TextMaxLength);
            parameters.Add(Params.ParishProgram.Mission, input.Mission, DbType.String, size: ParishProgramLimits.TextMaxLength);
            parameters.Add(Params.ParishProgram.Description, input.Description, DbType.String, size: ParishProgramLimits.TextMaxLength);
        }

        #endregion Helpers
    }
}
