namespace CatholicConnect.Congregation.Application.Contracts.Absence
{
    /// <summary>
    /// The away and abroad records of the Congregation portal (RC7): the list, one absence, the options, add, update, record return and delete.
    /// </summary>
    public interface IAbsenceService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the absences in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAbsenceListAsync(AbsenceQueryDTO query);

        /// <summary>
        /// Returns one absence in the token's scope.
        /// </summary>
        /// <param name="id">The absence identifier.</param>
        /// <returns>ResultArgs containing the absence.</returns>
        Task<ResultArgs> GetAbsenceByIdAsync(int id);

        /// <summary>
        /// Returns the purposes, the countries and the country of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence.</param>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetAbsenceOptionsAsync(AbsenceOptionQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an absence of a member in the token's scope.
        /// </summary>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>ResultArgs with the new id.</returns>
        Task<ResultArgs> AddAbsenceAsync(CongregationAbsenceDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence in the token's scope.
        /// </summary>
        /// <param name="input">The absence and its new fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAbsenceAsync(CongregationAbsenceUpdateDTO input);

        /// <summary>
        /// Records the return of an absence in the token's scope.
        /// </summary>
        /// <param name="input">The absence and the return date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RecordReturnAsync(CongregationAbsenceReturnDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an absence in the token's scope.
        /// </summary>
        /// <param name="id">The absence identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAbsenceAsync(int id);

        #endregion DELETE Methods
    }
}
