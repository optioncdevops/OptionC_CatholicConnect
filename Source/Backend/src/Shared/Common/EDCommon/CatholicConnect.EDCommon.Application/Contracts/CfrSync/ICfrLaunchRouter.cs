namespace CatholicConnect.EDCommon.Application.Contracts.CfrSync
{
    /// <summary>
    /// Decides where a person who opened an app from the CFR app hub belongs, shared by the Event and Donor microservices.
    /// Service Responsibility:
    /// - Remembers which of the two apps a person signed in to last and, at a CFR launch, hands the person over to the other app when that is the one used last.
    /// </summary>
    public interface ICfrLaunchRouter
    {
        /// <summary>
        /// Gives the address that opens the other app for this person when they signed in to that one last; otherwise records the current app and answers null.
        /// </summary>
        /// <remarks>
        /// Purpose: Send a person who opened Event from CFR to Donor (or the other way round) when that is where they were last.
        /// Request Flow: IAuthenticationService.AuthenticateLaunchAsync() -> ICfrLaunchRouter.GetRedirectUrlAsync() -> ICfrLaunchRepository.
        /// Validation Details: None.
        /// Business Logic: Only when RedirectToLastApp is on, the other app has an address configured and the last app recorded is the other one. What CFR proved is stored
        /// as a short-lived, single-use hand-over and the address is the launch page of the other app with only the hand-over token, so the one-time CFR code is not
        /// used twice. The other app records itself when the person arrives there. A failure is logged and never stops the sign-in: the person stays.
        /// Service Interaction: Calls ICfrLaunchRepository.
        /// Response Details: The address of the launch page of the other app, or null.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <param name="currentApp">The app the person opened.</param>
        /// <param name="exchange">What CFR proved at the launch.</param>
        /// <returns>The address that opens the other app, or null.</returns>
        Task<string?> GetRedirectUrlAsync(int userId, EDApp currentApp, CfrLaunchExchangeResult exchange);

        /// <summary>
        /// Gives the address that opens the other app for this person, whatever app they used last. For a person who has no access in the app they opened.
        /// </summary>
        /// <remarks>
        /// Purpose: CFR has one launch URL for both apps, so a person who has access only to the other app must not be refused here: hand them over to it.
        /// Request Flow: IAuthenticationService.AuthenticateLaunchAsync() -> ICfrLaunchRouter.GetHandOverUrlAsync() -> ICfrLaunchRepository.CreateTransferAsync().
        /// Validation Details: None.
        /// Business Logic: Only when RedirectToLastApp is on and the other app has an address configured. The other app checks the person's access itself and shows its
        /// own message when there is none either; a person handed over is never handed back. A failure is logged and answers null: the person gets the refusal here.
        /// Service Interaction: Calls ICfrLaunchRepository.CreateTransferAsync().
        /// Response Details: The address of the launch page of the other app, or null.
        /// </remarks>
        /// <param name="currentApp">The app the person opened.</param>
        /// <param name="exchange">What CFR proved at the launch.</param>
        /// <returns>The address that opens the other app, or null.</returns>
        Task<string?> GetHandOverUrlAsync(EDApp currentApp, CfrLaunchExchangeResult exchange);

        /// <summary>
        /// Redeems the hand-over token the other app made.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign a person in to the second app after the first app proved them with CFR.
        /// Request Flow: IAuthenticationService.AuthenticateLaunchAsync() -> ICfrLaunchRouter.RedeemTransferAsync() -> ICfrLaunchRepository.RedeemTransferAsync().
        /// Validation Details: None.
        /// Business Logic: A token works once and for 2 minutes. A failure is logged and answers null.
        /// Service Interaction: Calls ICfrLaunchRepository.
        /// Response Details: What CFR proved at the launch, or null when the token is unknown, used or expired.
        /// </remarks>
        /// <param name="transferToken">The hand-over token.</param>
        /// <returns>What CFR proved, or null.</returns>
        Task<CfrLaunchExchangeResult?> RedeemTransferAsync(string transferToken);

        /// <summary>
        /// Records that an account signed in to an app.
        /// </summary>
        /// <remarks>
        /// Purpose: Remember the app for the next CFR launch.
        /// Request Flow: IAuthenticationService.SignInAsync() -> ICfrLaunchRouter.RecordSignInAsync() -> ICfrLaunchRepository.RecordSignInAsync().
        /// Validation Details: None.
        /// Business Logic: A failure is logged and never stops the sign-in.
        /// Service Interaction: Calls ICfrLaunchRepository.
        /// Response Details: None.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <param name="app">The app the person signed in to.</param>
        /// <returns>A task that completes when the sign-in is recorded.</returns>
        Task RecordSignInAsync(int userId, EDApp app);
    }
}
