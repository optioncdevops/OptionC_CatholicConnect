namespace CatholicConnect.Donor.Infrastructure.Repositories.Authentication
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAuthenticationRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_Authentication_GetUser, _GetAccess and _ChangePassword through IDapperHandler with the names of Params; the
    ///   signed-in user comes from UserContextData, never from the request. The menu it reads leaves out DonorMenu.HiddenFeatureIds (Organizations and
    ///   Organization Access Rights, managed in the Acutis portal since 2026-11-26).
    /// </summary>
    public class AuthenticationRepository(IDapperHandler dapperHandler, UserContextData userContext): IAuthenticationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads an account by its e-mail for the sign-in, with the outcome of the password check.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-in.
        /// Request Flow: AuthenticationService.SignInAsync() -> AuthenticationRepository.GetAccountByEmailAsync() -> Donor.usp_Authentication_GetUser.
        /// Validation Details: None; SignInDTOValidator ran before.
        /// Business Logic: Passes the e-mail as varchar(50) (the column type, no implicit conversion) and the password as nvarchar(50); the menu leaves out
        /// DonorMenu.HiddenFeatureIds (managed in the Acutis portal).
        /// Repository Interaction: Donor.usp_Authentication_GetUser with @Email and @Password; reads the four result sets in one round trip.
        /// Response Details: The account (null when not found), its roles, the organisations to choose from and the menu.
        /// </remarks>
        /// <param name="email">The e-mail address.</param>
        /// <param name="password">The typed password.</param>
        /// <returns>The look-up.</returns>
        public async Task<AccountLookupResult> GetAccountByEmailAsync(string email, string password)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.Email, email, DbType.AnsiString, size: AuthenticationLimits.EmailMaxLength);
            parameters.Add(Params.Common.Password, password, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            var lookup = await dapperHandler.QueryMultipleAsync(StoredProcedure.AuthenticationGetUser, parameters, async grid => new AccountLookupResult
            {
                Account = await grid.ReadFirstOrDefaultAsync<AccountCredentialResult>(),
                Roles = [.. await grid.ReadAsync<RoleResult>()],
                Organizations = [.. await grid.ReadAsync<OrganizationResult>()],
                Menu = [.. (await grid.ReadAsync<MenuFeatureResult>()).Where(entry => !DonorMenu.HiddenFeatureIds.Contains(entry.FeatureId))]
            }, CommandType.StoredProcedure);
            return lookup;
        }

        /// <summary>
        /// Reads an account by its id for the session, the role switch and the organisation choice.
        /// </summary>
        /// <remarks>
        /// Purpose: Re-read the account, its roles and its menu fresh from the database.
        /// Request Flow: AuthenticationService -> AuthenticationRepository.GetAccountByIdAsync() -> Donor.usp_Authentication_GetUser.
        /// Validation Details: None.
        /// Business Logic: The menu leaves out DonorMenu.HiddenFeatureIds (managed in the Acutis portal).
        /// Repository Interaction: Donor.usp_Authentication_GetUser with @UserId, @OrgId and @RoleId; reads the four result sets in one round trip.
        /// Response Details: The account (null when not found or deleted), its roles, the organisations to choose from and the menu.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <param name="organizationId">The organisation asked for, or 0.</param>
        /// <param name="roleId">The role asked for, or 0 for the global role.</param>
        /// <returns>The look-up.</returns>
        public async Task<AccountLookupResult> GetAccountByIdAsync(int userId, int organizationId, int roleId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.UserId, userId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, organizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, roleId, DbType.Int32);
            var lookup = await dapperHandler.QueryMultipleAsync(StoredProcedure.AuthenticationGetUser, parameters, async grid => new AccountLookupResult
            {
                Account = await grid.ReadFirstOrDefaultAsync<AccountCredentialResult>(),
                Roles = [.. await grid.ReadAsync<RoleResult>()],
                Organizations = [.. await grid.ReadAsync<OrganizationResult>()],
                Menu = [.. (await grid.ReadAsync<MenuFeatureResult>()).Where(entry => !DonorMenu.HiddenFeatureIds.Contains(entry.FeatureId))]
            }, CommandType.StoredProcedure);
            return lookup;
        }

        /// <summary>
        /// Checks that the signed-in user still holds the role of the token in the organisation of the token.
        /// </summary>
        /// <remarks>
        /// Purpose: The server-side check of DonorRoleAccessFilter before every guarded action.
        /// Request Flow: AuthenticationService.CheckRoleAccessAsync() -> AuthenticationRepository.HasAccessAsync() -> Donor.usp_Authentication_GetAccess.
        /// Validation Details: None.
        /// Business Logic: The user, the organisation and the role are UserContextData.UserId, OrganizationId and RoleId.
        /// Repository Interaction: Donor.usp_Authentication_GetAccess with @UserId, @OrgId and @RoleId.
        /// Response Details: True when the account is active, holds the role there and the licence is active.
        /// </remarks>
        /// <returns>True when access is allowed.</returns>
        public async Task<bool> HasAccessAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            bool hasAccess = await dapperHandler.ExecuteScalarAsync<bool>(StoredProcedure.AuthenticationGetAccess, parameters, CommandType.StoredProcedure);
            return hasAccess;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Changes the signed-in user's password when the current password matches.
        /// </summary>
        /// <remarks>
        /// Purpose: The change password form.
        /// Request Flow: AuthenticationService.ChangePasswordAsync() -> AuthenticationRepository.ChangePasswordAsync() -> Donor.usp_Authentication_ChangePassword.
        /// Validation Details: None; ChangePasswordDTOValidator ran before.
        /// Business Logic: The account is UserContextData.UserId, never a value of the request.
        /// Repository Interaction: Donor.usp_Authentication_ChangePassword with @UserId, @CurrentPassword and @NewPassword.
        /// Response Details: 1 when changed, 0 when the current password is wrong.
        /// </remarks>
        /// <param name="input">The current and the new password.</param>
        /// <returns>The rows changed.</returns>
        public async Task<int> ChangePasswordAsync(ChangePasswordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Authentication.CurrentPassword, input.CurrentPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            parameters.Add(Params.Authentication.NewPassword, input.NewPassword, DbType.String, size: AuthenticationLimits.PasswordMaxLength);
            int rows = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AuthenticationChangePassword, parameters, CommandType.StoredProcedure);
            return rows;
        }

        #endregion POST Methods
    }
}
