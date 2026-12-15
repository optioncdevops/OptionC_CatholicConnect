namespace CatholicConnect.Parish.Infrastructure.Interfaces.Registration
{
    /// <summary>
    /// Data access of the online registration (Parish.usp_Registration_Manage): the public form and submissions by the registration key, and the parish staff's
    /// list, detail, approval, rejection, link and family picker for the signed-in user's parish.
    /// </summary>
    public interface IRegistrationRepository
    {
        /// <summary>
        /// Reads the public registration page of a key: the parish card and the lists of the form.
        /// </summary>
        /// <param name="key">The registration key.</param>
        /// <returns>The page, or null when the key is unknown.</returns>
        Task<RegistrationFormResult?> GetFormAsync(Guid key);

        /// <summary>
        /// Saves a public family registration.
        /// </summary>
        /// <param name="input">The key, the family and its people.</param>
        /// <returns>The outcome.</returns>
        Task<RegistrationSaveResult> SubmitFamilyAsync(PublicFamilyRegistrationDTO input);

        /// <summary>
        /// Saves a public member registration.
        /// </summary>
        /// <param name="input">The key, the person and the person's address.</param>
        /// <returns>The outcome.</returns>
        Task<RegistrationSaveResult> SubmitMemberAsync(PublicMemberRegistrationDTO input);

        /// <summary>
        /// Reads one page of the registrations of the parish.
        /// </summary>
        /// <param name="query">The paging, the search, the sort and the filters.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<RegistrationListResult>> GetListAsync(RegistrationQueryDTO query);

        /// <summary>
        /// Reads one registration of the parish with its people.
        /// </summary>
        /// <param name="id">The registration identifier.</param>
        /// <returns>The registration and its people, or null.</returns>
        Task<RegistrationDetailResult?> GetByIdAsync(int id);

        /// <summary>
        /// Reads the registration key of the parish (created with the setting row when missing) and its switch.
        /// </summary>
        /// <returns>The key and the switch, or null when the parish is gone.</returns>
        Task<RegistrationLinkResult?> GetLinkAsync();

        /// <summary>
        /// Reads one page of the families of the parish for the family picker of a member registration.
        /// </summary>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<RegistrationFamilyResult>> SearchFamiliesAsync(RegistrationFamilyQueryDTO query);

        /// <summary>
        /// Approves a waiting registration of the parish.
        /// </summary>
        /// <param name="input">The registration and the family of a member (none makes a one-person family).</param>
        /// <returns>The outcome (the family id, joined or made, when done).</returns>
        Task<RegistrationSaveResult> ApproveAsync(RegistrationApproveDTO input);

        /// <summary>
        /// Rejects a waiting registration of the parish.
        /// </summary>
        /// <param name="input">The registration and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<RegistrationSaveResult> RejectAsync(RegistrationRejectDTO input);

        /// <summary>
        /// Turns the public registration link of the parish on or off.
        /// </summary>
        /// <param name="input">The switch value.</param>
        /// <returns>The outcome: 1 done, 0 the parish is gone or is a mission parish.</returns>
        Task<RegistrationSaveResult> SetLinkAsync(RegistrationLinkDTO input);
    }
}
