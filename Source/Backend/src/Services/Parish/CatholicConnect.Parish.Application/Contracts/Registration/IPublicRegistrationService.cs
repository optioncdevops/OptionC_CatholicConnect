namespace CatholicConnect.Parish.Application.Contracts.Registration
{
    /// <summary>
    /// Business logic of the public registration page (no sign-in): the parish card and the lists of a registration key, and the family and member submissions.
    /// </summary>
    public interface IPublicRegistrationService
    {
        /// <summary>
        /// Returns the public registration page of a key.
        /// </summary>
        /// <param name="key">The registration key of the parish.</param>
        /// <returns>ResultArgs containing the parish card and the lists.</returns>
        Task<ResultArgs> GetFormAsync(Guid key);

        /// <summary>
        /// Saves a public family registration.
        /// </summary>
        /// <param name="input">The key, the family and its people.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SubmitFamilyAsync(PublicFamilyRegistrationDTO input);

        /// <summary>
        /// Saves a public member registration.
        /// </summary>
        /// <param name="input">The key, the person and the person's address.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SubmitMemberAsync(PublicMemberRegistrationDTO input);
    }
}
