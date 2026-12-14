namespace CatholicConnect.Parish.Application.Contracts.Registration
{
    /// <summary>
    /// Business contract of the family member requests of the member portal (script 884): the Head of Family asks for a new member of the family; the parish
    /// office approves or rejects the request on New Registrations, and on approval the person becomes a member of that family.
    /// </summary>
    public interface IFamilyMemberRequestService
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in Head of Family's requests for new family members.
        /// </summary>
        /// <returns>ResultArgs containing the requests, or Forbidden for a member who is not the head.</returns>
        Task<ResultArgs> GetMyRequestsAsync();

        /// <summary>
        /// Returns the lists of the Add Family Member dialog.
        /// </summary>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a request of the signed-in Head of Family for a new member of the family.
        /// </summary>
        /// <param name="input">The person.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddRequestAsync(FamilyMemberProfileDTO input);

        #endregion POST Methods
    }
}
