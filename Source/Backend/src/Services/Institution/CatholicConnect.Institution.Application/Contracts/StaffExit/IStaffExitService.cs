namespace CatholicConnect.Institution.Application.Contracts.StaffExit
{
    /// <summary>
    /// Business logic of the Exit tab of Staff Details (Institutions phase IN5, feature 3 Staff).
    /// </summary>
    public interface IStaffExitService
    {
        #region GET Methods

        /// <summary>
        /// Returns the newest exit of the person of a staff row and the person's current state here.
        /// </summary>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>ResultArgs containing a StaffExitResult.</returns>
        Task<ResultArgs> GetAsync(int staffId);

        /// <summary>
        /// Returns the active exit reasons.
        /// </summary>
        /// <returns>ResultArgs containing a list of StaffTrackingOptionResult.</returns>
        Task<ResultArgs> GetReasonsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an exit: ends every current staff row of the person and switches the login off.
        /// </summary>
        /// <param name="input">The staff row, the date and the fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(StaffExitDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the reason, the rehire flag and the note of an exit.
        /// </summary>
        /// <param name="input">The exit and the fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(StaffExitUpdateDTO input);

        #endregion PUT Methods
    }
}
