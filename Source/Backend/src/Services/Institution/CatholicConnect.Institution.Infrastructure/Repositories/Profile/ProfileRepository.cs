namespace CatholicConnect.Institution.Infrastructure.Repositories.Profile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IProfileRepository for the Institution microservice (Institutions phase IN2).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_Profile_Manage through IDapperHandler; the account and the institution come from UserContextData (the token), never from the request.
    /// </summary>
    public class ProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): IProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the profile of the signed-in account in the institution of its token.
        /// </summary>
        /// <remarks>
        /// Purpose: The My Profile page (IN20).
        /// Request Flow: ProfileService.GetProfileAsync() -> ProfileRepository.GetProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: UserContextData.UserId and InstitutionId scope the read.
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The profile, or null.
        /// </remarks>
        /// <returns>The profile, or null when the account has no row in that institution.</returns>
        public async Task<ProfileResult?> GetProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.InstitutionId, userContext.InstitutionId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<ProfileResult>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the names of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of My Profile (IN20).
        /// Request Flow: ProfileService.UpdateProfileAsync() -> ProfileRepository.UpdateProfileAsync() -> SQL Server.
        /// Validation Details: ProfileDTOValidator ran before the action.
        /// Business Logic: The account is UserContextData.UserId; UpdatedBy is the same account (stamped in SQL Server).
        /// Repository Interaction: Runs StoredProcedure.ProfileManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1 updated, 0 not found.
        /// </remarks>
        /// <param name="input">The first and last name.</param>
        /// <returns>1 updated, 0 not found.</returns>
        public async Task<int> UpdateProfileAsync(ProfileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.FirstName, input.FirstName, DbType.String, size: AuthenticationLimits.NameMaxLength);
            parameters.Add(Params.Common.LastName, input.LastName, DbType.String, size: AuthenticationLimits.NameMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.ProfileManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
