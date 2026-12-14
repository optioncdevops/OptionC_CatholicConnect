namespace CatholicConnect.Parish.Infrastructure.Repositories.Family
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFamilyRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Family_Manage and Parish.usp_Family_BulkUpdate through IDapperHandler for the parish and the caller of UserContextData; only Result DTOs
    ///   leave this layer; a password travels in the table-valued parameter and is encrypted by the procedure.
    /// </summary>
    public class FamilyRepository(IDapperHandler dapperHandler, UserContextData userContext): IFamilyRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the families of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the grid.
        /// Request Flow: IFamilyService.GetFamilyListAsync() -> IFamilyRepository.GetFamilyListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the caller and the role (a Member sees the own family only), the paging, search and sort as given, and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.FamilyManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyBaseResult.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyBaseResult>> GetFamilyListAsync(FamilyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyManage, parameters, async grid => new PagedResult<FamilyBaseResult>
            {
                Items = [.. await grid.ReadAsync<FamilyBaseResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one family of the signed-in user's parish with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form and the members card.
        /// Request Flow: IFamilyService.GetFamilyByIdAsync() -> IFamilyRepository.GetFamilyByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A family of another parish is not found; the members come with the head first, archived ones included.
        /// Repository Interaction: Runs StoredProcedure.FamilyManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The family and its members, or null.
        /// </remarks>
        /// <param name="id">The family identifier.</param>
        /// <returns>The family and its members, or null.</returns>
        public async Task<FamilyDetailResult?> GetFamilyByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyManage, parameters, async grid =>
            {
                var family = await grid.ReadFirstOrDefaultAsync<FamilyResult>();
                var members = await grid.ReadAsync<FamilyMemberRowResult>();
                return family is null ? null : new FamilyDetailResult { Family = family, Members = [.. members] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the lists of the family form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Mission Parish, Country and State selects, decide whether the Id fields are shown, and fill the selects of the Add Member dialog.
        /// Request Flow: IFamilyService.GetOptionsAsync() -> IFamilyRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Eight result sets read in one round trip (the base communities set was removed by script 851).
        /// Repository Interaction: Runs StoredProcedure.FamilyManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists and the setting.
        /// </remarks>
        /// <returns>The lists and the setting.</returns>
        public async Task<FamilyOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            AddScope(parameters);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyManage, parameters, async grid => new FamilyOptionsResult
            {
                MissionParishes = [.. await grid.ReadAsync<LookupResult>()],
                Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                States = [.. await grid.ReadAsync<ProfileStateOptionResult>()],
                Setting = await grid.ReadFirstOrDefaultAsync<FamilySettingResult>() ?? new FamilySettingResult(),
                Prefixes = [.. await grid.ReadAsync<LookupResult>()],
                Ethnicities = [.. await grid.ReadAsync<LookupResult>()],
                BloodGroups = [.. await grid.ReadAsync<BloodGroupResult>()],
                RelationshipTypes = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads one page of the active households of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Household select of the Add Family form when Create As Household is off.
        /// Request Flow: IFamilyService.GetHouseholdsAsync() -> IFamilyRepository.GetHouseholdsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The active, live households of UserContextData.ParishId; search anywhere in the reference and name; sorted by name.
        /// Repository Interaction: Runs StoredProcedure.FamilyManage with ActionId DefaultNumber.Seven (households) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of FamilyHouseholdResult.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<FamilyHouseholdResult>> GetHouseholdsAsync(FamilyHouseholdQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyManage, parameters, async grid => new PagedResult<FamilyHouseholdResult>
            {
                Items = [.. await grid.ReadAsync<FamilyHouseholdResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a family with its first members to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IFamilyService.AddFamilyAsync() -> IFamilyRepository.AddFamilyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the members go as the table type StoredProcedure.FamilyMemberType.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as CreatedBy, Create As Household and, only when it is off, the chosen household;
        /// the procedure checks the codes, the e-mails, the addresses, the sign-in data and the household and inserts everything (with the new household or the
        /// association, script 885) in one transaction.
        /// Repository Interaction: Runs StoredProcedure.FamilyManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a FamilySaveStatus.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome of the insert.</returns>
        public async Task<FamilySaveResult> AddFamilyAsync(FamilyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var members = ToMemberTable(input.Members);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Code, input.Code, DbType.String, size: FamilyLimits.CodeMaxLength);
            AddFamilyParameters(parameters, input);
            parameters.Add(Params.Family.Members, members.AsTableValuedParameter(StoredProcedure.FamilyMemberType));
            parameters.Add(Params.Family.CreateAsHousehold, input.CreateAsHousehold, DbType.Boolean);
            parameters.Add(Params.Common.HouseholdId, input.CreateAsHousehold ? null : input.HouseholdId, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilySaveResult>(StoredProcedure.FamilyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a family of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IFamilyService.UpdateFamilyAsync() -> IFamilyRepository.UpdateFamilyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure checks the head, the e-mail and the addresses, keeps the code and cascades the status to the members.
        /// Repository Interaction: Runs StoredProcedure.FamilyManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a FamilySaveStatus.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome of the update.</returns>
        public async Task<FamilySaveResult> UpdateFamilyAsync(FamilyUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddFamilyParameters(parameters, input);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilySaveResult>(StoredProcedure.FamilyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Changes the filled fields of several families of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the bulk edit.
        /// Request Flow: IFamilyService.BulkUpdateAsync() -> IFamilyRepository.BulkUpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the ids go as the table type StoredProcedure.IdType.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure changes only the fields given and cascades a status change to the members.
        /// Repository Interaction: Runs StoredProcedure.FamilyBulkUpdate through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the number of families changed, or a FamilySaveStatus.
        /// </remarks>
        /// <param name="input">The families and the fields.</param>
        /// <returns>The outcome with the number of families changed.</returns>
        public async Task<FamilySaveResult> BulkUpdateAsync(FamilyBulkUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var ids = new DataTable();
            ids.Columns.Add(nameof(LookupResult.Id), typeof(int));
            foreach (int id in input.FamilyIds.Distinct())
            {
                ids.Rows.Add(id);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Family.Ids, ids.AsTableValuedParameter(StoredProcedure.IdType));
            parameters.Add(Params.Common.HomePhone, input.HomePhone, DbType.String, size: FamilyLimits.PhoneMaxLength);
            parameters.Add(Params.Family.MissionParishId, input.MissionParishId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            parameters.Add(Params.Common.MailingCity, input.MailingCity, DbType.String, size: FamilyLimits.CityMaxLength);
            parameters.Add(Params.Common.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Common.MailingZipCode, input.MailingZipCode, DbType.String, size: FamilyLimits.ZipMaxLength);
            parameters.Add(Params.Common.MailingCountryId, input.MailingCountryId, DbType.Int32);
            parameters.Add(Params.Family.CopyPhysicalToMailing, input.CopyPhysicalToMailing, DbType.Boolean);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilySaveResult>(StoredProcedure.FamilyBulkUpdate, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a family of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: IFamilyService.DeleteFamilyAsync() -> IFamilyRepository.DeleteFamilyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId as UpdatedBy; the procedure refuses a family of another parish and one with live members.
        /// Repository Interaction: Runs StoredProcedure.FamilyManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a FamilySaveStatus.
        /// </remarks>
        /// <param name="id">The family identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        public async Task<FamilySaveResult> DeleteFamilyAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            AddScope(parameters);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<FamilySaveResult>(StoredProcedure.FamilyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Adds the parish, the caller and the role of the signed-in user (the scope of every family call).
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
        /// Adds the family columns an add and an update share (the fields of FamilyBaseDTO).
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddFamilyParameters(DynamicParameters parameters, FamilyBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: FamilyLimits.NameMaxLength);
            parameters.Add(Params.Family.MissionParishId, input.MissionParishId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            AddFamilyAddressParameters(parameters, input);
        }

        /// <summary>
        /// Adds the reachable columns of a family (the fields of FamilyAddressDTO): the home phone, the e-mail, the physical address and the mailing address. The
        /// family add and update and the Head of Family's update on the Family Profile (FamilyProfileRepository) share them.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The home phone, e-mail and addresses.</param>
        public static void AddFamilyAddressParameters(DynamicParameters parameters, FamilyAddressDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.HomePhone, input.HomePhone, DbType.String, size: FamilyLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: FamilyLimits.EmailMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: FamilyLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: FamilyLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.IsMailingSameAsPhysical, input.IsMailingSameAsPhysical, DbType.Boolean);
            parameters.Add(Params.Common.MailingAddressLine1, input.MailingAddressLine1, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingAddressLine2, input.MailingAddressLine2, DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.MailingCity, input.MailingCity, DbType.String, size: FamilyLimits.CityMaxLength);
            parameters.Add(Params.Common.MailingStateId, input.MailingStateId, DbType.Int32);
            parameters.Add(Params.Common.MailingZipCode, input.MailingZipCode, DbType.String, size: FamilyLimits.ZipMaxLength);
            parameters.Add(Params.Common.MailingCountryId, input.MailingCountryId, DbType.Int32);
        }

        /// <summary>
        /// Builds the table-valued parameter of the members of a new family (the columns in the order of Parish.FamilyMemberType; a missing value is DBNull).
        /// </summary>
        /// <param name="members">The members of the form.</param>
        /// <returns>The table to pass as StoredProcedure.FamilyMemberType.</returns>
        public static DataTable ToMemberTable(IReadOnlyList<FamilyMemberDTO> members)
        {
            ArgumentNullException.ThrowIfNull(members);
            var table = new DataTable();
            table.Columns.Add("RowNo", typeof(int));
            table.Columns.Add(nameof(FamilyMemberDTO.Code), typeof(string));
            table.Columns.Add(nameof(FamilyMemberDTO.PrefixId), typeof(int));
            table.Columns.Add(nameof(FamilyMemberDTO.FirstName), typeof(string));
            table.Columns.Add(nameof(FamilyMemberDTO.MiddleName), typeof(string));
            table.Columns.Add(nameof(FamilyMemberDTO.LastName), typeof(string));
            table.Columns.Add(nameof(FamilyMemberDTO.DateOfBirth), typeof(DateTime));
            table.Columns.Add(nameof(FamilyMemberDTO.Gender), typeof(byte));
            table.Columns.Add(nameof(FamilyMemberDTO.IsHispanic), typeof(bool));
            table.Columns.Add(nameof(FamilyMemberDTO.EthnicityId), typeof(int));
            table.Columns.Add(nameof(FamilyMemberDTO.RelationshipTypeId), typeof(int));
            table.Columns.Add(nameof(FamilyMemberDTO.Email), typeof(string));
            table.Columns.Add(nameof(FamilyMemberDTO.Mobile), typeof(string));
            table.Columns.Add(nameof(FamilyMemberDTO.BloodGroupId), typeof(int));
            table.Columns.Add(nameof(FamilyMemberDTO.MaritalStatus), typeof(byte));
            table.Columns.Add(nameof(FamilyMemberDTO.IsHead), typeof(bool));
            table.Columns.Add(nameof(FamilyMemberDTO.HasPortalAccess), typeof(bool));
            table.Columns.Add(nameof(FamilyMemberDTO.LoginEmail), typeof(string));
            table.Columns.Add(nameof(FamilyMemberDTO.Password), typeof(string));
            for (int index = 0; index < members.Count; index++)
            {
                var member = members[index];
                table.Rows.Add(index + 1, Value(member.Code), Value(member.PrefixId), member.FirstName, Value(member.MiddleName), member.LastName, Value(member.DateOfBirth), Value(member.Gender), Value(member.IsHispanic),
                    member.EthnicityId, member.RelationshipTypeId, Value(member.Email), member.Mobile, Value(member.BloodGroupId), Value(member.MaritalStatus), member.IsHead, member.HasPortalAccess, Value(member.LoginEmail), Value(member.Password));
            }

            return table;
        }

        /// <summary>
        /// The value of a DataTable cell: DBNull for a missing value, else the value itself.
        /// </summary>
        /// <param name="value">The value of the form.</param>
        /// <returns>The cell value.</returns>
        public static object Value(object? value)
        {
            return value ?? DBNull.Value;
        }

        #endregion Helpers
    }
}
