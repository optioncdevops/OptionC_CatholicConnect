namespace CatholicConnect.JobPortal.Infrastructure.Interfaces.Employer
{
    /// <summary>
    /// Data access of the employer profile of the poster's unit: JobPortal.usp_Employer_Manage (script 691), scoped by the procedure to the unit of the signed-in account.
    /// </summary>
    public interface IEmployerRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the employer profile of the poster's unit (ActionId 1).
        /// </summary>
        /// <returns>The profile (a row even before the first save), or null when the account is not a current Poster.</returns>
        Task<EmployerResult?> GetEmployerAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the about text and website of the poster's unit (ActionId 2).
        /// </summary>
        /// <param name="input">The about text (already sanitised) and website.</param>
        /// <returns>The outcome: 1, or JobManageStatus.NotPoster.</returns>
        Task<JobManageResult> SaveEmployerAsync(EmployerDTO input);

        /// <summary>
        /// Sets or removes the logo of the poster's unit (ActionId 3).
        /// </summary>
        /// <param name="fileName">The stored file name, or null to remove the logo.</param>
        /// <returns>The outcome: 1 with the replaced file name, or JobManageStatus.NotPoster.</returns>
        Task<JobManageResult> SetEmployerLogoAsync(string? fileName);

        #endregion POST Methods
    }
}
