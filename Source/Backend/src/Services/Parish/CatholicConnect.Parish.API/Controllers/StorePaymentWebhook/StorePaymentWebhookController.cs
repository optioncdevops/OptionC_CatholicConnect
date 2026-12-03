namespace CatholicConnect.Parish.API.Controllers.StorePaymentWebhook
{
    /// <summary>
    /// The anonymous MattMoney webhook of the Virtual Store payments (POST StorePaymentWebhook/Webhook?key=).
    /// </summary>
    /// <remarks>
    /// Purpose: MattMoney tells the store the final word on a bank debit, a void, a refund, a return or a dispute.
    /// Request Flow: MattMoney -> Gateway -> StorePaymentWebhookController -> IStorePaymentWebhookService.
    /// Validation Details: No sign-in; the secret key of the URL and the Organization Key of the body are checked by the service; the body is limited to 16 KB.
    /// Business Logic: None at the controller level.
    /// Service Interaction: IStorePaymentWebhookService.
    /// Response Details: Standard ResultArgs.
    /// </remarks>
    /// <param name="service">The webhook service.</param>
    [AllowAnonymous]
    [EnableRateLimiting(PublicRateLimit.CallbackPolicyName)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StorePaymentWebhook.ControllerDescription)]
    public class StorePaymentWebhookController(IStorePaymentWebhookService service): BaseController
    {
        #region POST Methods

        /// <summary>
        /// Receives a MattMoney transaction event.
        /// </summary>
        /// <remarks>
        /// Purpose: Settle a bank debit of an online order and follow a void, a refund, a return or a dispute.
        /// Request Flow: Client API POST -> StorePaymentWebhookController.Webhook() -> IStorePaymentWebhookService.ApplyWebhookAsync() -> Database.
        /// Validation Details: The key query value is the secret of the URL.
        /// Business Logic: None at the controller level.
        /// Service Interaction: Calls IStorePaymentWebhookService.ApplyWebhookAsync().
        /// Response Details: Standard ResultArgs with status 200, or 403, 404, 422, 503.
        /// </remarks>
        /// <param name="key">The secret key of the URL.</param>
        /// <param name="body">The webhook body.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The event was applied, repeated or ignored.</response>
        /// <response code="403">The Organization Key of the body is not the parish's.</response>
        /// <response code="404">The key of the URL is wrong.</response>
        /// <response code="422">The body names no transaction reference.</response>
        /// <response code="503">The payment is not known yet, so the provider tries again.</response>
        [HttpPost]
        [RequestSizeLimit(StorePaymentLimits.WebhookBodyMaxBytes)]
        [ActionName(ApiActionName.Parish.Webhook)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentWebhook.WebhookSummary, Description = ParishSwaggerOperationDocs.StorePaymentWebhook.WebhookDescription)]
        public async Task<IActionResult> Webhook([FromQuery] string? key, [FromBody] JsonElement body)
        {
            return ApiResultArgs(await service.ApplyWebhookAsync(key, body), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
