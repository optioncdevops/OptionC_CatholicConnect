namespace CatholicConnect.Parish.Application.Contracts.SacramentApplication
{
    /// <summary>
    /// Service contract of the sacrament applications of the Parish microservice (script 877): the Head of Family applies in the Member Portal for Baptism, First
    /// Holy Communion or Confirmation of a member of the family; the parish staff approve or reject the application on New Registrations.
    /// </summary>
    public interface ISacramentApplicationService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the applications of the parish.
        /// </summary>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetApplicationsAsync(SacramentApplicationQueryDTO query);

        /// <summary>
        /// Returns one page of the signed-in member's applications: the family's for its head, the own for another member.
        /// </summary>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetMyApplicationsAsync(SacramentApplicationQueryDTO query);

        /// <summary>
        /// Returns whether the signed-in member heads the family and the members the head may apply for.
        /// </summary>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetMyOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an application of the signed-in Head of Family.
        /// </summary>
        /// <param name="input">The member, the sacrament, the preferred date and the notes.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddApplicationAsync(SacramentApplicationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves a pending application of the parish.
        /// </summary>
        /// <param name="input">The application and an optional note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ApproveAsync(SacramentApplicationDecisionDTO input);

        /// <summary>
        /// Rejects a pending application of the parish.
        /// </summary>
        /// <param name="input">The application and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RejectAsync(SacramentApplicationRejectDTO input);

        #endregion PUT Methods
    }
}
