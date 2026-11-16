namespace CatholicConnect.Parish.Infrastructure.Repositories.WorshipPlanner
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IRehearsalRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Rehearsal_Manage through IDapperHandler for the parish of UserContextData (the service of an existing rehearsal is the rehearsal's,
    ///   never the request's); only Result DTOs leave this layer.
    /// </summary>
    public class RehearsalRepository(IDapperHandler dapperHandler, UserContextData userContext): IRehearsalRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the rehearsals of a worship service of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Rehearsals grid of a service.
        /// Request Flow: IRehearsalService.GetRehearsalsAsync() -> IRehearsalRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live rehearsals by date and start with the title of the schedule item; a service of another parish has no rows (a few dozen,
        /// unpaged).
        /// Repository Interaction: Runs StoredProcedure.RehearsalManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryAsync.
        /// Response Details: The rehearsals.
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The rehearsals.</returns>
        public async Task<List<RehearsalListResult>> GetListAsync(int serviceId)
        {
            var parameters = Scope(DefaultNumber.Five);
            parameters.Add(Params.WorshipPlanner.ServiceId, serviceId, DbType.Int32);
            var rehearsals = await dapperHandler.QueryAsync<RehearsalListResult>(StoredProcedure.RehearsalManage, parameters, CommandType.StoredProcedure);
            return [.. rehearsals];
        }

        /// <summary>
        /// Reads one rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the rehearsal form.
        /// Request Flow: IRehearsalService.GetRehearsalAsync() -> IRehearsalRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A rehearsal of another parish, or of a deleted service, returns no row.
        /// Repository Interaction: Runs StoredProcedure.RehearsalManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The rehearsal, or null.
        /// </remarks>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>The rehearsal, or null.</returns>
        public async Task<RehearsalResult?> GetByIdAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var rehearsal = await dapperHandler.QueryFirstOrDefaultAsync<RehearsalResult>(StoredProcedure.RehearsalManage, parameters, CommandType.StoredProcedure);
            return rehearsal;
        }

        /// <summary>
        /// Reads the schedule items of a worship service for the Schedule select of the rehearsal form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Schedule select.
        /// Request Flow: IRehearsalService.GetOptionsAsync() -> IRehearsalRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live items of the service by order number; a service of another parish has no rows.
        /// Repository Interaction: Runs StoredProcedure.RehearsalManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryAsync.
        /// Response Details: The items.
        /// </remarks>
        /// <param name="serviceId">The worship service.</param>
        /// <returns>The items.</returns>
        public async Task<List<WorshipItemOptionResult>> GetOptionsAsync(int serviceId)
        {
            var parameters = Scope(DefaultNumber.Six);
            parameters.Add(Params.WorshipPlanner.ServiceId, serviceId, DbType.Int32);
            var items = await dapperHandler.QueryAsync<WorshipItemOptionResult>(StoredProcedure.RehearsalManage, parameters, CommandType.StoredProcedure);
            return [.. items];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a rehearsal to a worship service of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the rehearsal form in add mode.
        /// Request Flow: IRehearsalService.AddRehearsalAsync() -> IRehearsalRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy; the procedure checks the service and the schedule item (of the
        /// service).
        /// Repository Interaction: Runs StoredProcedure.RehearsalManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the service.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> AddAsync(RehearsalDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One);
            parameters.Add(Params.WorshipPlanner.ServiceId, input.ServiceId, DbType.Int32);
            AddRehearsalParameters(parameters, input);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.RehearsalManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the rehearsal form in edit mode.
        /// Request Flow: IRehearsalService.UpdateRehearsalAsync() -> IRehearsalRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the service is the rehearsal's, the item must be of it.
        /// Repository Interaction: Runs StoredProcedure.RehearsalManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> UpdateAsync(RehearsalUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddRehearsalParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.RehearsalManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a rehearsal.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Rehearsals grid.
        /// Request Flow: IRehearsalService.DeleteRehearsalAsync() -> IRehearsalRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.RehearsalManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a WorshipPlannerSaveStatus.
        /// </remarks>
        /// <param name="id">The rehearsal identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<WorshipPlannerSaveResult> DeleteAsync(int id)
        {
            var parameters = Scope(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<WorshipPlannerSaveResult>(StoredProcedure.RehearsalManage, parameters, CommandType.StoredProcedure);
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
        public static void AddRehearsalParameters(DynamicParameters parameters, RehearsalBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.WorshipPlanner.ItemId, input.ItemId, DbType.Int32);
            parameters.Add(Params.WorshipPlanner.Title, input.Title, DbType.String, size: WorshipPlannerLimits.TitleMaxLength);
            parameters.Add(Params.WorshipPlanner.RehearsalDate, input.RehearsalDate, DbType.Date);
            parameters.Add(Params.WorshipPlanner.StartsAt, input.StartsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.EndsAt, input.EndsAt, DbType.Time);
            parameters.Add(Params.WorshipPlanner.StatusId, input.StatusId, DbType.Byte);
            parameters.Add(Params.WorshipPlanner.Description, input.Description, DbType.String, size: WorshipPlannerLimits.DescriptionMaxLength);
        }

        #endregion Helpers
    }
}
