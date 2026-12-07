namespace CatholicConnect.Institution.Infrastructure.Interfaces.StaffAccess
{
    /// <summary>
    /// Data access of the Access tab of a staff person (decision IN9, Institutions phase IN3 item IN3-6) through Institution.usp_StaffAccess_Manage (script 728). The institution
    /// and the caller come from UserContextData.
    /// </summary>
    public interface IStaffAccessRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the access of a staff person on every grantable feature (ActionId 1).
        /// </summary>
        /// <param name="staffId">The staff row.</param>
        /// <returns>The outcome, the role of the person's login and the features.</returns>
        Task<StaffAccessResult> GetStaffAccessAsync(int staffId);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the access of a staff person (ActionId 2).
        /// </summary>
        /// <param name="input">The staff row and the access per feature.</param>
        /// <returns>The outcome (StaffAccessOutcome).</returns>
        Task<int> SaveStaffAccessAsync(StaffAccessDTO input);

        #endregion PUT Methods
    }
}
