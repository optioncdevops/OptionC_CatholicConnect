namespace CatholicConnect.DPCommon.Application.Contracts.InstitutionInvitation
{
    /// <summary>
    /// The invitation of an institution's first Admin to the Institution portal (Institutions phase IN2, decisions IN8 and IN19), run by the owner portals (Diocese, Parish,
    /// Congregation) right after they create an institution; and the owner side of the Admin's access afterwards: revoke it, or name a new Admin (security review, IN2).
    /// </summary>
    public interface IInstitutionInvitationService
    {
        #region POST Methods

        /// <summary>
        /// Creates or reuses the account of the institution's portal Admin, gives it the access and mails the invitation; never throws (a failure is logged and answered as Failed).
        /// </summary>
        /// <param name="institutionId">The institution the insert has just created.</param>
        /// <returns>What happened.</returns>
        Task<InstitutionInvitationOutcome> InviteAdminAsync(int institutionId);

        /// <summary>
        /// Creates or reuses the account of one staff row of an institution (or, with no staff row, of its portal Admin), gives it the access and mails the invitation; never
        /// throws (a failure is logged and answered as Failed). Used by the Can Sign In switch and the Import Staff confirm of the Institution portal (phase IN3).
        /// </summary>
        /// <param name="institutionId">The institution of the token or of the insert.</param>
        /// <param name="staffId">The staff row to invite, or null for the institution's portal Admin.</param>
        /// <returns>What happened.</returns>
        Task<InstitutionInvitationOutcome> InviteStaffAsync(int institutionId, int? staffId);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Revokes the Institution portal access of the current Admin(s), or of one staff row, of an institution the signed-in user's portal owns.
        /// </summary>
        /// <param name="input">The institution and the optional staff row.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RevokeAdminAsync(InstitutionAdministratorRevokeDTO input);

        /// <summary>
        /// Names a new Admin of an institution the signed-in user's portal owns: the current Admin loses the access and is ended, the new one is added and invited.
        /// </summary>
        /// <param name="input">The institution and the new Admin.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReplaceAdminAsync(InstitutionAdministratorReplaceDTO input);

        #endregion PUT Methods
    }
}
