namespace CatholicConnect.DPCommon.Application.Contracts.CfrLaunch
{
    /// <summary>
    /// Client of the CFR Arc Alerts alert-preference endpoints (CFR.DataSync ArcAlerts/GetAccess and ArcAlerts/SaveAlertPreferences).
    /// Service Responsibility:
    /// - Asks CFR whether a parish holds Arc Alerts, and passes a person's SMS and Email choices on to Arc Alerts through CFR. CFR writes Arc Alerts only for a parish that holds it.
    /// </summary>
    public interface ICfrArcAlertsClient
    {
        /// <summary>
        /// Asks CFR whether the parish holds Arc Alerts.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Arc Alerts note on the Alerts tab only to a parish that has the product.
        /// Request Flow: ICommunicationCenterService.GetPreferencesAsync() -> ICfrArcAlertsClient.GetAccessAsync() -> CFR.
        /// Validation Details: Throws InvalidOperationException when CFR is not configured or its sign-in fails.
        /// Business Logic: Signs in with the client credentials of this API (the CfrSync section).
        /// Service Interaction: None.
        /// Response Details: The call result; Succeeded is false when CFR refused or sent no usable answer.
        /// </remarks>
        /// <param name="productParishId">The parish, as synced to CFR.</param>
        /// <returns>The call result.</returns>
        Task<CfrArcAlertsCallResult> GetAccessAsync(int productParishId);

        /// <summary>
        /// Passes a person's SMS and Email choices on to Arc Alerts through CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep the person's Arc Alerts Text and Email alerts in step with the SMS and Email switches of the Alerts tab.
        /// Request Flow: ICommunicationCenterService.SavePreferencesAsync() -> ICfrArcAlertsClient.SavePreferencesAsync() -> CFR -> Arc Alerts.
        /// Validation Details: Throws InvalidOperationException when CFR is not configured or its sign-in fails.
        /// Business Logic: CFR refuses (422) a parish without Arc Alerts and writes nothing.
        /// Service Interaction: None.
        /// Response Details: The call result with CFR's message.
        /// </remarks>
        /// <param name="input">The parish, the person and the choices.</param>
        /// <returns>The call result.</returns>
        Task<CfrArcAlertsCallResult> SavePreferencesAsync(CfrArcAlertsPreferencesDTO input);

        /// <summary>
        /// Passes a person's new mobile number and / or sign-in e-mail on to Arc Alerts through CFR.
        /// </summary>
        /// <remarks>
        /// Purpose: Keep the person's Arc Alerts phone and e-mail in step when they change them in the Parish portal.
        /// Request Flow: IProfileService.UpdateMobileAsync() / ChangeEmailAsync() -> ICfrArcAlertsClient.SaveContactAsync() -> CFR -> Arc Alerts.
        /// Validation Details: Throws InvalidOperationException when CFR is not configured or its sign-in fails.
        /// Business Logic: CFR refuses (422, HasArcAlerts false) a parish without Arc Alerts and writes nothing.
        /// Service Interaction: None.
        /// Response Details: The call result with CFR's message.
        /// </remarks>
        /// <param name="input">The parish, the person and the new values.</param>
        /// <returns>The call result.</returns>
        Task<CfrArcAlertsCallResult> SaveContactAsync(CfrArcAlertsContactDTO input);
    }
}
