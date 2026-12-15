namespace CatholicConnect.Institution.Infrastructure.Repositories.Staff
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffRepository for the Institution microservice (Institutions phase IN3, item IN3-4).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_Staff_Manage (script 827) through IDapperHandler; the institution and the caller (audit, Admin check) come from UserContextData, never from the request.
    /// </summary>
    public class StaffRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the institution's staff.
        /// </summary>
        /// <remarks>
        /// Purpose: The Staff list (server-bound).
        /// Request Flow: StaffService.GetStaffListAsync() -> StaffRepository.GetStaffListAsync() -> SQL Server.
        /// Validation Details: StaffQueryDTOValidator ran before the action.
        /// Business Logic: Paging, search, the sort whitelist and the filters are applied in SQL.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync (the page, then TotalCount).
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StaffListResult>> GetStaffListAsync(StaffQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Staff.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Staff.JobRoleId, query.JobRoleId, DbType.Int32);
            parameters.Add(Params.Staff.Source, query.Source, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid => new PagedResult<StaffListResult> { Items = [.. await grid.ReadAsync<StaffListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one staff row of the institution and the person's role history here.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form and the details page.
        /// Request Flow: StaffService.GetStaffAsync() -> StaffRepository.GetStaffAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A row of another institution reads as no row.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Four through IDapperHandler.QueryMultipleAsync (the row, then the history).
        /// Response Details: The row and its history, or null.
        /// </remarks>
        /// <param name="id">The staff row.</param>
        /// <returns>The row and its history, or null.</returns>
        public async Task<StaffDetailResult?> GetStaffAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid => await grid.ReadFirstOrDefaultAsync<StaffResult>() is { } staff ? new StaffDetailResult { Staff = staff, History = [.. await grid.ReadAsync<StaffHistoryResult>()] } : null, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Searches the members, pastors or religious of the institution's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of the staff form.
        /// Request Flow: StaffService.SearchPeopleAsync() -> StaffRepository.SearchPeopleAsync() -> SQL Server.
        /// Validation Details: StaffPersonQueryDTOValidator ran before the action (source 3 to 5, search of 2 to 100 characters).
        /// Business Logic: The diocese is the institution's (from the token's institution in SQL Server).
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Ten through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The kind of person, the search text and the page.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StaffPersonResult>> SearchPeopleAsync(StaffPersonQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Staff.PersonSource, query.PersonSource, DbType.Byte);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid => new PagedResult<StaffPersonResult> { Items = [.. await grid.ReadAsync<StaffPersonResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Add Staff.
        /// Request Flow: StaffService.AddStaffAsync() -> StaffRepository.AddStaffAsync() -> SQL Server.
        /// Validation Details: StaffDTOValidator ran before the action.
        /// Business Logic: The procedure checks the job role, the picked person (in the diocese), the congregation rule (IN25), duplicates and the one current holder of a Head role (script 927); CreatedBy is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new staff id or a StaffOutcome, with the holder's name for StaffOutcome.HeadRoleTaken.
        /// </remarks>
        /// <param name="input">The person and the row's fields.</param>
        /// <returns>The new staff id or a StaffOutcome, with the holder's name for StaffOutcome.HeadRoleTaken.</returns>
        public async Task<StaffSaveResult> AddStaffAsync(StaffDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Staff.PersonSource, input.PersonSource, DbType.Byte);
            parameters.Add(Params.Staff.PersonId, input.PersonId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: StaffLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: StaffLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: StaffLimits.EmailMaxLength);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: StaffLimits.PhoneMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: StaffLimits.AddressLineMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: StaffLimits.AddressLineMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: StaffLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: StaffLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Staff.JobRoleId, input.JobRoleId, DbType.Int32);
            parameters.Add(Params.Staff.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: StaffLimits.NotesMaxLength);
            return await dapperHandler.QuerySingleAsync<StaffSaveResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a current staff row; a different job role ends it and adds a new one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of Edit Staff.
        /// Request Flow: StaffService.UpdateStaffAsync() -> StaffRepository.UpdateStaffAsync() -> SQL Server.
        /// Validation Details: StaffUpdateDTOValidator ran before the action.
        /// Business Logic: The person's own fields change only for an entered person; a congregation row is refused; a new Head role must have no other current holder (script 927); UpdatedBy is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The id of the current row or a StaffOutcome, with the holder's name for StaffOutcome.HeadRoleTaken.
        /// </remarks>
        /// <param name="input">The row and its fields.</param>
        /// <returns>The id of the current row or a StaffOutcome, with the holder's name for StaffOutcome.HeadRoleTaken.</returns>
        public async Task<StaffSaveResult> UpdateStaffAsync(StaffUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: StaffLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: StaffLimits.NameMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: StaffLimits.EmailMaxLength);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: StaffLimits.PhoneMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: StaffLimits.AddressLineMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: StaffLimits.AddressLineMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: StaffLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: StaffLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Staff.JobRoleId, input.JobRoleId, DbType.Int32);
            parameters.Add(Params.Staff.DateFrom, input.DateFrom, DbType.Date);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: StaffLimits.NotesMaxLength);
            return await dapperHandler.QuerySingleAsync<StaffSaveResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Ends a current staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The End action of the Staff list.
        /// Request Flow: StaffService.EndStaffAsync() -> StaffRepository.EndStaffAsync() -> SQL Server.
        /// Validation Details: StaffEndDTOValidator ran before the action.
        /// Business Logic: The login moves to another current row of the person, or is switched off (IN2 rule); the last Admin is kept.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Six through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1, or a StaffOutcome.
        /// </remarks>
        /// <param name="input">The row and its last day.</param>
        /// <returns>1, or a StaffOutcome.</returns>
        public async Task<int> EndStaffAsync(StaffEndDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Staff.DateTo, input.DateTo, DbType.Date);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Makes a staff row ready for the invitation of Can Sign In.
        /// </summary>
        /// <remarks>
        /// Purpose: The first half of switching Can Sign In on (the second is the invitation, 822 action 1).
        /// Request Flow: StaffService.SetStaffSignInAsync() -> StaffRepository.PrepareSignInAsync() -> SQL Server.
        /// Validation Details: StaffSignInDTOValidator ran before the action.
        /// Business Logic: Admin only (checked in SQL Server against the caller's login); an empty e-mail is taken from the picked person.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Seven through IDapperHandler.QuerySingleAsync.
        /// Response Details: The staff id to invite, or a StaffOutcome.
        /// </remarks>
        /// <param name="id">The staff row.</param>
        /// <returns>The staff id to invite, or a StaffOutcome.</returns>
        public async Task<int> PrepareSignInAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Switches the login of a staff row's person in the institution off.
        /// </summary>
        /// <remarks>
        /// Purpose: Switching Can Sign In off.
        /// Request Flow: StaffService.SetStaffSignInAsync() -> StaffRepository.RevokeSignInAsync() -> SQL Server.
        /// Validation Details: StaffSignInDTOValidator ran before the action.
        /// Business Logic: Admin only; the last Admin is kept; the account flag is cleared when no login is left.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Eight through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1, or a StaffOutcome.
        /// </remarks>
        /// <param name="id">The staff row.</param>
        /// <returns>1, or a StaffOutcome.</returns>
        public async Task<int> RevokeSignInAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Marks or unmarks a staff row as Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Make Admin / Remove Admin action of the Staff list.
        /// Request Flow: StaffService.SetStaffAdminAsync() -> StaffRepository.SetAdminAsync() -> SQL Server.
        /// Validation Details: None beyond the body shape.
        /// Business Logic: Admin only; Institution.InstitutionUser.PortalRole follows the flag; the last Admin is kept.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Nine through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1, or a StaffOutcome.
        /// </remarks>
        /// <param name="input">The row and the flag.</param>
        /// <returns>1, or a StaffOutcome.</returns>
        public async Task<int> SetAdminAsync(StaffAdminDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Staff.IsPortalAdmin, input.IsPortalAdmin, DbType.Boolean);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes a staff row.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Staff list (a row entered by mistake).
        /// Request Flow: StaffService.DeleteStaffAsync() -> StaffRepository.DeleteStaffAsync() -> SQL Server.
        /// Validation Details: StaffIdDTOValidator ran before the action.
        /// Business Logic: As ending: the login moves or is switched off; a congregation row is refused.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1, or a StaffOutcome.
        /// </remarks>
        /// <param name="id">The staff row.</param>
        /// <returns>1, or a StaffOutcome.</returns>
        public async Task<int> DeleteStaffAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
