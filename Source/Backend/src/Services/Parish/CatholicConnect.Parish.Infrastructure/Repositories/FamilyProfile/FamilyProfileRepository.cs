namespace CatholicConnect.Parish.Infrastructure.Repositories.FamilyProfile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IFamilyProfileRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_FamilyProfile_Get through IDapperHandler for the parish and the account of UserContextData; only Result DTOs leave this layer.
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
    }
}
