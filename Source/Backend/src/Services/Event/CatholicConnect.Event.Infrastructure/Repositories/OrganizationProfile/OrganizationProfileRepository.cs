namespace CatholicConnect.Event.Infrastructure.Repositories.OrganizationProfile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IOrganizationProfileRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_OrganizationProfile_Manage through IDapperHandler; the parish and the user come from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class OrganizationProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): IOrganizationProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the organization profile of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Organization Profile form.
        /// Request Flow: IOrganizationProfileService.GetOrganizationProfileAsync() -> OrganizationProfileRepository.GetOrganizationProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A parish without a saved profile gets one pre-filled from dbo.Parish.
        /// Repository Interaction: Runs StoredProcedure.OrganizationProfileManage with ActionId DefaultNumber.One (get) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The profile, or null when the parish does not exist.
        /// </remarks>
        /// <returns>The profile or null.</returns>
        public async Task<OrganizationProfileResult?> GetOrganizationProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var row = await dapperHandler.QueryFirstOrDefaultAsync<OrganizationProfileResult>(StoredProcedure.OrganizationProfileManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        /// <summary>
        /// Reads the countries, the states of one country, the industries and the business types.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the dependent Country and State selects.
        /// Request Flow: IOrganizationProfileService.GetOrganizationProfileOptionsAsync() -> OrganizationProfileRepository.GetOrganizationProfileOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Small global lists returned whole.
        /// Repository Interaction: Runs StoredProcedure.OrganizationProfileManage with ActionId DefaultNumber.Three (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The two lists.
        /// </remarks>
        /// <param name="query">The country whose states are listed.</param>
        /// <returns>The lists.</returns>
        public async Task<OrganizationProfileOptionsResult> GetOrganizationProfileOptionsAsync(OrganizationProfileOptionsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.CountryId, query.CountryId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.OrganizationProfileManage, parameters, async grid => new OrganizationProfileOptionsResult
            {
                Countries = [.. await grid.ReadAsync<OrganizationCountryResult>()],
                States = [.. await grid.ReadAsync<OrganizationStateResult>()],
                Industries = [.. await grid.ReadAsync<OrganizationLookupResult>()],
                BusinessTypes = [.. await grid.ReadAsync<OrganizationLookupResult>()],
                Currencies = [.. await grid.ReadAsync<CurrencyOptionResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the organization profile of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Organization Profile form.
        /// Request Flow: IOrganizationProfileService.SaveOrganizationProfileAsync() -> OrganizationProfileRepository.SaveOrganizationProfileAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The procedure inserts or updates by the parish and checks the state against the country.
        /// Repository Interaction: Runs StoredProcedure.OrganizationProfileManage with ActionId DefaultNumber.Two (save) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 or an OrganizationProfileSaveStatus.
        /// </remarks>
        /// <param name="input">The profile.</param>
        /// <returns>The outcome of the save.</returns>
        public async Task<OrganizationProfileSaveResult> SaveOrganizationProfileAsync(OrganizationProfileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.OrganizationProfile.OrganizationName, input.OrganizationName, DbType.String, size: OrganizationProfileLimits.NameMaxLength);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: OrganizationProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: OrganizationProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: OrganizationProfileLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: OrganizationProfileLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: OrganizationProfileLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: OrganizationProfileLimits.LinkMaxLength);
            parameters.Add(Params.OrganizationProfile.WebAddress, input.WebAddress, DbType.String, size: OrganizationProfileLimits.LinkMaxLength);
            parameters.Add(Params.OrganizationProfile.Twitter, input.Twitter, DbType.String, size: OrganizationProfileLimits.LinkMaxLength);
            parameters.Add(Params.OrganizationProfile.Facebook, input.Facebook, DbType.String, size: OrganizationProfileLimits.LinkMaxLength);
            parameters.Add(Params.OrganizationProfile.IndustryId, input.IndustryId, DbType.Int32);
            parameters.Add(Params.OrganizationProfile.BusinessTypeId, input.BusinessTypeId, DbType.Int32);
            parameters.Add(Params.Common.CurrencyCode, input.CurrencyCode, DbType.AnsiStringFixedLength, size: EventLimits.CurrencyCodeLength);
            var outcome = await dapperHandler.QuerySingleAsync<OrganizationProfileSaveResult>(StoredProcedure.OrganizationProfileManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
