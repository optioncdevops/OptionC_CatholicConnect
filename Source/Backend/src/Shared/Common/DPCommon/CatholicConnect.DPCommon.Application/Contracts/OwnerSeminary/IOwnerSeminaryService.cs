namespace CatholicConnect.DPCommon.Application.Contracts.OwnerSeminary
{
    /// <summary>
    /// The Seminaries page of the Diocese and Congregation portals (URD 1.3, 7.1): the owner adds and edits its seminaries and creates each seminary's first Administrator.
    /// </summary>
    public interface IOwnerSeminaryService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the caller's seminaries (and, for a diocese, those standing in it, read only).
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminaries list.
        /// Request Flow: SeminaryController.GetSeminaries() -> IOwnerSeminaryService.GetListAsync() -> IOwnerSeminaryRepository.GetListAsync().
        /// Validation Details: OwnerSeminaryQueryDTOValidator ran before the action; the caller is a diocese or congregation user.
        /// Business Logic: Server-side paging, search and sort.
        /// Repository Interaction: GetListAsync.
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(OwnerSeminaryQueryDTO query);

        /// <summary>
        /// Returns one seminary the caller owns or that stands in the caller's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Edit Seminary form and the seminary details.
        /// Request Flow: SeminaryController.GetSeminary() -> IOwnerSeminaryService.GetByIdAsync() -> IOwnerSeminaryRepository.GetByIdAsync().
        /// Validation Details: The caller is a diocese or congregation user.
        /// Business Logic: A seminary the caller may not see answers NoRecordFound.
        /// Repository Interaction: GetByIdAsync.
        /// Response Details: Success with the seminary; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The seminary.</param>
        /// <returns>ResultArgs containing the seminary.</returns>
        Task<ResultArgs> GetByIdAsync(int id);

        /// <summary>
        /// Returns the lists of the Add and Edit Seminary form: dioceses, states and countries.
        /// </summary>
        /// <remarks>
        /// Purpose: The Located In Diocese, State and Country selects.
        /// Request Flow: SeminaryController.GetSeminaryOptions() -> IOwnerSeminaryService.GetOptionsAsync() -> IOwnerSeminaryRepository.GetOptionsAsync().
        /// Validation Details: The caller must be a user of a diocese or a congregation.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IOwnerSeminaryRepository.GetOptionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the lists; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing an OwnerSeminaryOptionsResult.</returns>
        Task<ResultArgs> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a seminary owned by the caller with its first Administrator.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Seminary.
        /// Request Flow: SeminaryController.SaveSeminary() -> IOwnerSeminaryService.AddAsync() -> IOwnerSeminaryRepository.AddAsync().
        /// Validation Details: OwnerSeminaryDTOValidator ran before the action.
        /// Business Logic: The owner comes from the token; name unique among active seminaries; the Administrator e-mail unused; the stages fit the type.
        /// Repository Interaction: AddAsync.
        /// Response Details: Created with the new id; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The seminary and its Administrator.</param>
        /// <returns>ResultArgs containing the new id.</returns>
        Task<ResultArgs> AddAsync(OwnerSeminaryDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a seminary the caller owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Seminary.
        /// Request Flow: SeminaryController.UpdateSeminary() -> IOwnerSeminaryService.UpdateAsync() -> IOwnerSeminaryRepository.UpdateAsync().
        /// Validation Details: OwnerSeminaryUpdateDTOValidator ran before the action.
        /// Business Logic: Owner scope; name unique among active seminaries; the stages fit the type.
        /// Repository Interaction: UpdateAsync.
        /// Response Details: Success; NotFound; Conflict; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The seminary and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(OwnerSeminaryUpdateDTO input);

        /// <summary>
        /// Activates or deactivates a seminary the caller owns.
        /// </summary>
        /// <remarks>
        /// Purpose: Activate / Deactivate on the Seminaries list (a seminary is never deleted).
        /// Request Flow: SeminaryController.SetSeminaryStatus() -> IOwnerSeminaryService.SetStatusAsync() -> IOwnerSeminaryRepository.SetStatusAsync().
        /// Validation Details: OwnerSeminaryStatusDTOValidator ran before the action.
        /// Business Logic: Owner scope.
        /// Repository Interaction: SetStatusAsync.
        /// Response Details: Success; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The seminary and its new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetStatusAsync(OwnerSeminaryStatusDTO input);

        #endregion PUT Methods
    }
}
