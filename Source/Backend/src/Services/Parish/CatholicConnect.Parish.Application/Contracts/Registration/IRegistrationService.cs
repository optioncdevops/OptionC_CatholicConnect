namespace CatholicConnect.Parish.Application.Contracts.Registration
{
    /// <summary>
    /// Business logic of the online registrations on New Registrations: the list, the detail, the approval (the family or the member is created), the rejection,
    /// the registration link and the family picker of a member registration.
    /// </summary>
    public interface IRegistrationService
    {
        /// <summary>
        /// Returns one page of the registrations of the parish.
        /// </summary>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetRegistrationsAsync(RegistrationQueryDTO query);

        /// <summary>
        /// Returns one registration of the parish with its people.
        /// </summary>
        /// <param name="id">The registration identifier.</param>
        /// <returns>ResultArgs containing the registration and its people.</returns>
        Task<ResultArgs> GetRegistrationAsync(int id);

        /// <summary>
        /// Returns the registration key of the parish and its switch.
        /// </summary>
        /// <returns>ResultArgs containing the key and the switch.</returns>
        Task<ResultArgs> GetLinkAsync();

        /// <summary>
        /// Returns one page of the families of the parish for the family picker.
        /// </summary>
        /// <param name="query">The paging and the search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> SearchFamiliesAsync(RegistrationFamilyQueryDTO query);

        /// <summary>
        /// Approves a waiting registration.
        /// </summary>
        /// <param name="input">The registration and the family of a member (none makes a one-person family).</param>
        /// <returns>ResultArgs with the outcome and the family identifier.</returns>
        Task<ResultArgs> ApproveAsync(RegistrationApproveDTO input);

        /// <summary>
        /// Rejects a waiting registration.
        /// </summary>
        /// <param name="input">The registration and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RejectAsync(RegistrationRejectDTO input);

        /// <summary>
        /// Turns the public registration link of the parish on or off.
        /// </summary>
        /// <param name="input">The switch value.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetLinkAsync(RegistrationLinkDTO input);
    }
}
