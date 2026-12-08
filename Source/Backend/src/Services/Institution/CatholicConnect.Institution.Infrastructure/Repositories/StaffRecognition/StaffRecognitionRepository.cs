namespace CatholicConnect.Institution.Infrastructure.Repositories.StaffRecognition
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffRecognitionRepository for the Institution microservice (Role History and Recognition, Institutions phase IN5).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_StaffRecognition_Manage through IDapperHandler; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public class StaffRecognitionRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffRecognitionRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the service record of the person of a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role History tab (role history and years of service) and the milestone suggestions of the Recognition tab.
        /// Request Flow: StaffRecognitionService.GetServiceRecordAsync() -> StaffRecognitionRepository.GetServiceRecordAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: UserContextData.InstitutionId scopes the staff row; the years exclude the gaps between the rows (computed in the procedure).
        /// Repository Interaction: Runs StoredProcedure.StaffRecognitionManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync (the totals, the role
        /// history, the milestones).
        /// Response Details: The service record, or null when the staff row is not found.
        /// </remarks>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>The service record, or null.</returns>
        public async Task<StaffServiceRecordResult?> GetServiceRecordAsync(int staffId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, staffId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffRecognitionManage, parameters, async grid => (await grid.ReadFirstOrDefaultAsync<StaffServiceRecordResult>()) is { } record ? new StaffServiceRecordResult { ServiceDays = record.ServiceDays, YearsOfService = record.YearsOfService, FirstDateFrom = record.FirstDateFrom, IsCurrent = record.IsCurrent, RoleHistory = [.. await grid.ReadAsync<StaffRoleHistoryResult>()], Milestones = [.. await grid.ReadAsync<StaffMilestoneResult>()] } : null, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of a person's recognitions.
        /// </summary>
        /// <remarks>
        /// Purpose: The list of the Recognition tab.
        /// Request Flow: StaffRecognitionService.GetListAsync() -> StaffRecognitionRepository.GetListAsync() -> SQL Server.
        /// Validation Details: StaffRecognitionQueryDTOValidator ran before the action.
        /// Business Logic: UserContextData.InstitutionId scopes the person; the query is passed on as given.
        /// Repository Interaction: Runs StoredProcedure.StaffRecognitionManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync (the page, then the count).
        /// Response Details: The page with the total count.
        /// </remarks>
        /// <param name="query">The person's staff row, paging, search and sort.</param>
        /// <returns>The page with the total count.</returns>
        public async Task<PagedResult<StaffRecognitionResult>> GetListAsync(StaffRecognitionQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, query.StaffId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffRecognitionManage, parameters, async grid => new PagedResult<StaffRecognitionResult> { Items = [.. await grid.ReadAsync<StaffRecognitionResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one recognition with its note.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a recognition.
        /// Request Flow: StaffRecognitionService.GetByIdAsync() -> StaffRecognitionRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An award of another institution is not found.
        /// Repository Interaction: Runs StoredProcedure.StaffRecognitionManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The award, or null.
        /// </remarks>
        /// <param name="id">The award identifier.</param>
        /// <returns>The award, or null.</returns>
        public async Task<StaffRecognitionDetailResult?> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffRecognitionDetailResult>(StoredProcedure.StaffRecognitionManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts a recognition.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of a new recognition, or the confirm of a suggested milestone.
        /// Request Flow: StaffRecognitionService.AddAsync() -> StaffRecognitionRepository.AddAsync() -> SQL Server.
        /// Validation Details: StaffRecognitionDTOValidator ran before the action.
        /// Business Logic: The institution and CreatedBy come from UserContextData; one live award per person and milestone (-3, in the procedure).
        /// Repository Interaction: Runs StoredProcedure.StaffRecognitionManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier, or a refusal (0, -3).
        /// </remarks>
        /// <param name="input">The staff row and the fields.</param>
        /// <returns>The new identifier, or a StaffTrackingOutcome refusal.</returns>
        public async Task<int> AddAsync(StaffRecognitionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.StaffAccess.StaffId, input.StaffId, DbType.Int32);
            parameters.Add(Params.InstitutionDocument.Title, input.Title, DbType.String, size: StaffTrackingLimits.TitleMaxLength);
            parameters.Add(Params.StaffRecognition.AwardedBy, input.AwardedBy, DbType.String, size: StaffTrackingLimits.AwardedByMaxLength);
            parameters.Add(Params.StaffRecognition.AwardedOn, input.AwardedOn, DbType.Date);
            parameters.Add(Params.StaffRecognition.MilestoneYears, input.MilestoneYears, DbType.Byte);
            parameters.Add(Params.StaffRecognition.Note, input.Note, DbType.String, size: StaffTrackingLimits.NotesMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffRecognitionManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a recognition.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of an existing recognition.
        /// Request Flow: StaffRecognitionService.UpdateAsync() -> StaffRecognitionRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: StaffRecognitionUpdateDTOValidator ran before the action.
        /// Business Logic: UpdatedBy comes from UserContextData; one live award per person and milestone (-3).
        /// Repository Interaction: Runs StoredProcedure.StaffRecognitionManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a refusal (0, -3).
        /// </remarks>
        /// <param name="input">The award and the fields.</param>
        /// <returns>The StaffTrackingOutcome.</returns>
        public async Task<int> UpdateAsync(StaffRecognitionUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.InstitutionDocument.Title, input.Title, DbType.String, size: StaffTrackingLimits.TitleMaxLength);
            parameters.Add(Params.StaffRecognition.AwardedBy, input.AwardedBy, DbType.String, size: StaffTrackingLimits.AwardedByMaxLength);
            parameters.Add(Params.StaffRecognition.AwardedOn, input.AwardedOn, DbType.Date);
            parameters.Add(Params.StaffRecognition.MilestoneYears, input.MilestoneYears, DbType.Byte);
            parameters.Add(Params.StaffRecognition.Note, input.Note, DbType.String, size: StaffTrackingLimits.NotesMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffRecognitionManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft) a recognition.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Recognition tab.
        /// Request Flow: StaffRecognitionService.DeleteAsync() -> StaffRecognitionRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: An award of another institution is not found; UpdatedBy comes from UserContextData.
        /// Repository Interaction: Runs StoredProcedure.StaffRecognitionManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or 0.
        /// </remarks>
        /// <param name="id">The award identifier.</param>
        /// <returns>The StaffTrackingOutcome.</returns>
        public async Task<int> DeleteAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffRecognitionManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
