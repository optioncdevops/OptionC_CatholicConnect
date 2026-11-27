namespace CatholicConnect.Parish.API.Controllers.StorePaymentCallback
{
    /// <summary>
    /// API controller for the callback of the online payment provider of the Virtual Store of the Parish microservice. It has no sign-in (the provider has no token), so it carries an
    /// explicit AllowAnonymous and the StorePaymentSignature attribute: the signature of the raw body in the X-Payment-Signature header is checked before the body is bound, and the
    /// calls are rate limited per client address. An event is applied once (a repeat is answered as already received) and the amount stored with the payment decides, never the body.
    /// Service Responsibility:
    /// - IStorePaymentCallbackService applies the verified event, maps the outcome and returns ResultArgs.
    /// </summary>
    [AllowAnonymous]
    [StorePaymentSignature]
    [EnableRateLimiting(PublicRateLimit.CallbackPolicyName)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StorePaymentCallback.ControllerDescription)]
    public class StorePaymentCallbackController(IStorePaymentCallbackService service): BaseController
    {
        #region POST Methods

        /// <summary>
        /// Receives a signed payment event of the provider.
        /// </summary>
        /// <remarks>
        /// Purpose: The authoritative confirmation of an online payment.
        /// Request Flow: Provider API POST -> StorePaymentSignatureFilter -> StorePaymentCallbackController.Callback() -> IStorePaymentCallbackService.ApplyCallbackAsync() -> Database.
        /// Validation Details: The signature (HMAC-SHA256 of the raw body, header X-Payment-Signature) is checked before the body is bound; StorePaymentCallbackDTOValidator runs before the action.
        /// Business Logic: None at the controller level; the event is applied once by reference, status and body hash, the amount is checked against the stored amount, and a double or late payment creates a refund.
        /// Service Interaction: Calls IStorePaymentCallbackService.ApplyCallbackAsync().
        /// Response Details: Standard ResultArgs with status 200 (applied, already received or ignored), or 400, 401, 404 (unknown payment), 409, 415, 422, 429, 500 (the provider tries again).
        /// </remarks>
        /// <param name="input">The callback body.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Applied, already received or ignored.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="401">The signature is missing or wrong.</response>
        /// <response code="404">The payment is unknown.</response>
        /// <response code="409">The reference belongs to another payment.</response>
        /// <response code="415">The request is not JSON.</response>
        /// <response code="422">The amount is not the stored amount.</response>
        /// <response code="429">Too many requests from the address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.Callback)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentCallback.CallbackSummary, Description = ParishSwaggerOperationDocs.StorePaymentCallback.CallbackDescription)]
        public async Task<IActionResult> Callback([FromBody] StorePaymentCallbackDTO input)
        {
            return ApiResultArgs(await service.ApplyCallbackAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
