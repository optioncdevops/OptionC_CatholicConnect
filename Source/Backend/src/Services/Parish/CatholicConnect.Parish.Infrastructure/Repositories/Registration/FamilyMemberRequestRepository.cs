namespace CatholicConnect.Parish.Infrastructure.Repositories.Registration
{
    /// <summary>
    /// Dapper implementation of IFamilyMemberRequestRepository on Parish.usp_Registration_Manage (ActionIds 9, 10 and 11 of script 884). The parish and the
    /// account are taken from UserContextData, never from the request.
    /// </summary>
    public class FamilyMemberRequestRepository(IDapperHandler dapperHandler, UserContextData userContext): IFamilyMemberRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads whether the caller is the Head of Family and, for the head, the family's requests made in the application.
        /// </summary>
        /// <remarks>
        /// Calls Parish.usp_Registration_Manage ActionId 10 with the token's parish and account: the first result set is the head flag; the second, sent only to
        /// the head, lists the requests of the family newest first.
        /// </remarks>
        /// <returns>The head flag and the requests.</returns>
        public async Task<FamilyMemberRequestListResult> GetMyRequestsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var list = await dapperHandler.QueryMultipleAsync(StoredProcedure.RegistrationManage, parameters, async grid =>
            {
                bool isHead = await grid.ReadSingleAsync<bool>();
                return new FamilyMemberRequestListResult { IsHead = isHead, Requests = isHead ? [.. await grid.ReadAsync<FamilyMemberRequestResult>()] : [] };
            }, CommandType.StoredProcedure);
            return list;
        }

        /// <summary>
        /// Reads the lists of the Add Family Member dialog.
        /// </summary>
        /// <remarks>
        /// Calls Parish.usp_Registration_Manage ActionId 11: four result sets, the active prefixes, ethnicities, blood groups and relationship types.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<FamilyMemberRequestOptionsResult> GetOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.RegistrationManage, parameters, async grid => new FamilyMemberRequestOptionsResult
            {
                Prefixes = [.. await grid.ReadAsync<LookupResult>()],
                Ethnicities = [.. await grid.ReadAsync<LookupResult>()],
                BloodGroups = [.. await grid.ReadAsync<BloodGroupResult>()],
                RelationshipTypes = [.. await grid.ReadAsync<LookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a request of the Head of Family for a new member of the family.
        /// </summary>
        /// <remarks>
        /// Calls Parish.usp_Registration_Manage ActionId 9 with the token's parish and account and the person as Parish.RegistrationMemberType (one row, built by
        /// RegistrationRepository.ToMemberTable). The procedure checks that the caller heads a live, active family, the lookups and that the person is not a member
        /// or a waiting request already; it keeps the head's family and its address on the request and marks it as sent from the application.
        /// </remarks>
        /// <param name="input">The person (the head flag is ignored).</param>
        /// <returns>The new registration id, or a RegistrationSaveStatus.</returns>
        public async Task<RegistrationSaveResult> AddRequestAsync(FamilyMemberProfileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var members = RegistrationRepository.ToMemberTable([input]);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Registration.Members, members.AsTableValuedParameter(StoredProcedure.RegistrationMemberType));
            var outcome = await dapperHandler.QuerySingleAsync<RegistrationSaveResult>(StoredProcedure.RegistrationManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
