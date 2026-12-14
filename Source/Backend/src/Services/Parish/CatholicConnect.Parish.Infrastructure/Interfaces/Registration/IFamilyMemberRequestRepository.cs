namespace CatholicConnect.Parish.Infrastructure.Interfaces.Registration
{
    /// <summary>
    /// Data access of the family member requests of the member portal (script 908): the Head of Family asks for a new member of the family; the request is a
    /// member registration (Parish.Registration kind 2) sent from the application, with the head's family fixed, and waits on the New Registrations page.
    /// The parish and the account are the token's.
    /// </summary>
    public interface IFamilyMemberRequestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads whether the caller is the Head of Family and, for the head, the family's requests made in the application.
        /// </summary>
        /// <returns>The head flag and the requests, newest first.</returns>
        Task<FamilyMemberRequestListResult> GetMyRequestsAsync();

        /// <summary>
        /// Reads the lists of the Add Family Member dialog: prefixes, ethnicities, blood groups and relationship types.
        /// </summary>
        /// <returns>The lists.</returns>
        Task<FamilyMemberRequestOptionsResult> GetOptionsAsync();

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a request of the Head of Family for a new member of the family.
        /// </summary>
        /// <param name="input">The person (the head flag is ignored).</param>
        /// <returns>The new registration id, or a RegistrationSaveStatus (0, -3, -9, -10, -15, -96, -97).</returns>
        Task<RegistrationSaveResult> AddRequestAsync(FamilyMemberProfileDTO input);

        #endregion POST Methods
    }
}
