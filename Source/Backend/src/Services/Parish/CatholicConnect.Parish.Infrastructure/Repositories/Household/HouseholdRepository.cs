namespace CatholicConnect.Parish.Infrastructure.Repositories.Household
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IHouseholdRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Household_Manage through IDapperHandler for the parish of UserContextData, the families as the table type Parish.IdType; only Result
    ///   DTOs leave this layer.
    /// </summary>
    public class HouseholdRepository(IDapperHandler dapperHandler, UserContextData userContext): IHouseholdRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the live households of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the household grid.
        /// Request Flow: IHouseholdService.GetHouseholdsAsync() -> IHouseholdRepository.GetHouseholdsAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, the status filter, the paging, search and sort as given, and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of HouseholdListResult.
        /// </remarks>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<HouseholdListResult>> GetHouseholdsAsync(HouseholdQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Five);
            parameters.Add(Params.Common.IsActive, query.IsActive, DbType.Boolean);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.HouseholdManage, parameters, async grid => new PagedResult<HouseholdListResult>
            {
                Items = [.. await grid.ReadAsync<HouseholdListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads a household of the signed-in user's parish with its families, members and history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the details page and the edit form.
        /// Request Flow: IHouseholdService.GetHouseholdAsync() -> IHouseholdRepository.GetHouseholdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Four result sets in one round trip; a household of another parish or a deleted one has no rows.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Four (details) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The details, or null.
        /// </remarks>
        /// <param name="id">The household identifier.</param>
        /// <returns>The details, or null.</returns>
        public async Task<HouseholdDetailResult?> GetHouseholdAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Four);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.HouseholdManage, parameters, async grid =>
            {
                var household = await grid.ReadFirstOrDefaultAsync<HouseholdResult>();
                var families = await grid.ReadAsync<HouseholdFamilyResult>();
                var members = await grid.ReadAsync<HouseholdMemberResult>();
                var history = await grid.ReadAsync<HouseholdHistoryResult>();
                return household is null ? null : new HouseholdDetailResult { Household = household, Families = [.. families], Members = [.. members], History = [.. history] };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the lists of the household form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects of the household form and default them to the parish's.
        /// Request Flow: IHouseholdService.GetOptionsAsync() -> IHouseholdRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Three result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The lists and the defaults.
        /// </remarks>
        /// <returns>The lists and the defaults.</returns>
        public async Task<HouseholdOptionsResult> GetOptionsAsync()
        {
            var parameters = NewParameters(DefaultNumber.Six);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.HouseholdManage, parameters, async grid => new HouseholdOptionsResult
            {
                Countries = [.. await grid.ReadAsync<ProfileCountryOptionResult>()],
                States = [.. await grid.ReadAsync<ProfileStateOptionResult>()],
                Setting = await grid.ReadFirstOrDefaultAsync<HouseholdSettingResult>() ?? new HouseholdSettingResult()
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads one page of the families of the signed-in user's parish that may join a household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the families picker of the add form and of the Associate Family dialog.
        /// Request Flow: IHouseholdService.GetFamilyChoicesAsync() -> IHouseholdRepository.GetFamilyChoicesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Live, active families in no household; the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Seven (family choices) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of HouseholdFamilyChoiceResult.
        /// </remarks>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<HouseholdFamilyChoiceResult>> GetFamilyChoicesAsync(HouseholdFamilyChoiceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = NewParameters(DefaultNumber.Seven);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.HouseholdManage, parameters, async grid => new PagedResult<HouseholdFamilyChoiceResult>
            {
                Items = [.. await grid.ReadAsync<HouseholdFamilyChoiceResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the members who may become Head of Household.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Head Of Household select of the add form and of the Change Head Of Household dialog.
        /// Request Flow: IHouseholdService.GetHeadCandidatesAsync() -> IHouseholdRepository.GetHeadCandidatesAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The families go as Parish.IdType rows (each once); the procedure keeps only live families of the parish and applies rule F17.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Eight (head candidates) through IDapperHandler.QueryAsync.
        /// Response Details: The eligible members.
        /// </remarks>
        /// <param name="query">The household (optional) and the families chosen in the form.</param>
        /// <returns>The eligible members.</returns>
        public async Task<List<HouseholdHeadCandidateResult>> GetHeadCandidatesAsync(HouseholdHeadCandidateQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            using var families = ToFamilyTable(query.FamilyIds);
            var parameters = NewParameters(DefaultNumber.Eight);
            parameters.Add(Params.Common.Id, query.HouseholdId, DbType.Int32);
            parameters.Add(Params.Household.FamilyIds, families.AsTableValuedParameter(StoredProcedure.IdType));
            var candidates = await dapperHandler.QueryAsync<HouseholdHeadCandidateResult>(StoredProcedure.HouseholdManage, parameters, CommandType.StoredProcedure);
            return [.. candidates];
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a household to the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IHouseholdService.AddHouseholdAsync() -> IHouseholdRepository.AddHouseholdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the families go as the table type Parish.IdType.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId; the procedure checks the address, the families and the head, generates the
        /// code and inserts the household and its associations in one transaction.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.One (add) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a HouseholdSaveStatus and the new identifier.
        /// </remarks>
        /// <param name="input">The add form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        public async Task<HouseholdSaveResult> AddHouseholdAsync(HouseholdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var families = ToFamilyTable(input.FamilyIds);
            var parameters = NewParameters(DefaultNumber.One);
            AddHouseholdParameters(parameters, input);
            parameters.Add(Params.Household.HeadMemberId, input.HeadMemberId, DbType.Int32);
            parameters.Add(Params.Household.FamilyIds, families.AsTableValuedParameter(StoredProcedure.IdType));
            var outcome = await dapperHandler.QuerySingleAsync<HouseholdSaveResult>(StoredProcedure.HouseholdManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Adds a family to a household of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Associate Family dialog.
        /// Request Flow: IHouseholdService.AssociateFamilyAsync() -> IHouseholdRepository.AssociateFamilyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses an inactive household and a family that is not free, under a lock of the household row.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Nine (associate family) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The household and the family.</param>
        /// <returns>The outcome.</returns>
        public async Task<HouseholdSaveResult> AssociateFamilyAsync(HouseholdFamilyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Nine);
            parameters.Add(Params.Common.Id, input.HouseholdId, DbType.Int32);
            parameters.Add(Params.Common.FamilyId, input.FamilyId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<HouseholdSaveResult>(StoredProcedure.HouseholdManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Ends the association of a family with a household of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Remove Family Association dialog.
        /// Request Flow: IHouseholdService.RemoveFamilyAsync() -> IHouseholdRepository.RemoveFamilyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure refuses the family of the Head of Household; the family itself is never changed.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Ten (remove family) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The household, the family and the reason.</param>
        /// <returns>The outcome.</returns>
        public async Task<HouseholdSaveResult> RemoveFamilyAsync(HouseholdFamilyRemoveDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Ten);
            parameters.Add(Params.Common.Id, input.HouseholdId, DbType.Int32);
            parameters.Add(Params.Common.FamilyId, input.FamilyId, DbType.Int32);
            parameters.Add(Params.Household.Reason, input.Reason.Trim(), DbType.String, size: HouseholdLimits.RemoveReasonMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<HouseholdSaveResult>(StoredProcedure.HouseholdManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Makes an eligible member the Head of Household of a household of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Change Head Of Household dialog.
        /// Request Flow: IHouseholdService.ChangeHeadAsync() -> IHouseholdRepository.ChangeHeadAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks rule F17 under a lock of the household row; no family relationship changes.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Eleven (change head) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The household and the new head.</param>
        /// <returns>The outcome.</returns>
        public async Task<HouseholdSaveResult> ChangeHeadAsync(HouseholdHeadChangeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Eleven);
            parameters.Add(Params.Common.Id, input.HouseholdId, DbType.Int32);
            parameters.Add(Params.Household.HeadMemberId, input.MemberId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<HouseholdSaveResult>(StoredProcedure.HouseholdManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the name and the address of a household of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IHouseholdService.UpdateHouseholdAsync() -> IHouseholdRepository.UpdateHouseholdAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure checks the address and refuses an inactive household.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The edit form.</param>
        /// <returns>The outcome.</returns>
        public async Task<HouseholdSaveResult> UpdateHouseholdAsync(HouseholdUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Two);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddHouseholdParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<HouseholdSaveResult>(StoredProcedure.HouseholdManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Activates or deactivates a household of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Activate and Deactivate actions.
        /// Request Flow: IHouseholdService.SetStatusAsync() -> IHouseholdRepository.SetStatusAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The families stay; the deactivation date is kept while inactive.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Twelve (set status) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The household and the new status.</param>
        /// <returns>The outcome.</returns>
        public async Task<HouseholdSaveResult> SetStatusAsync(HouseholdStatusDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = NewParameters(DefaultNumber.Twelve);
            parameters.Add(Params.Common.Id, input.HouseholdId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<HouseholdSaveResult>(StoredProcedure.HouseholdManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Soft-deletes a household of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the list and the details page.
        /// Request Flow: IHouseholdService.DeleteHouseholdAsync() -> IHouseholdRepository.DeleteHouseholdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a household that still has current families (F19); the history is kept.
        /// Repository Interaction: Runs StoredProcedure.HouseholdManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="id">The household identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<HouseholdSaveResult> DeleteHouseholdAsync(int id)
        {
            var parameters = NewParameters(DefaultNumber.Three);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<HouseholdSaveResult>(StoredProcedure.HouseholdManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the signed-in user's parish and the user (the audit columns).
        /// </summary>
        /// <param name="action">The action of the procedure.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters NewParameters(DefaultNumber action)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Adds the paging, search and sort of a list query.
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
        /// Adds the columns the add and the update share: the trimmed name and address.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        public static void AddHouseholdParameters(DynamicParameters parameters, HouseholdBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: HouseholdLimits.NameMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1.Trim(), DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, string.IsNullOrWhiteSpace(input.AddressLine2) ? null : input.AddressLine2.Trim(), DbType.String, size: FamilyLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City.Trim(), DbType.String, size: FamilyLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode.Trim(), DbType.String, size: FamilyLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
        }

        /// <summary>
        /// Builds the table-valued parameter of the families (the table type Parish.IdType; each id once).
        /// </summary>
        /// <param name="familyIds">The family ids.</param>
        /// <returns>The table to pass as StoredProcedure.IdType.</returns>
        public static DataTable ToFamilyTable(IEnumerable<int> familyIds)
        {
            ArgumentNullException.ThrowIfNull(familyIds);
            var table = new DataTable();
            table.Columns.Add(nameof(LookupResult.Id), typeof(int));
            foreach (int id in familyIds.Distinct())
            {
                table.Rows.Add(id);
            }

            return table;
        }

        #endregion Helpers
    }
}
