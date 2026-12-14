namespace CatholicConnect.Parish.Infrastructure.Repositories.FamilyProfile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFamilyProfileRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_FamilyProfile_Get and Parish.usp_FamilyProfile_Update (script 885) through IDapperHandler for the parish and the account of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class FamilyProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): IFamilyProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the family of the member linked to the signed-in account with its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family Profile page.
        /// Request Flow: IFamilyProfileService.GetOwnFamilyAsync() -> IFamilyProfileRepository.GetOwnFamilyAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId; the procedure finds the live, not archived member of the account and blanks
        /// the e-mail, mobile and date of birth of every other member (owner decision F16).
        /// Repository Interaction: Runs StoredProcedure.FamilyProfileGet through IDapperHandler.QueryMultipleAsync (result set 1 the family, result set 2 the members).
        /// Response Details: The family and its members, or null when result set 1 is empty.
        /// </remarks>
        /// <returns>The family and its members, or null.</returns>
        public async Task<FamilyProfileResult?> GetOwnFamilyAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var profile = await dapperHandler.QueryMultipleAsync(StoredProcedure.FamilyProfileGet, parameters, async grid =>
            {
                var family = await grid.ReadFirstOrDefaultAsync<FamilyProfileFamilyResult>();
                var members = await grid.ReadAsync<FamilyProfileMemberResult>();
                return family is null ? null : new FamilyProfileResult { Family = family, Members = [.. members] };
            }, CommandType.StoredProcedure);
            return profile;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the home phone, e-mail and addresses of the signed-in member's family.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Family Info dialog of the Family Profile.
        /// Request Flow: IFamilyProfileService.UpdateOwnFamilyAsync() -> IFamilyProfileRepository.UpdateOwnFamilyAsync() -> SQL Server.
        /// Validation Details: None; FamilyProfileUpdateDTOValidator ran before the action.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId, never a family of the request; the procedure finds the family of the
        /// account, allows the change only to its Head of Family while AllowFamilyHeadUpdate is on, checks the states and the e-mail, and changes only the
        /// contact and address columns.
        /// Repository Interaction: Runs StoredProcedure.FamilyProfileUpdate through IDapperHandler.QuerySingleAsync; the columns through
        /// FamilyRepository.AddFamilyAddressParameters.
        /// Response Details: The result row (a FamilyProfileSaveStatus).
        /// </remarks>
        /// <param name="input">The home phone, e-mail and addresses.</param>
        /// <returns>The result row.</returns>
        public async Task<FamilyProfileSaveResult> UpdateOwnFamilyAsync(FamilyProfileUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            FamilyRepository.AddFamilyAddressParameters(parameters, input);
            return await dapperHandler.QuerySingleAsync<FamilyProfileSaveResult>(StoredProcedure.FamilyProfileUpdate, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
