namespace CatholicConnect.Donor.Infrastructure.Interfaces.EventSetting
{
    /// <summary>
    /// Data access of Upcoming Events and Event Settings of the Admin's organisation (Donor.usp_EventDonor_Manage ActionIds 4 to 6). The
    /// organisation is always UserContextData.OrganizationId.
    /// </summary>
    public interface IEventSettingRepository
    {
        /// <summary>
        /// Returns one page of the upcoming fund-raising events of the organisation.
        /// </summary>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<UpcomingEventResult>> GetUpcomingAsync(UpcomingEventQueryDTO query);

        /// <summary>
        /// Returns one page of the Event Settings switches of the organisation's fund-raising events.
        /// </summary>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<EventSettingResult>> GetSettingsAsync(EventSettingQueryDTO query);

        /// <summary>
        /// Saves the switches of events of the organisation (all or nothing).
        /// </summary>
        /// <param name="input">The switches.</param>
        /// <returns>The outcome row.</returns>
        Task<EventSettingSaveResult> SaveSettingsAsync(EventSettingSaveDTO input);
    }
}
