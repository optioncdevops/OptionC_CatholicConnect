namespace CatholicConnect.DPCommon.Application.Contracts.CongregationAbsence
{
    /// <summary>
    /// Business operations of the absences of the members of a congregation present in a diocese (Away And Abroad tabs of Congregation Details and Member Details of both
    /// menus, decision RC8, record only). Every method takes the type of the calling menu; the scope is the signed-in user's diocese.
    /// </summary>
    public interface ICongregationAbsenceService
    {
        /// <summary>
        /// Returns one page of the absences of a presence or of a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="query">The presence or the member, paging, search, sort and the status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetListAsync(CongregationType type, CongregationAbsenceQueryDTO query);

        /// <summary>
        /// Returns one absence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The absence identifier.</param>
        /// <returns>ResultArgs containing the absence.</returns>
        Task<ResultArgs> GetByIdAsync(CongregationType type, int id);

        /// <summary>
        /// Returns the purposes, the countries and the diocese's country.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <returns>ResultArgs containing the options.</returns>
        Task<ResultArgs> GetOptionsAsync(CongregationType type);

        /// <summary>
        /// Adds an absence to a member.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The member and the absence fields.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAsync(CongregationType type, CongregationAbsenceDTO input);

        /// <summary>
        /// Updates an absence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The absence and its fields.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(CongregationType type, CongregationAbsenceUpdateDTO input);

        /// <summary>
        /// Records the return of an absence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="input">The absence and its return date.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RecordReturnAsync(CongregationType type, CongregationAbsenceReturnDTO input);

        /// <summary>
        /// Deletes an absence.
        /// </summary>
        /// <param name="type">The type of the menu.</param>
        /// <param name="id">The absence identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAsync(CongregationType type, int id);
    }
}
