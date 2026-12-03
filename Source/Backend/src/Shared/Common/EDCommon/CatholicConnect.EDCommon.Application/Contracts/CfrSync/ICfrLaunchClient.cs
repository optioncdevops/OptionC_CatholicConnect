namespace CatholicConnect.EDCommon.Application.Contracts.CfrSync
{
    /// <summary>
    /// Client of the CFR app hub launch shared by the Event and Donor microservices.
    /// Service Responsibility:
    /// - Exchanges the one-time code of a CFR launch for the e-mail CFR proved and the values the App Switcher widget needs.
    /// </summary>
    public interface ICfrLaunchClient
    {
        /// <summary>
        /// Exchanges the one-time launch code with CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: Prove who opened the app from the CFR app hub, so the sign-in never trusts an e-mail sent by the browser.
        /// Request Flow: IAuthenticationService.AuthenticateLaunchAsync() -> ICfrLaunchClient.ExchangeCodeAsync() -> CFR.
        /// Validation Details: Throws InvalidOperationException when CFR is not configured or its sign-in fails.
        /// Business Logic: Signs in with the client of the app's own CFR product (Event or Donor) and posts the code; an unknown, used or expired code is refused by CFR.
        /// Service Interaction: None.
        /// Response Details: The exchange answer, or null when CFR refused the code or sent no usable answer.
        /// </remarks>
        /// <param name="app">The app that received the launch; its product's client exchanges the code.</param>
        /// <param name="code">The one-time code CFR put in the launch URL.</param>
        /// <returns>The exchange answer, or null.</returns>
        Task<CfrLaunchExchangeResult?> ExchangeCodeAsync(EDApp app, string code);
    }
}
