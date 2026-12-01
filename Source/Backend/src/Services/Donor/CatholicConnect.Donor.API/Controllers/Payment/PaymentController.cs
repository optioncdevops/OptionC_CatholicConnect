namespace CatholicConnect.Donor.API.Controllers.Payment
{
    /// <summary>
    /// API controller for the payments after the sale (phase 9 contract v3 sections 3 and 4): the void and the full refund of a Donor Admin, and
    /// MattMoney's webhook. Void and Refund are signed in and re-checked as Admin on the server by DonorRoleAccessFilter; the donation must be of
    /// the Admin's organisation (UserContextData). Webhook is anonymous on purpose (MattMoney has no account and does not sign its webhooks): it is
    /// accepted only with the secret key PaymentGateway:WebhookPathKey in the query string (never in the path, which every log event records) and only when its Custom1 is the organisation's OrgKey (PaymentService).
    /// Service Responsibility:
    /// - IPaymentService voids, refunds and applies the webhook updates and returns ResultArgs.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Payment.ControllerDescription)]
    public class PaymentController(IPaymentService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Tells whether a donation of the Admin's organisation can be voided or refunded.
        /// </summary>
        /// <remarks>
        /// Purpose: The Void / Refund action of the Admin donation history.
        /// Request Flow: Client API GET -> PaymentController.GetReversal() -> IPaymentService.GetReversalAsync() -> Database.
        /// Validation Details: PaymentReversalKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentService.GetReversalAsync().
        /// Response Details: Standard ResultArgs holding a PaymentReversalStateResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The donation.</param>
        /// <returns>The state.</returns>
        /// <response code="200">The state (CanVoid, CanRefund).</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">Not a donation of the organisation paid through a saved method.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.GetReversal)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Payment.GetReversalSummary, Description = DonorSwaggerOperationDocs.Payment.GetReversalDescription)]
        public async Task<IActionResult> GetReversal([FromQuery] PaymentReversalKeyDTO input)
        {
            return ApiResultArgs(await service.GetReversalAsync(input), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Voids a payment of the Admin's organisation before it settles (full amount).
        /// </summary>
        /// <remarks>
        /// Purpose: Void on the Admin donation list.
        /// Request Flow: Client API POST -> PaymentController.Void() -> IPaymentService.ReverseAsync() -> MattMoney and Database.
        /// Validation Details: PaymentReversalKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentService.ReverseAsync() with PaymentLimits.ReversalVoid.
        /// Response Details: Standard ResultArgs holding a PaymentReversalResult with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Voided.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">Not a donation of the organisation paid through a saved method.</response>
        /// <response code="409">Already voided or refunded.</response>
        /// <response code="422">The status does not allow a void, or MattMoney refused.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.Void)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Payment.VoidSummary, Description = DonorSwaggerOperationDocs.Payment.VoidDescription)]
        public async Task<IActionResult> Void([FromBody] PaymentReversalKeyDTO input)
        {
            return ApiResultArgs(await service.ReverseAsync(input, PaymentLimits.ReversalVoid), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Refunds a settled payment of the Admin's organisation in full.
        /// </summary>
        /// <remarks>
        /// Purpose: Refund on the Admin donation list (full amount only, owner 2026-11-30).
        /// Request Flow: Client API POST -> PaymentController.Refund() -> IPaymentService.ReverseAsync() -> MattMoney and Database.
        /// Validation Details: PaymentReversalKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentService.ReverseAsync() with PaymentLimits.ReversalRefund.
        /// Response Details: Standard ResultArgs holding a PaymentReversalResult with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The donation.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Refunded.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not an Admin.</response>
        /// <response code="404">Not a donation of the organisation paid through a saved method.</response>
        /// <response code="409">Already voided or refunded.</response>
        /// <response code="422">The status does not allow a refund, or MattMoney refused.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.Admin)]
        [ActionName(ApiActionName.Donor.Refund)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Payment.RefundSummary, Description = DonorSwaggerOperationDocs.Payment.RefundDescription)]
        public async Task<IActionResult> Refund([FromBody] PaymentReversalKeyDTO input)
        {
            return ApiResultArgs(await service.ReverseAsync(input, PaymentLimits.ReversalRefund), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Receives a MattMoney status update on the secret webhook path.
        /// </summary>
        /// <remarks>
        /// Purpose: Settlement, returns, reversals, disputes, voids and refunds of Donor's payments (contract v3 section 4).
        /// Request Flow: MattMoney POST /api/v1/Payment/Webhook?key={key} -> PaymentController.Webhook() -> IPaymentService.ApplyWebhookAsync() -> Database.
        /// Validation Details: Anonymous (MattMoney has no account); the body is read as raw JSON (Payroc's field names, numbers as numbers or
        /// strings) and at most PaymentLimits.WebhookBodyMaxBytes; the path key and the OrgKey are checked by the service.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentService.ApplyWebhookAsync().
        /// Response Details: Standard ResultArgs with status 200 (stored), 404 (wrong path), 403 (wrong key), 422 (no reference) or 503 (send again).
        /// </remarks>
        /// <param name="key">The secret key of the webhook URL, sent in the query string (never in the path, which every log event records).</param>
        /// <param name="body">The update.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Stored (applied, repeated or ignored).</response>
        /// <response code="403">The update does not carry the organisation's key.</response>
        /// <response code="404">Wrong webhook path.</response>
        /// <response code="422">The update has no transaction reference.</response>
        /// <response code="503">The payment is not known yet or the update could not be stored: MattMoney sends it again.</response>
        [HttpPost]
        [AllowAnonymous]
        [RequestSizeLimit(PaymentLimits.WebhookBodyMaxBytes)]
        [ActionName(ApiActionName.Donor.Webhook)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Payment.WebhookSummary, Description = DonorSwaggerOperationDocs.Payment.WebhookDescription)]
        public async Task<IActionResult> Webhook([FromQuery] string? key, [FromBody] JsonElement body)
        {
            return ApiResultArgs(await service.ApplyWebhookAsync(key, body), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
