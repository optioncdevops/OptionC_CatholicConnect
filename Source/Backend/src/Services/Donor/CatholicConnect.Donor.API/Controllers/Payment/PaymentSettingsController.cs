namespace CatholicConnect.Donor.API.Controllers.Payment
{
    /// <summary>
    /// API controller for the Payment Settings of an Admin's organisation (phase 9 contract v3, owner 2026-11-30: MattMoney registers the
    /// organisation by hand and e-mails its OrgKey; the Admin enters MattMoney's id and the key here). Signed in and re-checked as Admin on the
    /// server by DonorRoleAccessFilter; the organisation is always the token's.
    /// Service Responsibility:
    /// - IPaymentSettingsService reads and saves the settings and returns ResultArgs; the key is never returned.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Admin)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.PaymentSettings.ControllerDescription)]
    public class PaymentSettingsController(IPaymentSettingsService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the payment settings of the Admin's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payment Settings page.
        /// Request Flow: Client API GET -> PaymentSettingsController.Get() -> IPaymentSettingsService.GetSettingsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentSettingsService.GetSettingsAsync().
        /// Response Details: Standard ResultArgs holding a PaymentSettingsResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings (HasOrgKey, never the key).</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">Unknown organisation.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.Get)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.PaymentSettings.GetSummary, Description = DonorSwaggerOperationDocs.PaymentSettings.GetDescription)]
        public async Task<IActionResult> Get()
        {
            return ApiResultArgs(await service.GetSettingsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings of the Admin's organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: MattMoney's id, the OrgKey (write-only; empty keeps the stored one) and the accepted methods.
        /// Request Flow: Client API POST -> PaymentSettingsController.Save() -> IPaymentSettingsService.SaveSettingsAsync() -> MattMoney and Database.
        /// Validation Details: PaymentSettingsDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentSettingsService.SaveSettingsAsync().
        /// Response Details: Standard ResultArgs holding a PaymentOrganizationSettingsResult with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">Unknown organisation.</response>
        /// <response code="409">The MattMoney id belongs to another organisation.</response>
        /// <response code="422">MattMoney did not accept the key.</response>
        /// <response code="500">Internal server error occurred, or the MattMoney settings are incomplete.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Save)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.PaymentSettings.SaveSummary, Description = DonorSwaggerOperationDocs.PaymentSettings.SaveDescription)]
        public async Task<IActionResult> Save([FromBody] PaymentSettingsDTO input)
        {
            return ApiResultArgs(await service.SaveSettingsAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
