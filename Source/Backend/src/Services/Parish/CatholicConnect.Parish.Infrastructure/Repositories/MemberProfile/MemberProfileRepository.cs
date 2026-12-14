namespace CatholicConnect.Parish.Infrastructure.Repositories.MemberProfile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IMemberProfileRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_MemberProfile_Manage through IDapperHandler for the parish and the account of UserContextData; the member is always the one linked to
    ///   the account, never an identifier of the request (a member asked for by its photo must be of the same family). Only Result DTOs leave this layer.
    /// </summary>
    public class MemberProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): IMemberProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the member linked to the signed-in account and the members of the family.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill My Profile for a member.
        /// Request Flow: IMemberProfileService.GetOwnProfileAsync() -> IMemberProfileRepository.GetOwnProfileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.ParishId and UserContextData.UserId; the procedure finds the live, not archived member of the account and gives
        /// the other members of the family without their contact columns (owner decision F16).
        /// Repository Interaction: Runs StoredProcedure.MemberProfileManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (result set
        /// 1 the member, result set 2 the family members).
        /// Response Details: The member and the family members, or null when result set 1 is empty.
        /// </remarks>
        /// <returns>The member and the family members, or null.</returns>
        public async Task<MemberProfileResult?> GetOwnProfileAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            var profile = await dapperHandler.QueryMultipleAsync(StoredProcedure.MemberProfileManage, parameters, async grid =>
            {
                var member = await grid.ReadFirstOrDefaultAsync<MemberProfileMemberResult>();
                var members = await grid.ReadAsync<MemberProfileFamilyMemberResult>();
                return member is null ? null : new MemberProfileResult { Member = member, Members = [.. members] };
            }, CommandType.StoredProcedure);
            return profile;
        }

        /// <summary>
        /// Reads the stored photo file name of the signed-in member or of a member of the same family.
        /// </summary>
        /// <remarks>
        /// Purpose: Find the photo file of My Profile and of the Family Members lists of the Member Portal.
        /// Request Flow: IMemberProfileService.GetPhotoAsync() -> IMemberProfileRepository.GetPhotoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes the parish and the account from UserContextData and the member asked for; the procedure answers no row for a member of another
        /// family, so no other family's photo can be read.
        /// Repository Interaction: Runs StoredProcedure.MemberProfileManage with ActionId DefaultNumber.Three through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="memberId">The member, or null for the signed-in member.</param>
        /// <returns>The file name, or null.</returns>
        public async Task<string?> GetPhotoFileNameAsync(int? memberId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.MemberId, memberId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<string>(StoredProcedure.MemberProfileManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the signed-in member's own mobile and e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Edit Contact dialog of My Profile for a member.
        /// Request Flow: IMemberProfileService.UpdateOwnContactAsync() -> IMemberProfileRepository.UpdateOwnContactAsync() -> SQL Server.
        /// Validation Details: None; MemberProfileContactDTOValidator ran before the action.
        /// Business Logic: Passes the parish and the account from UserContextData; the procedure allows the change while AllowMemberContactUpdate is on and
        /// never changes the sign-in e-mail.
        /// Repository Interaction: Runs StoredProcedure.MemberProfileManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The result row (a MemberProfileSaveStatus).
        /// </remarks>
        /// <param name="input">The mobile and e-mail.</param>
        /// <returns>The result row.</returns>
        public async Task<MemberProfileSaveResult> UpdateOwnContactAsync(MemberProfileContactDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Mobile, input.Mobile, DbType.String, size: MemberLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email, DbType.String, size: MemberLimits.EmailMaxLength);
            return await dapperHandler.QuerySingleAsync<MemberProfileSaveResult>(StoredProcedure.MemberProfileManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sets or removes the signed-in member's own photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload and the Remove Photo action of My Profile for a member.
        /// Request Flow: IMemberProfileService.UploadPhotoAsync() or RemovePhotoAsync() -> IMemberProfileRepository.SetOwnPhotoAsync() -> SQL Server.
        /// Validation Details: None; the file was checked and stored by the service.
        /// Business Logic: Passes the parish and the account from UserContextData; the procedure allows the change while AllowMemberContactUpdate is on and
        /// answers the file it replaced, which the service removes.
        /// Repository Interaction: Runs StoredProcedure.MemberProfileManage with ActionId DefaultNumber.Four through IDapperHandler.QuerySingleAsync.
        /// Response Details: The result row with the previous file name.
        /// </remarks>
        /// <param name="photoFileName">The stored file name, or null to remove the photo.</param>
        /// <returns>The result row.</returns>
        public async Task<MemberProfileSaveResult> SetOwnPhotoAsync(string? photoFileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PhotoFileName, photoFileName, DbType.String, size: MemberLimits.PhotoFileNameMaxLength);
            return await dapperHandler.QuerySingleAsync<MemberProfileSaveResult>(StoredProcedure.MemberProfileManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
