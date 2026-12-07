namespace CatholicConnect.AIAssistant.Application.Contracts.StaffAccess
{
    /// <summary>
    /// Service contract of the server-side right check of the AI Integration pages of the Acutis portal.
    /// Responsibility:
    /// - Reads the right of the signed-in staff user fresh from the database and says whether an action may run.
    /// </summary>
    public interface IStaffAccessService
    {
        #region GET Methods

        /// <summary>
        /// Checks the right of the signed-in Acutis staff user to one AI Integration page.
        /// </summary>
        /// <param name="feature">The page of the action.</param>
        /// <param name="requiresWrite">True when the action changes data.</param>
        /// <returns>ResultArgs whose status says whether the action may run: Success, UnAuthorized, Forbidden or InternalServerError.</returns>
        Task<ResultArgs> CheckStaffAccessAsync(AIAssistantFeature feature, bool requiresWrite);

        #endregion GET Methods
    }
}
