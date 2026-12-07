namespace CatholicConnect.Institution.Infrastructure.Interfaces.StaffExit
{
    /// <summary>
    /// Data access of the Exit tab of Staff Details (Institutions phase IN5): Institution.usp_StaffExit_Manage (script 744). The institution and the user come from
    /// UserContextData.
    /// </summary>
    public interface IStaffExitRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the newest exit of the person of a staff row and the person's current state here (ActionId 3).
        /// </summary>
        /// <param name="staffId">Any live staff row of the person.</param>
        /// <returns>The exit (Id null when none yet), or null when the staff row is not found.</returns>
        Task<StaffExitResult?> GetAsync(int staffId);

        /// <summary>
        /// Reads the active exit reasons (ActionId 4).
        /// </summary>
        /// <returns>The reasons in their order.</returns>
        Task<List<StaffTrackingOptionResult>> GetReasonsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an exit: ends every current staff row of the person and switches the login off in one transaction (ActionId 1).
        /// </summary>
        /// <param name="input">The staff row, the date and the fields.</param>
        /// <returns>The new exit identifier, or a StaffExitOutcome refusal (0 or less).</returns>
        Task<int> AddAsync(StaffExitDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the reason, the rehire flag and the note of an exit (ActionId 2).
        /// </summary>
        /// <param name="input">The exit and the fields.</param>
        /// <returns>The StaffExitOutcome.</returns>
        Task<int> UpdateAsync(StaffExitUpdateDTO input);

        #endregion PUT Methods
    }
}
