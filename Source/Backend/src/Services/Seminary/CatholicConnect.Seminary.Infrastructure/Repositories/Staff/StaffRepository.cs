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

        /// <summary>
        /// Reads the lists of the Add Staff and Edit Staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role, Prefix, Country and State dropdowns.
        /// Request Flow: StaffService.GetOptionsAsync() -> StaffRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The roles are defined in Seminary.usp_Staff_Manage (script 647); the prefixes, countries and states are the active rows of the dbo lists.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Nine through IDapperHandler.QueryMultipleAsync (four result sets: roles, prefixes, countries, states).
        /// Response Details: The four lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<StaffOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid => new StaffOptionsResult { Roles = [.. await grid.ReadAsync<StaffRoleResult>()], Prefixes = [.. await grid.ReadAsync<StaffOptionResult>()], Countries = [.. await grid.ReadAsync<StaffOptionResult>()], States = [.. await grid.ReadAsync<StaffStateOptionResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the stored file name of a staff member's photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo shown on the staff form.
        /// Request Flow: StaffService.GetPhotoAsync() -> StaffRepository.GetPhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Seminary scope in SQL Server; the name is generated by the server and never leaves the service.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Ten through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The stored file name, or null without a photo.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <returns>The stored file name, or null.</returns>
        public async Task<string?> GetPhotoNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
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
            parameters.Add(Params.Staff.RoleIds, CommonMethods.SerializeObject(input.RoleIds), DbType.String, size: SetupLimits.RoleIdsMaxLength);
            parameters.Add(Params.Staff.PrefixId, input.PrefixId, DbType.Int32);
            parameters.Add(Params.Common.MiddleName, input.MiddleName?.Trim(), DbType.String, size: SetupLimits.PersonNameMaxLength);
            parameters.Add(Params.Staff.Gender, input.Gender, DbType.Byte);
            parameters.Add(Params.Common.DateOfBirth, input.DateOfBirth, DbType.Date);
            parameters.Add(Params.Staff.ContactEmail, input.ContactEmail?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City?.Trim(), DbType.String, size: SetupLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode?.Trim(), DbType.String, size: SetupLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Staff.MailingSameAsAddress, input.MailingSameAsAddress, DbType.Boolean);
            parameters.Add(Params.Staff.MailingAddressLine1, input.MailingAddressLine1?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Staff.MailingAddressLine2, input.MailingAddressLine2?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Staff.MailingCity, input.MailingCity?.Trim(), DbType.String, size: SetupLimits.CityMaxLength);
            parameters.Add(Params.Staff.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Staff.MailingZipCode, input.MailingZipCode?.Trim(), DbType.String, size: SetupLimits.ZipMaxLength);
            parameters.Add(Params.Staff.MailingCountryId, input.MailingCountryId, DbType.Int32);
            parameters.Add(Params.Staff.Notes, input.Notes?.Trim(), DbType.String, size: SetupLimits.StaffNotesMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Staff.IsLocked, input.IsLocked, DbType.Boolean);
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
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.FirstName, input.FirstName.Trim(), DbType.String, size: SetupLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName.Trim(), DbType.String, size: SetupLimits.PersonNameMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Staff.RoleIds, CommonMethods.SerializeObject(input.RoleIds), DbType.String, size: SetupLimits.RoleIdsMaxLength);
            parameters.Add(Params.Staff.PrefixId, input.PrefixId, DbType.Int32);
            parameters.Add(Params.Common.MiddleName, input.MiddleName?.Trim(), DbType.String, size: SetupLimits.PersonNameMaxLength);
            parameters.Add(Params.Staff.Gender, input.Gender, DbType.Byte);
            parameters.Add(Params.Common.DateOfBirth, input.DateOfBirth, DbType.Date);
            parameters.Add(Params.Staff.ContactEmail, input.ContactEmail?.Trim(), DbType.String, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City?.Trim(), DbType.String, size: SetupLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode?.Trim(), DbType.String, size: SetupLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Staff.MailingSameAsAddress, input.MailingSameAsAddress, DbType.Boolean);
            parameters.Add(Params.Staff.MailingAddressLine1, input.MailingAddressLine1?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Staff.MailingAddressLine2, input.MailingAddressLine2?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Staff.MailingCity, input.MailingCity?.Trim(), DbType.String, size: SetupLimits.CityMaxLength);
            parameters.Add(Params.Staff.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Staff.MailingZipCode, input.MailingZipCode?.Trim(), DbType.String, size: SetupLimits.ZipMaxLength);
            parameters.Add(Params.Staff.MailingCountryId, input.MailingCountryId, DbType.Int32);
            parameters.Add(Params.Staff.Notes, input.Notes?.Trim(), DbType.String, size: SetupLimits.StaffNotesMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Staff.IsLocked, input.IsLocked, DbType.Boolean);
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

        /// <summary>
        /// Stores or removes the photo file name of a staff member.
        /// </summary>
        /// <remarks>
        /// Purpose: Save and remove the staff photo.
        /// Request Flow: StaffService.SavePhotoAsync() and DeletePhotoAsync() -> StaffRepository.SetPhotoAsync() -> SQL Server.
        /// Validation Details: The file was checked (type by its first bytes, size) before.
        /// Business Logic: The seminary and UpdatedBy come from the token; the procedure answers the file name it replaced so the service can delete that file.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Eleven through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: 1 with the replaced file name, or -6 when the staff member is not found.
        /// </remarks>
        /// <param name="id">The Seminary.Staff identifier.</param>
        /// <param name="fileName">The new stored file name, or null to remove the photo.</param>
        /// <returns>The result code and the replaced file name.</returns>
        public async Task<StaffPhotoSetResult> SetPhotoAsync(int id, string? fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Staff.PhotoFileName, fileName, DbType.String, size: SetupLimits.StaffPhotoFileNameMaxLength);
            return await dapperHandler.QueryFirstOrDefaultAsync<StaffPhotoSetResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure) ?? new StaffPhotoSetResult { Result = SetupLimits.ResultNotFound };
        }

        /// <summary>
        /// Makes the sign-in account of a staff member active or inactive.
        /// </summary>
        /// <remarks>
        /// Purpose: The Active switch of the staff list.
        /// Request Flow: StaffService.SetActiveAsync() -> StaffRepository.SetActiveAsync() -> SQL Server.
        /// Validation Details: StaffActiveDTOValidator ran before the action.
        /// Business Logic: The seminary and UpdatedBy (also the caller compared with the staff member) come from the token; only the account's IsActive changes.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Twelve through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code (-6 not found, -7 the Administrator or the caller cannot be made inactive).
        /// </remarks>
        /// <param name="input">The staff member and the value.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> SetActiveAsync(StaffActiveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
