namespace CatholicConnect.Parish.Infrastructure.Repositories.Staff
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IStaffRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Staff_Manage through IDapperHandler for the parish, the caller and the caller's role of UserContextData (the role decides which roles
    ///   may be given); only Result DTOs leave this layer; a password travels in its parameter and is encrypted by the procedure.
    /// </summary>
    public class StaffRepository(IDapperHandler dapperHandler, UserContextData userContext): IStaffRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the live, not archived staff of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Staff grid.
        /// Request Flow: IStaffService.GetStaffListAsync() -> IStaffRepository.GetStaffListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the scope, the paging, search and sort as given, and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of StaffBaseResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<StaffBaseResult>> GetStaffListAsync(StaffQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            AddScope(parameters);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid => new PagedResult<StaffBaseResult>
            {
                Items = [.. await grid.ReadAsync<StaffBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one page of the archived staff of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the staff grid of Archive Users.
        /// Request Flow: IStaffService.GetArchivedListAsync() -> IStaffRepository.GetArchivedListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The same scope and paging as the staff list over the archived rows, latest archived first by default.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Nine (archived list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ArchivedStaffResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<ArchivedStaffResult>> GetArchivedListAsync(StaffQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            AddScope(parameters);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid => new PagedResult<ArchivedStaffResult>
            {
                Items = [.. await grid.ReadAsync<ArchivedStaffResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one staff member of the signed-in user's parish with the roles held.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: IStaffService.GetStaffByIdAsync() -> IStaffRepository.GetStaffByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A staff member of another parish, archived or deleted, is not found; the password is never read.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The staff member and the role ids, or null.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The staff member and the roles, or null.</returns>
        public async Task<StaffDetailResult?> GetStaffByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid =>
            {
                var staff = await grid.ReadFirstOrDefaultAsync<StaffResult>();
                var roleIds = (await grid.ReadAsync<int>()).ToList();
                return staff is null ? null : new StaffDetailResult { Staff = staff, RoleIds = roleIds };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the lists of the staff form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Role, Prefix, Blood Group, Mission Parish, Country and State selects and decide whether the Id field is shown.
        /// Request Flow: IStaffService.GetOptionsAsync() -> IStaffRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Seven result sets read in one round trip; the roles are the ones the signed-in user may give.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists and the setting.
        /// </remarks>
        /// <returns>The lists and the setting.</returns>
        public async Task<StaffOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            AddScope(parameters);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.StaffManage, parameters, async grid => new StaffOptionsResult
            {
                Roles = [.. await grid.ReadAsync<LookupResult>()],
                Prefixes = [.. await grid.ReadAsync<LookupResult>()],
                BloodGroups = [.. await grid.ReadAsync<BloodGroupResult>()],
                MissionParishes = [.. await grid.ReadAsync<LookupResult>()],
                Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                States = [.. await grid.ReadAsync<ProfileStateOptionResult>()],
                Setting = await grid.ReadFirstOrDefaultAsync<StaffSettingResult>() ?? new StaffSettingResult()
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored photo file name of a staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the photo.
        /// Request Flow: IStaffService.GetPhotoAsync() -> IStaffRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A staff member of another parish, or one without a photo, gives null.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Ten (photo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The file name, or null.</returns>
        public async Task<string?> GetPhotoFileNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a staff member to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IStaffService.AddStaffAsync() -> IStaffRepository.AddStaffAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the roles go as the table type StoredProcedure.IdType.
        /// Business Logic: Passes the scope (the caller's role decides which roles may be given), UserContextData.UserId as CreatedBy and the stored photo name;
        /// the procedure checks the roles, the address, the mission parish, the code and the sign-in e-mail and inserts the account, the roles, the contact and the
        /// staff rows in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a StaffSaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <param name="photoFileName">The name the service stored the photo under, or null.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<StaffSaveResult> AddStaffAsync(StaffDTO input, string? photoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            using var roles = CreateRoleTable(input.RoleIds);
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: StaffLimits.CodeMaxLength);
            AddStaffParameters(parameters, input, roles);
            parameters.Add(Params.Common.PhotoFileName, photoFileName, DbType.String, size: StaffLimits.PhotoFileNameMaxLength);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StaffSaveResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IStaffService.UpdateStaffAsync() -> IStaffRepository.UpdateStaffAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the scope, UserContextData.UserId as UpdatedBy and the stored photo name (null keeps the current one; RemovePhoto clears it);
        /// the procedure protects the caller's own roles and status and an Admin account, keeps the code, replaces the roles and saves in one transaction.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row with the previous photo file name.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="photoFileName">The name the service stored a new photo under, or null.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<StaffSaveResult> UpdateStaffAsync(StaffUpdateDTO input, string? photoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            using var roles = CreateRoleTable(input.RoleIds);
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddStaffParameters(parameters, input, roles);
            parameters.Add(Params.Common.PhotoFileName, photoFileName, DbType.String, size: StaffLimits.PhotoFileNameMaxLength);
            parameters.Add(Params.Member.RemovePhoto, input.RemovePhoto && photoFileName is null, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StaffSaveResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Archives a staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The archive action of the Staff grid.
        /// Request Flow: IStaffService.ArchiveStaffAsync() -> IStaffRepository.ArchiveStaffAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a staff member of another parish, the caller's own account and an Admin account for a caller who is not Admin,
        /// and switches the account off.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Seven (archive) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a StaffSaveStatus.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome of the archive.</returns>
        public async Task<StaffSaveResult> ArchiveStaffAsync(int id)
        {
            return await RunByIdAsync(DefaultNumber.Seven, id);
        }

        /// <summary>
        /// Restores an archived staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The restore action of the staff grid of Archive Users.
        /// Request Flow: IStaffService.RestoreStaffAsync() -> IStaffRepository.RestoreStaffAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a staff member that is not archived in the parish and an Admin account for a caller who is not Admin, and switches
        /// the account on again.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Eight (restore) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a StaffSaveStatus.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome of the restore.</returns>
        public async Task<StaffSaveResult> RestoreStaffAsync(int id)
        {
            return await RunByIdAsync(DefaultNumber.Eight, id);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a staff member of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Staff grid.
        /// Request Flow: IStaffService.DeleteStaffAsync() -> IStaffRepository.DeleteStaffAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses a staff member of another parish, the caller's own account and an Admin account for a caller who is not Admin,
        /// deletes the account with the staff row and returns the photo the service removes.
        /// Repository Interaction: Runs StoredProcedure.StaffManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a StaffSaveStatus and the photo file name.
        /// </remarks>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<StaffSaveResult> DeleteStaffAsync(int id)
        {
            return await RunByIdAsync(DefaultNumber.Three, id);
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Runs an action that takes the identifier only (delete, archive, restore) and returns its outcome row.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="id">The staff identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<StaffSaveResult> RunByIdAsync(DefaultNumber action, int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<StaffSaveResult>(StoredProcedure.StaffManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds the parish, the caller and the role of the signed-in user (the scope of every staff call; the role decides which roles may be given).
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        public void AddScope(DynamicParameters parameters)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
        }

        /// <summary>
        /// Adds the paging, search and sort parameters of a list.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="query">The query.</param>
        public static void AddPaging(DynamicParameters parameters, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        /// <summary>
        /// Adds the staff columns an add and an update share (the fields of StaffBaseDTO: the profile, the roles, the contact details and the sign-in data).
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        /// <param name="roles">The role table of the call (CreateRoleTable), owned and disposed by the caller after the query ran.</param>
        public static void AddStaffParameters(DynamicParameters parameters, StaffBaseDTO input, DataTable roles)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(roles);
            parameters.Add(Params.Member.PrefixId, input.PrefixId, DbType.Int32);
            parameters.Add(Params.Member.FirstName, input.FirstName, DbType.String, size: StaffLimits.NameMaxLength);
            parameters.Add(Params.Member.MiddleName, input.MiddleName, DbType.String, size: StaffLimits.NameMaxLength);
            parameters.Add(Params.Member.LastName, input.LastName, DbType.String, size: StaffLimits.NameMaxLength);
            parameters.Add(Params.Member.Gender, input.Gender, DbType.Byte);
            parameters.Add(Params.Member.DateOfBirth, input.DateOfBirth, DbType.Date);
            parameters.Add(Params.Member.BloodGroupId, input.BloodGroupId, DbType.Int32);
            parameters.Add(Params.Family.MissionParishId, input.MissionParishId, DbType.Int32);
            parameters.Add(Params.Staff.PrimaryRoleId, input.PrimaryRoleId, DbType.Int32);
            parameters.Add(Params.Staff.Roles, roles.AsTableValuedParameter(StoredProcedure.IdType));
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: ProfileLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: StaffLimits.EmailMaxLength);
            parameters.Add(Params.Common.MailingAddressLine1, input.MailingAddressLine1, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingAddressLine2, input.MailingAddressLine2, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingCity, input.MailingCity, DbType.String, size: ProfileLimits.CityMaxLength);
            parameters.Add(Params.Common.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Common.MailingCountryId, input.MailingCountryId, DbType.Int32);
            parameters.Add(Params.Common.MailingZipCode, input.MailingZipCode, DbType.String, size: ProfileLimits.ZipMaxLength);
            parameters.Add(Params.Profile.IsPhysicalSameAsMailing, input.IsPhysicalSameAsMailing, DbType.Boolean);
            parameters.Add(Params.Profile.PhysicalAddressLine1, input.PhysicalAddressLine1, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Profile.PhysicalAddressLine2, input.PhysicalAddressLine2, DbType.String, size: ProfileLimits.AddressMaxLength);
            parameters.Add(Params.Profile.PhysicalCity, input.PhysicalCity, DbType.String, size: ProfileLimits.CityMaxLength);
            parameters.Add(Params.Profile.PhysicalStateId, input.PhysicalStateId, DbType.Int32);
            parameters.Add(Params.Profile.PhysicalCountryId, input.PhysicalCountryId, DbType.Int32);
            parameters.Add(Params.Profile.PhysicalZipCode, input.PhysicalZipCode, DbType.String, size: ProfileLimits.ZipMaxLength);
            parameters.Add(Params.Member.LoginEmail, input.LoginEmail, DbType.String, size: StaffLimits.EmailMaxLength);
            parameters.Add(Params.Authentication.Password, string.IsNullOrWhiteSpace(input.Password) ? null : input.Password, DbType.String, size: StaffLimits.PasswordMaxLength);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Staff.IsLocked, input.IsLocked, DbType.Boolean);
        }

        /// <summary>
        /// Builds the table-valued parameter of the roles (table type StoredProcedure.IdType), one row per distinct role id.
        /// </summary>
        /// <param name="roleIds">The role ids of the form.</param>
        /// <returns>The table; the caller disposes it after the query ran.</returns>
        public static DataTable CreateRoleTable(IEnumerable<int> roleIds)
        {
            ArgumentNullException.ThrowIfNull(roleIds);
            var roles = new DataTable();
            roles.Columns.Add(nameof(LookupResult.Id), typeof(int));
            foreach (int roleId in roleIds.Distinct())
            {
                roles.Rows.Add(roleId);
            }

            return roles;
        }

        #endregion Helpers
    }
}
