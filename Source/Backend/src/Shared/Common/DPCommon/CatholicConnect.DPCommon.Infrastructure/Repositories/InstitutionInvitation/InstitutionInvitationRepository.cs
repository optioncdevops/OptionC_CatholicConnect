namespace CatholicConnect.DPCommon.Infrastructure.Repositories.InstitutionInvitation
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IInstitutionInvitationRepository for the DPCommon library (Institutions phase IN2).
    /// Infrastructure Responsibility:
    /// - Calls Institution.usp_Invitation_Manage through IDapperHandler; the creator comes from UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class InstitutionInvitationRepository(IDapperHandler dapperHandler, UserContextData userContext): IInstitutionInvitationRepository
    {
        #region POST Methods

        /// <summary>
        /// Creates or reuses the account of the institution's Admin (or of a staff row), gives it the access to the institution and stores the invitation token, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The invitation of the first Admin after an owner portal created an institution (decision IN8).
        /// Request Flow: InstitutionInvitationService.InviteAsync() -> InstitutionInvitationRepository.InviteAsync() -> SQL Server.
        /// Validation Details: None; the institution id comes from the insert, the password and the token hash from the service.
        /// Business Logic: In SQL Server: an e-mail with a live account keeps it (IN19), else a new account; the Institution.InstitutionUser row; InstitutionStaff.AccountUserId; the
        /// token of a new account. The password is encrypted in SQL Server and never returned. CreatedBy is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.InstitutionInvitationManage with ActionId DefaultNumber.One through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The account to mail, or null.
        /// </remarks>
        /// <param name="input">The institution, the staff row, the random first password and the token hash.</param>
        /// <returns>The account to mail, or null when there is nothing to invite.</returns>
        public async Task<InstitutionInvitationResult?> InviteAsync(InstitutionInvitationDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.InstitutionInvitation.InstitutionId, input.InstitutionId, DbType.Int32);
            parameters.Add(Params.InstitutionInvitation.StaffId, input.StaffId, DbType.Int32);
            parameters.Add(Params.InstitutionInvitation.Password, input.Password, DbType.String, size: InstitutionInvitationLimits.PasswordMaxLength);
            parameters.Add(Params.InstitutionInvitation.TokenHash, input.TokenHash, DbType.AnsiStringFixedLength, size: InstitutionInvitationLimits.TokenHashLength);
            parameters.Add(Params.InstitutionInvitation.ExpiryMinutes, InstitutionInvitationLimits.ExpiryMinutes, DbType.Int32);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<InstitutionInvitationResult>(StoredProcedure.InstitutionInvitationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Revokes the Institution portal access of the current Admin(s) or of one staff row of an institution the caller owns, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Revoke Access action of the Administrators tab of an owner portal (Institutions IN2, security review).
        /// Request Flow: InstitutionInvitationService.RevokeAdminAsync() -> InstitutionInvitationRepository.RevokeAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran.
        /// Business Logic: In SQL Server, with the read and write rule of dbo.usp_Institution_Manage (the caller scope from the token): the login of each account in the
        /// institution off, its unused password tokens used, the staff link cleared, and HasInstitutionPortalAccess cleared on an account with no active login left.
        /// Repository Interaction: Runs StoredProcedure.InstitutionInvitationManage with ActionId DefaultNumber.Two through IDapperHandler.QuerySingleAsync.
        /// Response Details: The number of staff rows revoked, or the refusal code.
        /// </remarks>
        /// <param name="input">The institution and the optional staff row.</param>
        /// <returns>The number of staff rows revoked, or a refusal code (0, -3, -12).</returns>
        public async Task<int> RevokeAsync(InstitutionAdministratorRevokeDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two, input.InstitutionId);
            parameters.Add(Params.InstitutionInvitation.StaffId, input.StaffId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionInvitationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Revokes and ends the current Admin(s) of an institution the caller owns and adds the new Admin's staff row, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: The Replace Admin action of the Administrators tab of an owner portal (Institutions IN2, security review).
        /// Request Flow: InstitutionInvitationService.ReplaceAdminAsync() -> InstitutionInvitationRepository.ReplaceAsync() -> SQL Server.
        /// Validation Details: None; the body was validated before the action ran.
        /// Business Logic: In SQL Server, with the owner rule of dbo.usp_Institution_Manage: the access of the current Admin(s) revoked as RevokeAsync, their staff rows ended,
        /// and a new current staff row with IsPortalAdmin = 1 (the same job role); the service invites it afterwards.
        /// Repository Interaction: Runs StoredProcedure.InstitutionInvitationManage with ActionId DefaultNumber.Three through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new staff row identifier, or the refusal code.
        /// </remarks>
        /// <param name="input">The institution and the new Admin.</param>
        /// <returns>The new staff row identifier, or a refusal code (0, -3, -9, -10, -13).</returns>
        public async Task<int> ReplaceAsync(InstitutionAdministratorReplaceDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Three, input.InstitutionId);
            parameters.Add(Params.InstitutionInvitation.AdminFirstName, input.AdminFirstName, DbType.String, size: InstitutionRegisterLimits.PersonNameMaxLength);
            parameters.Add(Params.InstitutionInvitation.AdminLastName, input.AdminLastName, DbType.String, size: InstitutionRegisterLimits.PersonNameMaxLength);
            parameters.Add(Params.InstitutionInvitation.AdminEmail, input.AdminEmail, DbType.String, size: InstitutionRegisterLimits.EmailMaxLength);
            return await dapperHandler.QuerySingleAsync<int>(StoredProcedure.InstitutionInvitationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of an owner-side call: the action, the institution, the portal of the signed-in user (diocese, parish, congregation, province, house) and the
        /// editor, all from the token except the institution.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, int institutionId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.InstitutionInvitation.InstitutionId, institutionId, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, ConversionHelper.ToPositiveIdOrNull(userContext.DioceseId), DbType.Int32);
            parameters.Add(Params.Common.ParishId, ConversionHelper.ToPositiveIdOrNull(userContext.ParishId), DbType.Int32);
            parameters.Add(Params.Common.CongregationId, ConversionHelper.ToPositiveIdOrNull(userContext.CongregationId), DbType.Int32);
            parameters.Add(Params.Common.ProvinceId, ConversionHelper.ToPositiveIdOrNull(userContext.ProvinceId), DbType.Int32);
            parameters.Add(Params.Common.HouseId, ConversionHelper.ToPositiveIdOrNull(userContext.HouseId), DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
