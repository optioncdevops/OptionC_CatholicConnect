namespace CatholicConnect.Donor.Infrastructure.Repositories.Organization
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IOrganizationRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Organization_Manage through IDapperHandler with the names of Params; the creator is UserContextData.UserId, never an input.
    /// </summary>
    public class OrganizationRepository(IDapperHandler dapperHandler, UserContextData userContext): IOrganizationRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the organisation list.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the SuperAdmin.
        /// Request Flow: OrganizationService.GetListAsync() -> OrganizationRepository.GetListAsync() -> Donor.usp_Organization_Manage.
        /// Validation Details: None; OrganizationQueryDTOValidator ran before the action.
        /// Business Logic: Passes paging, search and sort as given (AddPaging); reads the page and the total count in one round trip.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId 5 (DefaultNumber.Five) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of OrganizationListResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<OrganizationListResult>> GetListAsync(OrganizationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.OrganizationManage, parameters, async grid => new PagedResult<OrganizationListResult> { Items = [.. await grid.ReadAsync<OrganizationListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Returns every field of one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation form in edit mode.
        /// Request Flow: OrganizationService.GetByIdAsync() -> OrganizationRepository.GetByIdAsync() -> Donor.usp_Organization_Manage.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId 4 (DefaultNumber.Four) with @OrganizationId.
        /// Response Details: The organisation, or null when unknown.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The organisation, or null.</returns>
        public async Task<OrganizationDetailResult?> GetByIdAsync(int organizationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, organizationId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<OrganizationDetailResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns the stored logo file name of one organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo download.
        /// Request Flow: OrganizationService.GetLogoAsync() -> OrganizationRepository.GetLogoFileNameAsync() -> Donor.usp_Organization_Manage.
        /// Validation Details: None.
        /// Business Logic: Reads only the FileName column of the get action.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId 4 (DefaultNumber.Four) with @OrganizationId.
        /// Response Details: The file name row (FileName null when no logo), or null when the organisation is unknown.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The file name row, or null.</returns>
        public async Task<StoredFileResult?> GetLogoFileNameAsync(int organizationId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, organizationId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<StoredFileResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Returns one page of the organisation access rights.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation access rights page.
        /// Request Flow: OrganizationService.GetAccessRightsAsync() -> OrganizationRepository.GetAccessRightsAsync() -> Donor.usp_Organization_Manage.
        /// Validation Details: None; OrganizationQueryDTOValidator ran before the action.
        /// Business Logic: Passes paging, search and sort as given (AddPaging); reads the page and the total count in one round trip.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId 6 (DefaultNumber.Six) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of OrganizationBaseResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<OrganizationBaseResult>> GetAccessRightsAsync(OrganizationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            AddPaging(parameters, query);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.OrganizationManage, parameters, async grid => new PagedResult<OrganizationBaseResult> { Items = [.. await grid.ReadAsync<OrganizationBaseResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Creates an organisation and its first Admin.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Organization.
        /// Request Flow: OrganizationService.CreateAsync() -> OrganizationRepository.CreateAsync() -> Donor.usp_Organization_Manage.
        /// Validation Details: None; OrganizationCreateDTOValidator ran before the action.
        /// Business Logic: Passes the form (AddOrganizationParameters), the trimmed e-mail as varchar(50), the typed password as nvarchar(50) and
        /// UserContextData.UserId as the creator.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The outcome row (Outcome, OrganizationId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<OrganizationSaveResult> CreateAsync(OrganizationCreateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            AddOrganizationParameters(parameters, input);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.AnsiString, size: OrganizationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, input.AdminPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<OrganizationSaveResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Records the stored logo file name of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The logo upload.
        /// Request Flow: OrganizationService.UploadLogoAsync() -> OrganizationRepository.SetLogoAsync() -> Donor.usp_Organization_Manage.
        /// Validation Details: None; the name is generated by the service.
        /// Business Logic: None.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId 8 (DefaultNumber.Eight) with @OrganizationId and @Logo.
        /// Response Details: The outcome row (Outcome, OrganizationId, PreviousFileName).
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <param name="fileName">The server-generated file name.</param>
        /// <returns>The outcome.</returns>
        public async Task<OrganizationLogoResult> SetLogoAsync(int organizationId, string fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, organizationId, DbType.Int32);
            parameters.Add(Params.Organization.Logo, fileName, DbType.AnsiString, size: OrganizationLimits.LogoFileNameLength);
            var outcome = await dapperHandler.QuerySingleAsync<OrganizationLogoResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Organization.
        /// Request Flow: OrganizationService.UpdateAsync() -> OrganizationRepository.UpdateAsync() -> Donor.usp_Organization_Manage.
        /// Validation Details: None; OrganizationUpdateDTOValidator ran before the action.
        /// Business Logic: Passes the form (AddOrganizationParameters) and UserContextData.UserId as the creator of a membership the update adds.
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row (Outcome, OrganizationId).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        public async Task<OrganizationSaveResult> UpdateAsync(OrganizationUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrganizationId, input.OrganizationId, DbType.Int32);
            AddOrganizationParameters(parameters, input);
            var outcome = await dapperHandler.QuerySingleAsync<OrganizationSaveResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves the organisation access rights of one page.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the organisation access rights.
        /// Request Flow: OrganizationService.SaveAccessRightsAsync() -> OrganizationRepository.SaveAccessRightsAsync() -> Donor.usp_Organization_Manage.
        /// Validation Details: None; OrganizationAccessDTOValidator ran before the action (1 to 100 distinct rows).
        /// Business Logic: The rows travel as the table type StoredProcedure.OrganizationAccessRightListType (OrganizationId, IsDMSAccess, IsEMSAccess).
        /// Repository Interaction: Donor.usp_Organization_Manage ActionId 7 (DefaultNumber.Seven) with @AccessList.
        /// Response Details: The outcome row (Outcome, RowsAffected).
        /// </remarks>
        /// <param name="input">The rows.</param>
        /// <returns>The outcome.</returns>
        public async Task<AccessSaveResult> SaveAccessRightsAsync(OrganizationAccessDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var rows = new DataTable();
            rows.Columns.Add(nameof(OrganizationAccessItemDTO.OrganizationId), typeof(int));
            rows.Columns.Add(nameof(OrganizationAccessItemDTO.IsDmsAccess), typeof(bool));
            rows.Columns.Add(nameof(OrganizationAccessItemDTO.IsEventAccess), typeof(bool));
            foreach (var item in input.Items)
            {
                rows.Rows.Add(item.OrganizationId, item.IsDmsAccess, item.IsEventAccess);
            }

            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.AccessList, rows.AsTableValuedParameter(StoredProcedure.OrganizationAccessRightListType));
            var outcome = await dapperHandler.QuerySingleAsync<AccessSaveResult>(StoredProcedure.OrganizationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Adds the paging, search and sort parameters of a list query, as given (the validator owns the ranges). Shared by the list methods of
        /// the Organization and Donor repositories, the way MemberRepository.AddPaging is in the Parish service.
        /// </summary>
        /// <param name="parameters">The parameters to add to.</param>
        /// <param name="query">The validated list query.</param>
        public static void AddPaging(DynamicParameters parameters, PagedQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(query);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(), DbType.AnsiString, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
        }

        /// <summary>
        /// Adds the organisation form fields a create and an update share, typed like the columns of dbo.Organizations.
        /// </summary>
        /// <param name="parameters">The parameters to add to.</param>
        /// <param name="input">The validated form.</param>
        public static void AddOrganizationParameters(DynamicParameters parameters, OrganizationBaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Organization.OrganizationName, input.OrganizationName.Trim(), DbType.AnsiString, size: OrganizationLimits.NameMaxLength);
            parameters.Add(Params.Organization.Address, input.Address.Trim(), DbType.AnsiString, size: OrganizationLimits.AddressMaxLength);
            parameters.Add(Params.Organization.City, input.City.Trim(), DbType.AnsiString, size: OrganizationLimits.CityMaxLength);
            parameters.Add(Params.Organization.State, input.State, DbType.AnsiString, size: OrganizationLimits.CountryMaxLength);
            parameters.Add(Params.Organization.ZipCode, input.ZipCode, DbType.AnsiString, size: OrganizationLimits.PhoneColumnLength);
            parameters.Add(Params.Organization.Country, input.Country, DbType.AnsiString, size: OrganizationLimits.CountryMaxLength);
            parameters.Add(Params.Common.PhoneNumber, input.PhoneNumber, DbType.AnsiString, size: OrganizationLimits.PhoneColumnLength);
            parameters.Add(Params.Organization.Fax, input.Fax, DbType.AnsiString, size: OrganizationLimits.PhoneColumnLength);
            parameters.Add(Params.Organization.IsDMSAccess, input.IsDmsAccess, DbType.Boolean);
            parameters.Add(Params.Organization.IsEMSAccess, input.IsEventAccess, DbType.Boolean);
            parameters.Add(Params.Organization.DMSStartDate, input.DmsStartDate, DbType.Date);
            parameters.Add(Params.Organization.DMSEndDate, input.DmsEndDate, DbType.Date);
        }

        #endregion Helpers
    }
}
