namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.LoginTransfer
{
    /// <summary>
    /// Repository contract of the sign-in-as transfers an Acutis administrator creates (dbo.LoginTransfer). The consuming side lives in the Diocese and Parish APIs.
    /// </summary>
    public interface ILoginTransferRepository
    {
        #region POST Methods

        /// <summary>
        /// Creates a transfer that signs in as the administrator of a diocese or a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the diocese and parish grids.
        /// Repository Interaction: Calls dbo.usp_LoginTransfer_Manage with ActionId One (diocese) or Two (parish); CreatedBy is the signed-in Acutis user from UserContextData.
        /// </remarks>
        /// <param name="portal">The portal to open: the Diocese portal or the Parish portal.</param>
        /// <param name="targetId">The id of the diocese or of the main parish.</param>
        /// <returns>The new transfer id, or the reason it was refused.</returns>
        Task<LoginTransferResult?> CreateAsync(LoginTransferPortal portal, int targetId);

        /// <summary>
        /// Creates a transfer that signs in as one chosen user of a diocese or a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Sign In action of the Diocese Users and Parish Users pages.
        /// Repository Interaction: Calls dbo.usp_LoginTransfer_Manage with ActionId Four (diocese user) or Five (parish user); CreatedBy is the signed-in Acutis user from UserContextData.
        /// </remarks>
        /// <param name="portal">The portal to open: the Diocese portal or the Parish portal.</param>
        /// <param name="targetId">The id of the diocese or of the main parish.</param>
        /// <param name="userId">The id of the dbo.UserDetails account to sign in as.</param>
        /// <returns>The new transfer id, or the reason it was refused.</returns>
        Task<LoginTransferResult?> CreateForUserAsync(LoginTransferPortal portal, int targetId, int userId);

        #endregion POST Methods
    }
}
