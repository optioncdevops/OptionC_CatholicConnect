namespace CatholicConnect.Parish.Infrastructure.Interfaces.SacramentApplication
{
    /// <summary>
    /// Repository contract of the sacrament applications of the Parish microservice (Parish.usp_SacramentApplication_Manage, script 902): the Head of Family
    /// applies for Baptism, First Holy Communion or Confirmation of a member of the family; the parish staff approve or reject.
    /// </summary>
    public interface ISacramentApplicationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the applications of the parish.
        /// </summary>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SacramentApplicationResult>> GetListAsync(SacramentApplicationQueryDTO query);

        /// <summary>
        /// Reads one page of the signed-in member's applications: the family's for its head, the own for another member.
        /// </summary>
        /// <param name="query">The paging, the search and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<SacramentApplicationResult>> GetMyListAsync(SacramentApplicationQueryDTO query);

        /// <summary>
        /// Reads whether the signed-in member heads the family and the members the head may apply for.
        /// </summary>
        /// <returns>The options.</returns>
        Task<SacramentApplicationOptionsResult> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves an application of the signed-in Head of Family.
        /// </summary>
        /// <param name="input">The member, the sacrament, the preferred date and the notes.</param>
        /// <returns>The outcome.</returns>
        Task<SacramentApplicationSaveResult> AddAsync(SacramentApplicationDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Approves or rejects a pending application of the parish.
        /// </summary>
        /// <param name="input">The application and the note.</param>
        /// <param name="state">The decision.</param>
        /// <returns>The outcome.</returns>
        Task<SacramentApplicationSaveResult> DecideAsync(SacramentApplicationDecisionDTO input, SacramentApplicationState state);

        #endregion PUT Methods
    }
}
