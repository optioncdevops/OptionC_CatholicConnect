namespace CatholicConnect.Donor.Infrastructure.Interfaces.EventDonor
{
    /// <summary>
    /// Data access of the donor-side events (Donor.usp_EventDonor_Manage ActionIds 1 to 3). The caller, his organisation and his role are always
    /// those of UserContextData.
    /// </summary>
    public interface IEventDonorRepository
    {
        /// <summary>
        /// Returns one page of the event cards of the caller's organisations.
        /// </summary>
        /// <param name="query">Paging, search, sort and the shown status.</param>
        /// <returns>The page (CanPay not yet set).</returns>
        Task<PagedResult<DonorEventCardResult>> GetEventsAsync(EventDonorQueryDTO query);

        /// <summary>
        /// Returns the details of an event the caller may see, with its images.
        /// </summary>
        /// <param name="key">The event.</param>
        /// <returns>The details (CanPay not yet set), or null when the caller may not see the event.</returns>
        Task<DonorEventDetailResult?> GetEventDetailsAsync(EventDonorKeyDTO key);

        /// <summary>
        /// Returns the file name of an image of an event the caller may see.
        /// </summary>
        /// <param name="key">The event and the image.</param>
        /// <returns>The file name, or null.</returns>
        Task<StoredFileResult?> GetImageFileNameAsync(EventDonorImageDTO key);
    }
}
