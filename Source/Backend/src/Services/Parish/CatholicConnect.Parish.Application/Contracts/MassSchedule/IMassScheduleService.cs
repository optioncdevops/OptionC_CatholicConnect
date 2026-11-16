namespace CatholicConnect.Parish.Application.Contracts.MassSchedule
{
    /// <summary>
    /// Business operations of the mass schedule of the signed-in user's parish and its mission parishes, and of its places.
    /// </summary>
    public interface IMassScheduleService
    {
        /// <summary>Returns the parish and its mission parishes with their schedule counts.</summary>
        /// <returns>ResultArgs containing the churches.</returns>
        Task<ResultArgs> GetChurchesAsync();

        /// <summary>Returns the schedule of one church, one row per time.</summary>
        /// <param name="churchId">The parish or one of its mission parishes.</param>
        /// <returns>ResultArgs containing the rows.</returns>
        Task<ResultArgs> GetScheduleAsync(int churchId);

        /// <summary>Returns one schedule with its days and times.</summary>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>ResultArgs containing the schedule.</returns>
        Task<ResultArgs> GetMassScheduleAsync(int id);

        /// <summary>Returns the lists of the schedule form.</summary>
        /// <returns>ResultArgs containing the types, days, places and languages.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>Returns the places of the parish with their usage.</summary>
        /// <returns>ResultArgs containing the places.</returns>
        Task<ResultArgs> GetPlacesAsync();

        /// <summary>Adds a schedule.</summary>
        /// <param name="input">The form with the church and the type.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddMassScheduleAsync(MassScheduleDTO input);

        /// <summary>Adds (Id 0) or renames a place.</summary>
        /// <param name="input">The place.</param>
        /// <returns>ResultArgs with the outcome (and the new identifier of an add).</returns>
        Task<ResultArgs> SavePlaceAsync(MassPlaceDTO input);

        /// <summary>Updates a schedule.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateMassScheduleAsync(MassScheduleUpdateDTO input);

        /// <summary>Deletes a schedule.</summary>
        /// <param name="id">The schedule identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteMassScheduleAsync(int id);

        /// <summary>Deletes a place.</summary>
        /// <param name="id">The place identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeletePlaceAsync(int id);
    }
}
