namespace CatholicConnect.ParishAcutis.Application.Contracts.LoginTransfer
{
    /// <summary>
    /// Service contract of the "Sign In As" transfers: an Acutis administrator opens the Diocese or the Parish portal as the administrator of one diocese or parish, or as one chosen user of it (script 909).
    /// </summary>
    public interface ILoginTransferService
    {
        #region POST Methods

        /// <summary>
        /// Creates a one-time transfer for the administrator of a diocese or a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the diocese and parish grids.
        /// Validation Details: The id was bound from the query string; the feature right (Read/Write on Diocese or Parish) was checked by FeatureAccessFilter before the action.
        /// Business Logic: The procedure refuses an unknown record, a closed diocese, a missing administrator and an administrator who cannot sign in; the creator is the signed-in user of UserContextData; the answer carries the transfer id and the address of the portal's auto-login page.
        /// Repository Interaction: Calls ILoginTransferRepository.CreateAsync().
        /// Response Details: Success with LoginTransferCreatedResult; NotFound; Conflict with a typed message; InternalServerError (logged, also when the portal address is not configured).
        /// </remarks>
        /// <param name="portal">The portal to open: the Diocese portal or the Parish portal.</param>
        /// <param name="targetId">The id of the diocese or of the main parish.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateTransferAsync(LoginTransferPortal portal, int targetId);

        /// <summary>
        /// Creates a one-time transfer for one chosen user of a diocese or a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the Diocese Users and Parish Users pages.
        /// Validation Details: The ids were bound from the query string; the feature right (Read/Write on Diocese or Parish) was checked by FeatureAccessFilter before the action.
        /// Business Logic: The procedure refuses an unknown diocese or parish, a closed diocese, a user who is not of that diocese or parish and a user who cannot sign in; the creator is the signed-in user of UserContextData; the answer carries the transfer id and the address of the portal's auto-login page.
        /// Repository Interaction: Calls ILoginTransferRepository.CreateForUserAsync().
        /// Response Details: Success with LoginTransferCreatedResult; BadRequest; NotFound; Conflict with a typed message; InternalServerError (logged, also when the portal address is not configured).
        /// </remarks>
        /// <param name="portal">The portal to open: the Diocese portal or the Parish portal.</param>
        /// <param name="targetId">The id of the diocese or of the main parish.</param>
        /// <param name="userId">The id of the user to sign in as.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> CreateUserTransferAsync(LoginTransferPortal portal, int targetId, int userId);

        #endregion POST Methods
    }
}
