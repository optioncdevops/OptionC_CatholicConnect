namespace CatholicConnect.EDCommon.Application.Services.CfrSync
{
    /// <summary>
    /// Implementation of ICfrLaunchRouter shared by the Event and Donor microservices.
    /// Service Responsibility:
    /// - Reads and records the app a person signed in to last (dbo.usp_UserLastApp_Manage) and hands a person over to the other app through a short-lived, single-use
    ///   transfer (dbo.usp_CfrLaunchTransfer_Manage); every failure is logged and leaves the person in the app they opened.
    /// </summary>
    public sealed class CfrLaunchRouter(ICfrLaunchRepository repository, IOptions<CfrLaunchSetting> options, ILogger<CfrLaunchRouter> logger): ICfrLaunchRouter
    {
        /// <summary>
        /// Gives the address that opens the other app for this person when they signed in to that one last; otherwise records the current app and answers null.
        /// </summary>
        /// <remarks>
        /// Purpose: Send a person who opened Event from CFR to Donor (or the other way round) when that is where they were last.
        /// Request Flow: AuthenticationService.AuthenticateLaunchAsync() -> CfrLaunchRouter.GetRedirectUrlAsync() -> ICfrLaunchRepository.
        /// Validation Details: None.
        /// Business Logic: Only when RedirectToLastApp is on, the other app has an address configured and the last app recorded is the other one is a hand-over stored and
        /// the address of the other app's launch page answered; otherwise, or when anything fails, the current app is recorded (when possible) and null is answered.
        /// Service Interaction: Calls ICfrLaunchRepository.GetLastAppAsync(), CreateTransferAsync() and RecordSignInAsync().
        /// Response Details: The address that opens the other app, or null.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <param name="currentApp">The app the person opened.</param>
        /// <param name="exchange">What CFR proved at the launch.</param>
        /// <returns>The address that opens the other app, or null.</returns>
        public async Task<string?> GetRedirectUrlAsync(int userId, EDApp currentApp, CfrLaunchExchangeResult exchange)
        {
            ArgumentNullException.ThrowIfNull(exchange);
            string? url = null;
            try
            {
                var setting = options.Value;
                var otherApp = currentApp == EDApp.Event ? EDApp.Donor : EDApp.Event;
                if (setting.RedirectToLastApp && await repository.GetLastAppAsync(userId) == (int)otherApp)
                {
                    url = await GetHandOverUrlAsync(currentApp, exchange);
                }

                if (url is null)
                {
                    await repository.RecordSignInAsync(userId, (int)currentApp);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.LaunchRoutingFailed, userId);
            }

            return url;
        }

        /// <summary>
        /// Gives the address that opens the other app for this person, whatever app they used last. For a person who has no access in the app they opened.
        /// </summary>
        /// <remarks>
        /// Purpose: CFR has one launch URL for both apps, so a person who has access only to the other app must not be refused here: hand them over to it.
        /// Request Flow: AuthenticationService.AuthenticateLaunchAsync() -> CfrLaunchRouter.GetHandOverUrlAsync() -> ICfrLaunchRepository.CreateTransferAsync().
        /// Validation Details: None.
        /// Business Logic: Only when RedirectToLastApp is on and the other app has an address configured is a hand-over stored and the address of the other app's launch page
        /// answered. A failure is logged and answers null.
        /// Service Interaction: Calls ICfrLaunchRepository.CreateTransferAsync().
        /// Response Details: The address of the launch page of the other app, or null.
        /// </remarks>
        /// <param name="currentApp">The app the person opened.</param>
        /// <param name="exchange">What CFR proved at the launch.</param>
        /// <returns>The address that opens the other app, or null.</returns>
        public async Task<string?> GetHandOverUrlAsync(EDApp currentApp, CfrLaunchExchangeResult exchange)
        {
            ArgumentNullException.ThrowIfNull(exchange);
            string? url = null;
            try
            {
                var setting = options.Value;
                string otherUrl = currentApp == EDApp.Event ? setting.DonorAppUrl : setting.EventAppUrl;
                if (setting.RedirectToLastApp && otherUrl.Length > 0)
                {
                    string transfer = await repository.CreateTransferAsync(exchange);
                    if (transfer.Length > 0)
                    {
                        url = otherUrl + CfrSyncConstants.LaunchPagePath + "?" + CfrSyncConstants.TransferQueryName + "=" + Uri.EscapeDataString(transfer);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.LaunchHandOverFailed);
            }

            return url;
        }

        /// <summary>
        /// Redeems the hand-over token the other app made.
        /// </summary>
        /// <remarks>
        /// Purpose: Sign a person in to the second app after the first app proved them with CFR.
        /// Request Flow: AuthenticationService.AuthenticateLaunchAsync() -> CfrLaunchRouter.RedeemTransferAsync() -> ICfrLaunchRepository.RedeemTransferAsync().
        /// Validation Details: None.
        /// Business Logic: A token works once and for 2 minutes. A failure is logged and answers null.
        /// Service Interaction: Calls ICfrLaunchRepository.RedeemTransferAsync().
        /// Response Details: What CFR proved at the launch, or null when the token is unknown, used or expired.
        /// </remarks>
        /// <param name="transferToken">The hand-over token.</param>
        /// <returns>What CFR proved, or null.</returns>
        public async Task<CfrLaunchExchangeResult?> RedeemTransferAsync(string transferToken)
        {
            try
            {
                return await repository.RedeemTransferAsync(transferToken);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.RedeemTransferFailed);
                return null;
            }
        }

        /// <summary>
        /// Records that an account signed in to an app.
        /// </summary>
        /// <remarks>
        /// Purpose: Remember the app for the next CFR launch.
        /// Request Flow: AuthenticationService.SignInAsync() -> CfrLaunchRouter.RecordSignInAsync() -> ICfrLaunchRepository.RecordSignInAsync().
        /// Validation Details: None.
        /// Business Logic: A failure is logged and never stops the sign-in.
        /// Service Interaction: Calls ICfrLaunchRepository.RecordSignInAsync().
        /// Response Details: None.
        /// </remarks>
        /// <param name="userId">The account.</param>
        /// <param name="app">The app the person signed in to.</param>
        /// <returns>A task that completes when the sign-in is recorded.</returns>
        public async Task RecordSignInAsync(int userId, EDApp app)
        {
            try
            {
                await repository.RecordSignInAsync(userId, (int)app);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, EDCommonLogMessages.RecordLastAppFailed, userId);
            }
        }
    }
}
