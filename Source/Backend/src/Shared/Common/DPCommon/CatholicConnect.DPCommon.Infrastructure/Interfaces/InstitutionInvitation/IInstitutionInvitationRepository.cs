namespace CatholicConnect.DPCommon.Infrastructure.Interfaces.InstitutionInvitation
{
    /// <summary>
    /// Data access of the invitation of an institution's Admin to the Institution portal (Institutions phase IN2).
    /// </summary>
    public interface IInstitutionInvitationRepository
    {
        #region POST Methods

        /// <summary>
        /// Creates or reuses the account of the institution's Admin (or of a staff row), gives it the access to the institution and stores the invitation token, in one transaction.
        /// </summary>
        /// <param name="input">The institution, the staff row, the random first password and the token hash.</param>
        /// <returns>The account to mail, or null when there is nothing to invite.</returns>
        Task<InstitutionInvitationResult?> InviteAsync(InstitutionInvitationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Revokes the Institution portal access of the current Admin(s) or of one staff row of an institution the caller owns, in one transaction.
        /// </summary>
        /// <param name="input">The institution and the optional staff row.</param>
        /// <returns>The number of staff rows revoked, or a refusal code (0, -3, -12).</returns>
        Task<int> RevokeAsync(InstitutionAdministratorRevokeDTO input);

        /// <summary>
        /// Revokes and ends the current Admin(s) of an institution the caller owns and adds the new Admin's staff row, in one transaction.
        /// </summary>
        /// <param name="input">The institution and the new Admin.</param>
        /// <returns>The new staff row identifier, or a refusal code (0, -3, -9, -10, -13).</returns>
        Task<int> ReplaceAsync(InstitutionAdministratorReplaceDTO input);

        #endregion PUT Methods
    }
}
