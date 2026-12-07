namespace CatholicConnect.AIAssistant.Infrastructure.Interfaces.StaffAccess
{
    /// <summary>
    /// Data access of the right check of the Acutis staff: AIAssistant.usp_StaffAccess_Check through Dapper.
    /// </summary>
    public interface IStaffAccessRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the right of the signed-in Acutis staff user to one AI Integration page, fresh from the database.
        /// </summary>
        /// <param name="featureId">The menu feature (ParishAcutis.ModuleFeature.Id).</param>
        /// <returns>0 no right (or the user is unknown, inactive or locked), 1 Read/Write, 2 Read only.</returns>
        Task<int> GetStaffAccessRightAsync(int featureId);

        #endregion GET Methods
    }
}
