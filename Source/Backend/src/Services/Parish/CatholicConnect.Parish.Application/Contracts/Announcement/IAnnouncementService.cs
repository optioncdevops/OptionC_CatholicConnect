namespace CatholicConnect.Parish.Application.Contracts.Announcement
{
    /// <summary>
    /// Business operations of the announcements of the signed-in user's parish (menu "Announcements", P54).
    /// </summary>
    public interface IAnnouncementService
    {
        /// <summary>Returns one page of the announcements the caller may see.</summary>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetAnnouncementsAsync(AnnouncementQueryDTO query);

        /// <summary>Returns one announcement the caller may see with its audience.</summary>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>ResultArgs containing the announcement.</returns>
        Task<ResultArgs> GetAnnouncementAsync(int id);

        /// <summary>Returns the audiences a parish announcement may address.</summary>
        /// <returns>ResultArgs containing the audiences.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>Adds an announcement of the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddAnnouncementAsync(AnnouncementDTO input);

        /// <summary>Updates an announcement of the parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAnnouncementAsync(AnnouncementUpdateDTO input);

        /// <summary>Deletes an announcement of the parish.</summary>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteAnnouncementAsync(int id);
    }
}
