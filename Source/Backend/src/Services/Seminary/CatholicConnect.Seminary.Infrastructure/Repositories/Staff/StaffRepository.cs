namespace CatholicConnect.Seminary.Infrastructure.Repositories.Staff
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Staff_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); passwords go to SQL Server and are never read back;
    ///   only Result DTOs leave this layer.
    /// </summary>
    public class StaffRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the staff of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The staff list.
        /// Request Flow: StaffService.GetListAsync() -> StaffRepository.GetListAsync() -> SQL Server.
        /// Validation Details: StaffQueryDTOValidator ran before the action.
        /// Business Logic: The page values are passed as given; paging, search and sort run in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<StaffListResult>> GetListAsync(StaffQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid => new PagedResult<StaffListResult> { Items = [.. await grid.ReadAsync<StaffListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one staff member of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Staff form.
        /// Request Flow: StaffService.GetByIdAsync() -> StaffRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Seminary scope in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Four through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The staff member, or null.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>The staff member, or null.</returns>
        public async Task<StaffResult?> GetByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the User Rights matrix of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Staff And Rights > User Rights.
        /// Request Flow: StaffService.GetRightsAsync() -> StaffRepository.GetRightsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Every staff member whose access has not ended, with the ticks as comma separated text.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Six through IDapperHandler.QueryAsync.
        /// Response Details: The rows.
        /// </remarks>
        /// <returns>The rows.</returns>
        public async Task<List<UserRightResult>> GetRightsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<UserRightResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure)];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member (and the person's account when it does not exist yet).
        /// </summary>
        /// <remarks>
        /// Purpose: Add Staff.
        /// Request Flow: StaffService.AddAsync() -> StaffRepository.AddAsync() -> SQL Server.
        /// Validation Details: StaffDTOValidator ran before the action.
        /// Business Logic: The seminary and CreatedBy come from the token; the password is passed typed (nvarchar(40)) and encrypted in SQL Server.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.One through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id, or a negative result code.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>The new id or a negative result code.</returns>
        public async Task<int> AddAsync(StaffDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, string.IsNullOrEmpty(input.Password) ? null : input.Password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Common.FirstName, input.FirstName.Trim(), DbType.String, size: SetupLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName.Trim(), DbType.String, size: SetupLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Staff.IsAdmin, input.IsAdmin, DbType.Boolean);
            parameters.Add(Params.Staff.IsFormator, input.IsFormator, DbType.Boolean);
            parameters.Add(Params.Staff.IsFaculty, input.IsFaculty, DbType.Boolean);
            parameters.Add(Params.Staff.HasAdministration, input.HasAdministration, DbType.Boolean);
            parameters.Add(Params.Staff.HasFormationDecisions, input.HasFormationDecisions, DbType.Boolean);
            parameters.Add(Params.Staff.HasConfidentialDocuments, input.HasConfidentialDocuments, DbType.Boolean);
            parameters.Add(Params.Common.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.Common.EndDate, input.EndDate, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a staff member of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Staff.
        /// Request Flow: StaffService.UpdateAsync() -> StaffRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: StaffUpdateDTOValidator ran before the action.
        /// Business Logic: The seminary and UpdatedBy (also the caller compared with the staff member) come from the token.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The staff member.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> UpdateAsync(StaffUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName.Trim(), DbType.String, size: SetupLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName.Trim(), DbType.String, size: SetupLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Staff.IsAdmin, input.IsAdmin, DbType.Boolean);
            parameters.Add(Params.Staff.IsFormator, input.IsFormator, DbType.Boolean);
            parameters.Add(Params.Staff.IsFaculty, input.IsFaculty, DbType.Boolean);
            parameters.Add(Params.Staff.HasAdministration, input.HasAdministration, DbType.Boolean);
            parameters.Add(Params.Staff.HasFormationDecisions, input.HasFormationDecisions, DbType.Boolean);
            parameters.Add(Params.Staff.HasConfidentialDocuments, input.HasConfidentialDocuments, DbType.Boolean);
            parameters.Add(Params.Common.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.Common.EndDate, input.EndDate, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Ends the access of a staff member today.
        /// </summary>
        /// <remarks>
        /// Purpose: End Access.
        /// Request Flow: StaffService.EndAccessAsync() -> StaffRepository.EndAccessAsync() -> SQL Server.
        /// Validation Details: StaffIdDTOValidator ran before the action.
        /// Business Logic: The seminary, UpdatedBy and the caller come from the token.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Three through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> EndAccessAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Saves the User Rights matrix.
        /// </summary>
        /// <remarks>
        /// Purpose: User Rights > Save.
        /// Request Flow: StaffService.SaveRightsAsync() -> StaffRepository.SaveRightsAsync() -> SQL Server.
        /// Validation Details: UserRightsDTOValidator ran before the action.
        /// Business Logic: The rows travel as JSON (CommonMethods.SerializeObject); the seminary and UpdatedBy come from the token.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Seven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number of rows saved.
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>The number of rows saved.</returns>
        public async Task<int> SaveRightsAsync(UserRightsDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Staff.RightsJson, CommonMethods.SerializeObject(input.Rows), DbType.String);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Replaces the password of a staff member's account.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Password.
        /// Request Flow: StaffService.SetPasswordAsync() -> StaffRepository.SetPasswordAsync() -> SQL Server.
        /// Validation Details: StaffPasswordDTOValidator ran before the action.
        /// Business Logic: The password is passed typed (nvarchar(40)) and encrypted in SQL Server; the seminary and UpdatedBy come from the token.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Eight through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The staff member and the password.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> SetPasswordAsync(StaffPasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Password, input.Password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
