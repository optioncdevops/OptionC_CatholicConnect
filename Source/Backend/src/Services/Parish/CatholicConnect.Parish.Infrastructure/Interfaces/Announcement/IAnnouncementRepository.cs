namespace CatholicConnect.Parish.Infrastructure.Interfaces.Announcement
{
    /// <summary>
    /// Data access of the announcements (Parish.usp_Announcement_Manage) for the signed-in user's parish, user and role.
    /// </summary>
    public interface IAnnouncementRepository
    {
        /// <summary>Reads one page of the announcements the caller may see.</summary>
        /// <param name="query">The paging, search, sort values and the optional range.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<AnnouncementListResult>> GetListAsync(AnnouncementQueryDTO query);

        /// <summary>Reads one announcement the caller may see with its audience.</summary>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The announcement, or null.</returns>
        Task<AnnouncementResult?> GetByIdAsync(int id);

        /// <summary>Reads the audiences a parish announcement may address.</summary>
        /// <returns>The audiences.</returns>
        Task<List<LookupResult>> GetAudiencesAsync();

        /// <summary>Adds an announcement of the parish.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The outcome.</returns>
        Task<AnnouncementSaveResult> AddAsync(AnnouncementDTO input);

        /// <summary>Updates an announcement of the parish.</summary>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        Task<AnnouncementSaveResult> UpdateAsync(AnnouncementUpdateDTO input);

        /// <summary>Deletes (soft delete) an announcement of the parish.</summary>
        /// <param name="id">The announcement identifier.</param>
        /// <returns>The outcome.</returns>
        Task<AnnouncementSaveResult> DeleteAsync(int id);
    }
}
