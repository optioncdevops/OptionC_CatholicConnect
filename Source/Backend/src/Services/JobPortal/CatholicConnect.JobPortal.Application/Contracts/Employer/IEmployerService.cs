namespace CatholicConnect.JobPortal.Application.Contracts.Employer
{
    /// <summary>
    /// Business contract of the employer profile of the poster's unit (phase JP1a): about text, website and logo.
    /// </summary>
    public interface IEmployerService
    {
        #region GET Methods

        /// <summary>
        /// Returns the employer profile of the poster's unit.
        /// </summary>
        /// <returns>ResultArgs with the EmployerResult, or Forbidden.</returns>
        Task<ResultArgs> GetEmployerAsync();

        /// <summary>
        /// Returns the logo of the poster's unit.
        /// </summary>
        /// <returns>ResultArgs with a FileDownloadResult, or NotFound / Forbidden.</returns>
        Task<ResultArgs> GetEmployerLogoAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the about text and website of the poster's unit.
        /// </summary>
        /// <param name="input">The about text and website.</param>
        /// <returns>ResultArgs with Success, or Forbidden.</returns>
        Task<ResultArgs> SaveEmployerAsync(EmployerDTO input);

        /// <summary>
        /// Stores the logo of the poster's unit, replacing the one it had.
        /// </summary>
        /// <param name="input">The image.</param>
        /// <returns>ResultArgs with Success, or Forbidden.</returns>
        Task<ResultArgs> SaveEmployerLogoAsync(EmployerLogoDTO input);

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Removes the logo of the poster's unit.
        /// </summary>
        /// <returns>ResultArgs with Success, or NotFound / Forbidden.</returns>
        Task<ResultArgs> DeleteEmployerLogoAsync();

        #endregion DELETE Methods
    }
}
