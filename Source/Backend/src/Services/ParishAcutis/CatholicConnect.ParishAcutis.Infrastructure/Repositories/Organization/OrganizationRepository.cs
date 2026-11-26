namespace CatholicConnect.ParishAcutis.Infrastructure.Repositories.Organization
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IOrganizationRepository for the ParishAcutis microservice.
    /// Infrastructure Responsibility:
    /// - Calls ParishAcutis.usp_Organization_Manage in optionccom_ed through IEdDapperHandler (ConnectionStrings:EdConnString), never through the service's own
    ///   IDapperHandler; only Result DTOs leave this layer. The rows a save adds are created by -1, the legacy "EDV Super Admin" (the procedure sets it, script 064,
    ///   owner decision 2026-11-26); only the logo record carries the signed-in user (UserContextData) as its updater.
    /// </summary>
    public class OrganizationRepository(IEdDapperHandler edDapperHandler, UserContextData userContext): IOrganizationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Organizations list.
        /// Request Flow: IOrganizationService.GetOrganizationListAsync() -> IOrganizationRepository.GetOrganizationListAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Five (get list) through IEdDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of OrganizationListResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<OrganizationListResult>> GetOrganizationListAsync(OrganizationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await edDapperHandler.QueryMultipleAsync(StoredProcedure.OrganizationManage, parameters, async grid => new PagedResult<OrganizationListResult>
            {
                Items = [.. await grid.ReadAsync<OrganizationListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the organisation form.
        /// Request Flow: IOrganizationService.GetOrganizationByIdAsync() -> IOrganizationRepository.GetOrganizationByIdAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None.
        /// Business Logic: An unknown id gives no row.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Four (get by id) through IEdDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The organisation, or null.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The organisation or null.</returns>
        public async Task<OrganizationResult?> GetOrganizationByIdAsync(int organizationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Organization.OrganizationId, organizationId, DbType.Int32);
            var organization = await edDapperHandler.QueryFirstOrDefaultAsync<OrganizationResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return organization;
        }

        /// <summary>
        /// Reads the states and countries of the organisation form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the State and Country selects with the lists of optionccom_ed (the values the procedure checks).
        /// Request Flow: IOrganizationService.GetOrganizationOptionsAsync() -> IOrganizationRepository.GetOrganizationOptionsAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None.
        /// Business Logic: Two result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Eight (form options) through IEdDapperHandler.QueryMultipleAsync.
        /// Response Details: The states and the countries.
        /// </remarks>
        /// <returns>The two lists.</returns>
        public async Task<OrganizationOptionsResult> GetOrganizationOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            var options = await edDapperHandler.QueryMultipleAsync(StoredProcedure.OrganizationManage, parameters, async grid => new OrganizationOptionsResult
            {
                States = [.. await grid.ReadAsync<OrganizationLookupResult>()],
                Countries = [.. await grid.ReadAsync<OrganizationLookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads one page of the organisations whose Donor licence has not ended, with their access.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Organization Access Rights list.
        /// Request Flow: IOrganizationService.GetAccessRightListAsync() -> IOrganizationRepository.GetAccessRightListAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Six (access-rights list) through IEdDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of OrganizationAccessResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<OrganizationAccessResult>> GetAccessRightListAsync(OrganizationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await edDapperHandler.QueryMultipleAsync(StoredProcedure.OrganizationManage, parameters, async grid => new PagedResult<OrganizationAccessResult>
            {
                Items = [.. await grid.ReadAsync<OrganizationAccessResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads the stored file name of an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the logo file to send.
        /// Request Flow: IOrganizationService.GetPublicOrganizationLogoAsync() -> IOrganizationRepository.GetLogoFileNameAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None.
        /// Business Logic: No row when the organisation has no logo uploaded in the Acutis portal.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Nine (logo file name) through IEdDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The file name or null.</returns>
        public async Task<string?> GetLogoFileNameAsync(int organizationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Organization.OrganizationId, organizationId, DbType.Int32);
            string? fileName = await edDapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return fileName;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an organisation with its first Admin account.
        /// </summary>
        /// <remarks>
        /// Purpose: The add of the organisation form.
        /// Request Flow: IOrganizationService.AddOrganizationAsync() -> IOrganizationRepository.AddOrganizationAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: Passes the typed password to the procedure, which encrypts it in SQL Server; the procedure stores the new rows as created by -1 (legacy).
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.One (create) through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome code and the new id.
        /// </remarks>
        /// <param name="input">The organisation, its e-mail and the Admin password.</param>
        /// <returns>The outcome and the organisation id.</returns>
        public async Task<OrganizationSaveResult> AddOrganizationAsync(OrganizationCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.AnsiString, size: OrganizationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, input.AdminPassword, DbType.String, size: OrganizationLimits.PasswordMaxLength);
            parameters.Add(Params.Organization.OrganizationName, input.OrganizationName.Trim(), DbType.AnsiString, size: OrganizationLimits.NameMaxLength);
            parameters.Add(Params.Organization.Address, input.Address.Trim(), DbType.AnsiString, size: OrganizationLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City.Trim(), DbType.AnsiString, size: OrganizationLimits.CityMaxLength);
            parameters.Add(Params.Organization.State, input.State, DbType.AnsiString, size: OrganizationLimits.StateParameterLength);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.AnsiString, size: OrganizationLimits.PhoneColumnLength);
            parameters.Add(Params.Organization.Country, input.Country, DbType.AnsiString, size: OrganizationLimits.CountryMaxLength);
            parameters.Add(Params.Organization.PhoneNumber, input.PhoneNumber, DbType.AnsiString, size: OrganizationLimits.PhoneColumnLength);
            parameters.Add(Params.Common.Fax, input.Fax, DbType.AnsiString, size: OrganizationLimits.PhoneColumnLength);
            parameters.Add(Params.Organization.IsDmsAccess, input.IsDmsAccess, DbType.Boolean);
            parameters.Add(Params.Organization.IsEventAccess, input.IsEventAccess, DbType.Boolean);
            parameters.Add(Params.Organization.DmsStartDate, input.DmsStartDate, DbType.Date);
            parameters.Add(Params.Organization.DmsEndDate, input.DmsEndDate, DbType.Date);
            var saved = await edDapperHandler.QuerySingleAsync<OrganizationSaveResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit of the organisation form.
        /// Request Flow: IOrganizationService.UpdateOrganizationAsync() -> IOrganizationRepository.UpdateOrganizationAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: A membership the update may add is created by -1 (legacy), set by the procedure.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Two (update) through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome code and the organisation id.
        /// </remarks>
        /// <param name="input">The organisation identifier and its columns.</param>
        /// <returns>The outcome and the organisation id.</returns>
        public async Task<OrganizationSaveResult> UpdateOrganizationAsync(OrganizationUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Organization.OrganizationId, input.OrganizationId, DbType.Int32);
            parameters.Add(Params.Organization.OrganizationName, input.OrganizationName.Trim(), DbType.AnsiString, size: OrganizationLimits.NameMaxLength);
            parameters.Add(Params.Organization.Address, input.Address.Trim(), DbType.AnsiString, size: OrganizationLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City.Trim(), DbType.AnsiString, size: OrganizationLimits.CityMaxLength);
            parameters.Add(Params.Organization.State, input.State, DbType.AnsiString, size: OrganizationLimits.StateParameterLength);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.AnsiString, size: OrganizationLimits.PhoneColumnLength);
            parameters.Add(Params.Organization.Country, input.Country, DbType.AnsiString, size: OrganizationLimits.CountryMaxLength);
            parameters.Add(Params.Organization.PhoneNumber, input.PhoneNumber, DbType.AnsiString, size: OrganizationLimits.PhoneColumnLength);
            parameters.Add(Params.Common.Fax, input.Fax, DbType.AnsiString, size: OrganizationLimits.PhoneColumnLength);
            parameters.Add(Params.Organization.IsDmsAccess, input.IsDmsAccess, DbType.Boolean);
            parameters.Add(Params.Organization.IsEventAccess, input.IsEventAccess, DbType.Boolean);
            parameters.Add(Params.Organization.DmsStartDate, input.DmsStartDate, DbType.Date);
            parameters.Add(Params.Organization.DmsEndDate, input.DmsEndDate, DbType.Date);
            var saved = await edDapperHandler.QuerySingleAsync<OrganizationSaveResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Saves the Donor and Event access of a page of organisations.
        /// </summary>
        /// <remarks>
        /// Purpose: The save of the Organization Access Rights page.
        /// Request Flow: IOrganizationService.SaveAccessRightsAsync() -> IOrganizationRepository.SaveAccessRightsAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The rows go as the table type StoredProcedure.OrganizationAccessRightType; only organisations whose licence has not ended change.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Seven (save access rights) through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome and the number of organisations changed.
        /// </remarks>
        /// <param name="input">The rows to save.</param>
        /// <returns>The outcome and the rows changed.</returns>
        public async Task<OrganizationAccessSaveResult> SaveAccessRightsAsync(OrganizationAccessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var table = new DataTable();
            table.Columns.Add(nameof(OrganizationAccessItemDTO.OrganizationId), typeof(int));
            table.Columns.Add(nameof(OrganizationAccessItemDTO.IsDmsAccess), typeof(bool));
            table.Columns.Add(nameof(OrganizationAccessItemDTO.IsEventAccess), typeof(bool));
            foreach (var item in input.Items)
            {
                table.Rows.Add(item.OrganizationId, item.IsDmsAccess, item.IsEventAccess);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.OrganizationAccessRight.AccessList, table.AsTableValuedParameter(StoredProcedure.OrganizationAccessRightType));
            var saved = await edDapperHandler.QuerySingleAsync<OrganizationAccessSaveResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        /// <summary>
        /// Records the stored file name of an organisation's logo.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload of the organisation form.
        /// Request Flow: IOrganizationService.SaveOrganizationLogoAsync() -> IOrganizationRepository.SetLogoAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None; the DTO was validated before the action ran.
        /// Business Logic: The updater is the signed-in user (UserContextData), an audit value of dbo.OrganizationLogo.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Ten (set logo) through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome and the replaced file name.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <param name="fileName">The stored file name.</param>
        /// <returns>The outcome and the replaced file name.</returns>
        public async Task<OrganizationLogoSaveResult> SetLogoAsync(int organizationId, string fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Organization.OrganizationId, organizationId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Organization.FileName, fileName, DbType.String, size: OrganizationLimits.LogoFileNameLength);
            var saved = await edDapperHandler.QuerySingleAsync<OrganizationLogoSaveResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return saved;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes an organisation's logo record.
        /// </summary>
        /// <remarks>
        /// Purpose: The Remove Logo of the organisation form.
        /// Request Flow: IOrganizationService.DeleteOrganizationLogoAsync() -> IOrganizationRepository.ClearLogoAsync() -> SQL Server (optionccom_ed).
        /// Validation Details: None.
        /// Business Logic: Outcome 2 when there is no logo.
        /// Repository Interaction: Runs StoredProcedure.OrganizationManage with ActionId DefaultNumber.Eleven (remove logo) through IEdDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome and the removed file name.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The outcome and the removed file name.</returns>
        public async Task<OrganizationLogoSaveResult> ClearLogoAsync(int organizationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Organization.OrganizationId, organizationId, DbType.Int32);
            var cleared = await edDapperHandler.QuerySingleAsync<OrganizationLogoSaveResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return cleared;
        }

        #endregion DELETE Methods
    }
}
