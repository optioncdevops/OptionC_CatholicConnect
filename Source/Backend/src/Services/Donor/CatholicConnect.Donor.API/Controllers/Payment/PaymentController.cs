namespace CatholicConnect.Donor.API.Controllers.Payment
{
    /// <summary>
    /// API controller for the callbacks of the payment provider (D-A.3, D-A.4; legacy api/UpdatePaymentStatus and paymentstatusupdate were
    /// anonymous, unsigned and took any status). Anonymous on purpose, because the provider has no account, but every action carries
    /// PaymentSignatureAttribute: PaymentSignatureFilter refuses a call whose X-Payment-Signature header is not the HMAC-SHA256 of its body with
    /// 401 before the body is bound. A status only moves forward and is applied once per provider reference and status.
    /// Service Responsibility:
    /// - IPaymentService records and applies the callback and returns ResultArgs.
    /// </summary>
    [AllowAnonymous]
    [PaymentSignature]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Payment.ControllerDescription)]
    public class PaymentController(IPaymentService service): BaseController
    {
        #region POST Methods

        /// <summary>
        /// Records a signed payment callback and applies it once.
        /// </summary>
        /// <remarks>
        /// Purpose: The provider's settlement and status changes of a donation.
        /// Request Flow: Provider POST -> PaymentSignatureFilter -> PaymentController.Callback() -> IPaymentService.RecordCallbackAsync() -> Database.
        /// Validation Details: The signature is checked first (401); then PaymentCallbackDTOValidator (400).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentService.RecordCallbackAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The provider reference, the new status and the reason of a rejection.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Applied, or already received (nothing changed).</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">The signature is missing or invalid.</response>
        /// <response code="404">No donation has the reference.</response>
        /// <response code="422">The status is not a forward transition of the donation's status.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Callback)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Payment.CallbackSummary, Description = DonorSwaggerOperationDocs.Payment.CallbackDescription)]
        public async Task<IActionResult> Callback([FromBody] PaymentCallbackDTO input)
        {
            return ApiResultArgs(await service.RecordCallbackAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Applies a signed MattMoney settings push of an organisation (contract 6).
        /// </summary>
        /// <remarks>
        /// Purpose: MattMoney tells whether a registered organisation is active and which methods it takes (legacy anonymous api/MattMoneySettings).
        /// Request Flow: MattMoney POST -> PaymentSignatureFilter -> PaymentController.OrganizationSettings() -> IPaymentService.ApplyOrganizationSettingsAsync() -> Database.
        /// Validation Details: The signature is checked first (401); then PaymentOrganizationSettingsDTOValidator (400).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentService.ApplyOrganizationSettingsAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 404, 500.
        /// </remarks>
        /// <param name="input">The organisation, MattMoney's id and the flags.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Applied.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">The signature is missing or invalid.</response>
        /// <response code="404">The organisation is not registered with this MattMoney id.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.OrganizationSettings)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Payment.OrganizationSettingsSummary, Description = DonorSwaggerOperationDocs.Payment.OrganizationSettingsDescription)]
        public async Task<IActionResult> OrganizationSettings([FromBody] PaymentOrganizationSettingsDTO input)
        {
            return ApiResultArgs(await service.ApplyOrganizationSettingsAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
