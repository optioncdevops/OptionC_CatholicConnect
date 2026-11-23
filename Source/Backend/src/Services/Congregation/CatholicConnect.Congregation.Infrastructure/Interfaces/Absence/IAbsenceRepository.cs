namespace CatholicConnect.Congregation.Infrastructure.Interfaces.Absence
{
    /// <summary>
    /// Data access of the away and abroad records of the Congregation portal (Congregation.usp_Absence_Manage, script 397), always in the token's scope.
    /// </summary>
    public interface IAbsenceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the absences in the token's scope.
        /// </summary>
        /// <param name="query">The paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<AbsenceResult>> GetListAsync(AbsenceQueryDTO query);

        /// <summary>
        /// Reads one absence in scope.
        /// </summary>
        /// <param name="id">The absence identifier.</param>
        /// <returns>The absence, or null when it is not in scope.</returns>
        Task<AbsenceResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the purposes, the countries and the country of a presence's diocese.
        /// </summary>
        /// <param name="query">The optional presence.</param>
        /// <returns>The options.</returns>
        Task<CongregationAbsenceOptionsResult> GetOptionsAsync(AbsenceOptionQueryDTO query);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records an absence of a member in scope.
        /// </summary>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>The new identifier, or a CongregationAbsenceOutcome.</returns>
        Task<int> AddAsync(CongregationAbsenceDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an absence in scope.
        /// </summary>
        /// <param name="input">The absence and its new fields.</param>
        /// <returns>A CongregationAbsenceOutcome.</returns>
        Task<int> UpdateAsync(CongregationAbsenceUpdateDTO input);

        /// <summary>
        /// Records the return of an absence in scope.
        /// </summary>
        /// <param name="input">The absence and the return date.</param>
        /// <returns>A CongregationAbsenceOutcome.</returns>
        Task<int> RecordReturnAsync(CongregationAbsenceReturnDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an absence in scope.
        /// </summary>
        /// <param name="id">The absence identifier.</param>
        /// <returns>A CongregationAbsenceOutcome.</returns>
        Task<int> DeleteAsync(int id);

        #endregion DELETE Methods
    }
}
