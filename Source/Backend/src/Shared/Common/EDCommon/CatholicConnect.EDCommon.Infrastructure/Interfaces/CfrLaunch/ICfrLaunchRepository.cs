namespace CatholicConnect.EDCommon.Infrastructure.Interfaces.CfrLaunch
{
    /// <summary>
    /// Data access contract of the "last app" of a person, shared by the Event and Donor services (dbo.usp_UserLastApp_Manage).
    /// Infrastructure Responsibility:
    /// - Reads which of the two apps an account signed in to last and records a sign-in.
    /// </summary>
    public interface ICfrLaunchRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the app an account signed in to last.
        /// </summary>
        /// <remarks>
        /// Purpose: Decide at a CFR launch whether the person belongs in the other app.
        /// Request Flow: ICfrLaunchRouter.GetRedirectUrlAsync() -> ICfrLaunchRepository.GetLastAppAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.UserLastAppManage with ActionId DefaultNumber.One.
        /// Response Details: 1 Event, 2 Donor, 0 when none was recorded.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <returns>The app identifier, or 0.</returns>
        Task<int> GetLastAppAsync(int userId);

        /// <summary>
        /// Redeems a hand-over token: returns what was stored with it and deletes it.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign a person in to the second app after the first app proved them with CFR.
        /// Request Flow: ICfrLaunchRouter.RedeemTransferAsync() -> ICfrLaunchRepository.RedeemTransferAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; the procedure deletes the row as it reads it, so a token works once, and answers nothing for a token older than 2 minutes.
        /// Repository Interaction: Runs StoredProcedure.CfrLaunchTransferManage with ActionId DefaultNumber.Two.
        /// Response Details: What CFR proved, or null when the token is unknown, used or expired.
        /// </remarks>
        /// <param name="transferToken">The hand-over token.</param>
        /// <returns>What CFR proved, or null.</returns>
        Task<CfrLaunchExchangeResult?> RedeemTransferAsync(string transferToken);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records that an account signed in to an app.
        /// </summary>
        /// <remarks>
        /// Purpose: Remember the app for the next CFR launch.
        /// Request Flow: ICfrLaunchRouter -> ICfrLaunchRepository.RecordSignInAsync() -> SQL Server.
        /// Validation Details: None; the procedure ignores an app other than 1 or 2.
        /// Business Logic: None.
        /// Repository Interaction: Runs StoredProcedure.UserLastAppManage with ActionId DefaultNumber.Two.
        /// Response Details: The number of rows changed.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <param name="appId">The app: 1 Event, 2 Donor.</param>
        /// <returns>The number of rows changed.</returns>
        Task<int> RecordSignInAsync(int userId, int appId);

        /// <summary>
        /// Stores what CFR proved, so the other app can sign the person in, and returns the hand-over token.
        /// </summary>
        /// <remarks>
        /// Purpose: Hand a person who opened one app from CFR over to the app they signed in to last, without a second CFR code.
        /// Request Flow: ICfrLaunchRouter.GetRedirectUrlAsync() -> ICfrLaunchRepository.CreateTransferAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: None; the procedure deletes the expired rows, makes a random token and keeps the row for 2 minutes.
        /// Repository Interaction: Runs StoredProcedure.CfrLaunchTransferManage with ActionId DefaultNumber.One.
        /// Response Details: The hand-over token (64 hexadecimal characters).
        /// </remarks>
        /// <param name="exchange">What CFR proved at the launch.</param>
        /// <returns>The hand-over token.</returns>
        Task<string> CreateTransferAsync(CfrLaunchExchangeResult exchange);

        #endregion POST Methods
    }
}
