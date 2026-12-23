namespace CatholicConnect.Diocese.Infrastructure.Repositories.Diocese
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IDioceseRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls the diocese profile procedures through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class DioceseRepository(IDapperHandler dapperHandler, UserContextData userContext): IDioceseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese details form.
        /// Request Flow: IDioceseService.GetDioceseAsync() -> IDioceseRepository.GetDioceseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.DioceseGetProfile through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The diocese, or null.
        /// </remarks>
        /// <returns>The diocese or null.</returns>
        public async Task<DioceseResult?> GetDioceseAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var diocese = await dapperHandler.QueryFirstOrDefaultAsync<DioceseResult>(StoredProcedure.DioceseGetProfile, parameters, CommandType.StoredProcedure);
            return diocese;
        }

        /// <summary>
        /// Reads the lists of the diocese details form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the lists of the form.
        /// Request Flow: IDioceseService.GetDioceseOptionsAsync() -> IDioceseRepository.GetDioceseOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and reads the four result sets in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DioceseGetOptions through IDapperHandler.QueryMultipleAsync.
        /// Response Details: Bishops, priests, countries and states.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        public async Task<DioceseOptionsResult> GetDioceseOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.DioceseGetOptions, parameters, async grid => new DioceseOptionsResult
            {
                Bishops = [.. await grid.ReadAsync<LookupResult>()],
                Priests = [.. await grid.ReadAsync<LookupResult>()],
                Countries = [.. await grid.ReadAsync<LookupResult>()],
                States = [.. await grid.ReadAsync<StateLookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the diocese details form.
        /// Request Flow: IDioceseService.UpdateDioceseAsync() -> IDioceseRepository.UpdateDioceseAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId as the diocese and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.DioceseUpdateProfile through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The DioceseUpdateStatus the procedure returns.
        /// </remarks>
        /// <param name="input">The editable columns.</param>
        /// <returns>The result code of the procedure.</returns>
        public async Task<DioceseUpdateStatus> UpdateDioceseAsync(DioceseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: DioceseLimits.NameMaxLength);
            parameters.Add(Params.Diocese.Motto, input.Motto, DbType.String, size: DioceseLimits.MottoMaxLength);
            parameters.Add(Params.Diocese.BishopId, input.BishopId, DbType.Int32);
            parameters.Add(Params.Diocese.BishopSecretaryId, input.BishopSecretaryId, DbType.Int32);
            parameters.Add(Params.Diocese.VicarGeneralId, input.VicarGeneralId, DbType.Int32);
            parameters.Add(Params.Diocese.AdministratorId, input.AdministratorId, DbType.Int32);
            parameters.Add(Params.Common.StartedOn, input.StartedOn, DbType.Date);
            parameters.Add(Params.Common.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: DioceseLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: DioceseLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: DioceseLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: DioceseLimits.ZipCodeMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: DioceseLimits.EmailMaxLength);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: DioceseLimits.PhoneMaxLength);
            parameters.Add(Params.Diocese.LandlineCountryCode, input.LandlineCountryCode, DbType.String, size: DioceseLimits.LandlineCountryCodeMaxLength);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: DioceseLimits.PhoneMaxLength);
            parameters.Add(Params.Diocese.Fax, input.Fax, DbType.String, size: DioceseLimits.FaxMaxLength);
            parameters.Add(Params.Common.Website, input.Website, DbType.String, size: DioceseLimits.WebsiteMaxLength);
            parameters.Add(Params.Common.History, input.History, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Common.Notes, input.Notes, DbType.String, size: SqlSize.Max);
            parameters.Add(Params.Diocese.BishopJoinedOn, input.BishopJoinedOn, DbType.Date);
            parameters.Add(Params.Diocese.BishopSecretaryJoinedOn, input.BishopSecretaryJoinedOn, DbType.Date);
            parameters.Add(Params.Diocese.VicarGeneralJoinedOn, input.VicarGeneralJoinedOn, DbType.Date);
            parameters.Add(Params.Diocese.AdministratorJoinedOn, input.AdministratorJoinedOn, DbType.Date);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.DioceseUpdateProfile, parameters, CommandType.StoredProcedure);
            return (DioceseUpdateStatus)status;
        }

        #endregion PUT Methods
    }
}
