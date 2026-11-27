namespace CatholicConnect.Diocese.Infrastructure.Repositories.Staff
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Staff_Manage through IDapperHandler; the diocese, the caller and the audit user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class StaffRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the staff directory of the signed-in user's diocese: every diocese-portal account (the administrator and the staff) with the role.
        /// </summary>
        /// <remarks>
        /// Purpose: The Staff Details list.
        /// Request Flow: IStaffService.GetStaffListAsync() -> StaffRepository.GetStaffListAsync() -> SQL Server.
        /// Validation Details: None; the query was validated by the API.
        /// Business Logic: Passes the paging, search and sort values and UserContextData.DioceseId; the procedure pages, sorts and searches in SQL.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page of StaffSummaryResult rows and the total count.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StaffSummaryResult>> GetStaffListAsync(StaffQueryDTO query)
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
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid => new PagedResult<StaffSummaryResult>
            {
                Items = [.. await grid.ReadAsync<StaffSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns one staff member of the diocese with the role ids.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Staff form.
        /// Request Flow: IStaffService.GetStaffByIdAsync() -> StaffRepository.GetStaffByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the id and UserContextData.DioceseId; a staff member of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync (two result sets).
        /// Response Details: A StaffDetailResult, or null when not found.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The staff member, or null.</returns>
        public async Task<StaffDetailResult?> GetStaffByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid =>
            {
                var staff = await grid.ReadFirstOrDefaultAsync<StaffResult>();
                List<int> roleIds = [.. await grid.ReadAsync<int>()];
                return staff is null ? null : new StaffDetailResult { Staff = staff, RoleIds = roleIds };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Returns the lists of the Add and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form.
        /// Request Flow: IStaffService.GetStaffOptionsAsync() -> StaffRepository.GetStaffOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The roles, parishes and mission parishes are those of UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync (eight result sets, read in order).
        /// Response Details: A StaffOptionsResult.
        /// </remarks>
        /// <returns>The form lists and the code setting.</returns>
        public async Task<StaffOptionsResult> GetStaffOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid =>
            {
                List<LookupResult> roles = [.. await grid.ReadAsync<LookupResult>()];
                List<LookupResult> prefixes = [.. await grid.ReadAsync<LookupResult>()];
                List<LookupResult> bloodGroups = [.. await grid.ReadAsync<LookupResult>()];
                List<StaffParishOptionResult> parishes = [.. await grid.ReadAsync<StaffParishOptionResult>()];
                List<StaffMissionParishOptionResult> missionParishes = [.. await grid.ReadAsync<StaffMissionParishOptionResult>()];
                List<LookupResult> countries = [.. await grid.ReadAsync<LookupResult>()];
                List<StateLookupResult> states = [.. await grid.ReadAsync<StateLookupResult>()];
                var codeSetting = await grid.ReadFirstOrDefaultAsync<StaffCodeSettingResult>() ?? new StaffCodeSettingResult();
                return new StaffOptionsResult
                {
                    Roles = roles,
                    Prefixes = prefixes,
                    BloodGroups = bloodGroups,
                    Parishes = parishes,
                    MissionParishes = missionParishes,
                    Countries = countries,
                    States = states,
                    CodeSetting = codeSetting
                };
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Returns the stored photo name of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the photo of a staff member.
        /// Request Flow: IStaffService.GetPhotoAsync() -> StaffRepository.GetPhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Limited to a live staff member of UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Nine through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The name, or null when the staff member is not found.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The stored file name holder, or null.</returns>
        public async Task<StaffFileNameResult?> GetPhotoNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var names = await dapperHandler.QueryFirstOrDefaultAsync<StaffFileNameResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
            return names;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member: the account, the roles, the profile and the staff row in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Add Staff form.
        /// Request Flow: IStaffService.AddStaffAsync() -> StaffRepository.AddStaffAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated by the API and the procedure checks the database rules.
        /// Business Logic: Passes the fields, the roles as a JSON array, UserContextData.DioceseId and UserContextData.UserId as the creator; the password is encrypted in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new account id (above zero), or a negative StaffSaveStatus code.
        /// </remarks>
        /// <param name="input">The staff member to add.</param>
        /// <returns>The new account id, or a negative result code.</returns>
        public async Task<int> AddStaffAsync(StaffDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = StaffParameters.ForSave(input, (int)DefaultNumber.One, userContext.DioceseId, userContext.UserId, input.Password);
            parameters.Add(Params.Common.Code, string.IsNullOrWhiteSpace(input.Code) ? null : input.Code, DbType.String, size: StaffLimits.CodeMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a staff member: the account, the roles and the profile in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Edit Staff form.
        /// Request Flow: IStaffService.UpdateStaffAsync() -> StaffRepository.UpdateStaffAsync() -> SQL Server.
        /// Validation Details: None; the DTO was validated by the API and the procedure checks the database rules.
        /// Business Logic: Passes the fields, UserContextData.DioceseId, UserContextData.UserId as the caller and the updater; the password is sent only when one was typed.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A StaffSaveStatus (Done, NotFound or a rule code).
        /// </remarks>
        /// <param name="input">The staff member to update.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<StaffSaveStatus> UpdateStaffAsync(StaffUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = StaffParameters.ForSave(input, (int)DefaultNumber.Two, userContext.DioceseId, userContext.UserId, string.IsNullOrEmpty(input.Password) ? null : input.Password);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
            return (StaffSaveStatus)status;
        }

        /// <summary>
        /// Records the stored photo name of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload.
        /// Request Flow: IStaffService.SavePhotoAsync() -> StaffRepository.SavePhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The previous name is returned so the service can remove the replaced file.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Seven through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: A StaffFileOutcomeResult.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <param name="storedName">The server-chosen file name.</param>
        /// <returns>The outcome and the replaced file name.</returns>
        public async Task<StaffFileOutcomeResult> SavePhotoNameAsync(int id, string storedName)
        {
            ArgumentNullException.ThrowIfNull(storedName);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FileName, storedName, DbType.String, size: StaffLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<StaffFileOutcomeResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new StaffFileOutcomeResult();
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a staff member (soft delete of the staff row, the person and the account).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of the Staff Details list.
        /// Request Flow: IStaffService.DeleteStaffAsync() -> StaffRepository.DeleteStaffAsync() -> SQL Server.
        /// Validation Details: None; the procedure refuses the caller's own account.
        /// Business Logic: Passes the id, UserContextData.DioceseId, UserContextData.UserId as the caller and the audit user.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A StaffSaveStatus (Done, NotFound or OwnAccount).
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<StaffSaveStatus> DeleteStaffAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.CallerId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
            return (StaffSaveStatus)status;
        }

        /// <summary>
        /// Clears the stored photo name of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo delete.
        /// Request Flow: IStaffService.DeletePhotoAsync() -> StaffRepository.ClearPhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The removed name is returned so the service can remove the file.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Eight through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: A StaffFileOutcomeResult.
        /// </remarks>
        /// <param name="id">The account id of the staff member.</param>
        /// <returns>The outcome and the removed file name.</returns>
        public async Task<StaffFileOutcomeResult> ClearPhotoNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<StaffFileOutcomeResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new StaffFileOutcomeResult();
        }

        #endregion DELETE Methods
    }
}
