namespace CatholicConnect.Event.Application.Contracts.Authentication
{
    /// <summary>
    /// Service contract of Sign Out for the Event portal users and the participants (QA D68): the token of the request is put on the deny list.
    /// </summary>
    public interface ISignOutService
    {
        #region POST Methods

        /// <summary>
        /// Ends the session of the current token: from now on the API refuses it with 401.
        /// </summary>
        /// <returns>ResultArgs with the outcome and no data.</returns>
        Task<ResultArgs> SignOutAsync();

        #endregion POST Methods
    }
}
