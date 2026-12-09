namespace CatholicConnect.Institution.Application.Contracts.StaffAccess
{
    /// <summary>
    /// The Access tab of a staff person (decision IN9; Institutions phase IN3 item IN3-6): the Admin gives a person who can sign in None, View or Manage on each grantable
    /// feature (Institution.UserModuleAccess).
    /// </summary>
    public interface IStaffAccessService
    {
        #region GET Methods

        /// <summary>
        /// Returns the access of a staff person on every grantable feature.
        /// </summary>
        /// <param name="query">The staff row.</param>
        /// <returns>ResultArgs containing a StaffAccessResult.</returns>
        Task<ResultArgs> GetStaffAccessAsync(StaffAccessQueryDTO query);

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the access of a staff person.
        /// </summary>
        /// <param name="input">The staff row and the access per feature.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveStaffAccessAsync(StaffAccessDTO input);

        #endregion PUT Methods
    }
}
