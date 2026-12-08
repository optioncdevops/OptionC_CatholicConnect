namespace CatholicConnect.Institution.Infrastructure.Repositories.Institution
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionRepository for the Institution microservice (Institution Profile, decision IN22, Institutions phase IN3).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_InstitutionProfile_Manage through IDapperHandler; the institution and the user come from UserContextData (the token), never from the request.
    /// </summary>
    public class InstitutionRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the institution of the token with its owner fields and its open supporting parishes.
        /// </summary>
        /// <remarks>
        /// Purpose: The Institution Profile page.
        /// Request Flow: InstitutionService.GetProfileAsync() -> InstitutionRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: UserContextData.InstitutionId scopes the read.
        /// Repository Interaction: Runs StoredProcedure.InstitutionProfileManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (two result sets).
        /// Response Details: The profile with its supporting parishes, or null.
        /// </remarks>
        /// <returns>The profile, or null when the institution is deleted or unknown.</returns>
        public async Task<InstitutionDetailResult?> GetProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionProfileManage, parameters, async grid => await grid.ReadFirstOrDefaultAsync<InstitutionResult>() is { } institution ? new InstitutionDetailResult { Institution = institution, SupportingParishes = [.. await grid.ReadAsync<SupportingParishResult>()] } : null, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the active countries and states of the profile form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Country and State selects of the Institution Profile form.
        /// Request Flow: InstitutionService.GetOptionsAsync() -> InstitutionRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Reference lists returned whole.
        /// Repository Interaction: Runs StoredProcedure.InstitutionProfileManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync (two result sets).
        /// Response Details: The countries and the states.
        /// </remarks>
        /// <returns>The countries and the states.</returns>
        public async Task<InstitutionOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InstitutionProfileManage, parameters, async grid => new InstitutionOptionsResult { Countries = [.. await grid.ReadAsync<CountryOptionResult>()], States = [.. await grid.ReadAsync<StateOptionResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the stored logo name of the institution of the token.
        /// </summary>
        /// <remarks>
        /// Purpose: GetInstitutionLogo serves the image; the browser never receives the name.
        /// Request Flow: InstitutionService.GetLogoAsync() -> InstitutionRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: UserContextData.InstitutionId scopes the read.
        /// Repository Interaction: Runs StoredProcedure.InstitutionProfileManage with ActionId DefaultNumber.Four through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The stored name, or null.
        /// </remarks>
        /// <returns>The stored name, or null when there is no logo or no institution.</returns>
        public async Task<string?> GetLogoFileNameAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<string?>(StoredProcedure.InstitutionProfileManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the institution's own fields and, when given, the new stored logo name (or removes the logo when the input asks for it).
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Institution Profile form.
        /// Request Flow: InstitutionService.UpdateProfileAsync() -> InstitutionRepository.UpdateProfileAsync() -> SQL Server.
        /// Validation Details: InstitutionDTOValidator ran before the action.
        /// Business Logic: Only the institution fields of IN22 are parameters; the owner fields cannot be sent. UpdatedBy is UserContextData.UserId.
        /// Repository Interaction: Runs StoredProcedure.InstitutionProfileManage with ActionId DefaultNumber.Two through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The outcome (InstitutionProfileOutcome) and the replaced or removed logo name.
        /// </remarks>
        /// <param name="input">The institution fields.</param>
        /// <param name="logoFileName">The server-chosen name of a newly stored logo, or null.</param>
        /// <returns>The outcome and the replaced or removed logo name.</returns>
        public async Task<InstitutionSaveResult> UpdateProfileAsync(InstitutionDTO input, string? logoFileName)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1, DbType.String, size: InstitutionProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2, DbType.String, size: InstitutionProfileLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City, DbType.String, size: InstitutionProfileLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode, DbType.String, size: InstitutionProfileLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.Common.Phone, input.Phone, DbType.String, size: InstitutionProfileLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: InstitutionProfileLimits.EmailMaxLength);
            parameters.Add(Params.Institution.Website, input.Website, DbType.String, size: InstitutionProfileLimits.WebsiteMaxLength);
            parameters.Add(Params.Institution.Motto, input.Motto, DbType.String, size: InstitutionProfileLimits.MottoMaxLength);
            parameters.Add(Params.Institution.Vision, input.Vision, DbType.String, size: InstitutionProfileLimits.StatementMaxLength);
            parameters.Add(Params.Institution.Mission, input.Mission, DbType.String, size: InstitutionProfileLimits.StatementMaxLength);
            parameters.Add(Params.Institution.LogoFileName, logoFileName, DbType.String, size: InstitutionProfileLimits.LogoFileNameMaxLength);
            parameters.Add(Params.Institution.RemoveLogo, input.RemoveLogo, DbType.Boolean);
            return await dapperHandler.QueryFirstOrDefaultAsync<InstitutionSaveResult>(StoredProcedure.InstitutionProfileManage, parameters, CommandType.StoredProcedure) ?? new InstitutionSaveResult();
        }

        #endregion PUT Methods
    }
}
