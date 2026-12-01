namespace CatholicConnect.Donor.API.Controllers.Payment
{
    /// <summary>
    /// API controller for the donor's saved payment methods (phase 9 contract v3 section 1, as MattMoney's own Member app: several cards and bank
    /// accounts per organisation, one Primary). Signed in and re-checked as Donor on the server by DonorRoleAccessFilter; the donor is always the
    /// token's user. A card or bank number in a request is sent to MattMoney once and is never stored, logged or answered.
    /// Service Responsibility:
    /// - IPaymentMethodService lists, adds, changes the Primary one and deletes, and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.PaymentMethod.ControllerDescription)]
    public class PaymentMethodController(IPaymentMethodService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the caller's saved payment methods of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: My Payment Methods and the method picker of Make Donation.
        /// Request Flow: Client API GET -> PaymentMethodController.List() -> IPaymentMethodService.GetListAsync() -> Database.
        /// Validation Details: PaymentMethodQueryDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentMethodService.GetListAsync().
        /// Response Details: Standard ResultArgs holding the PaymentMethodResult list with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The organisation.</param>
        /// <returns>The methods.</returns>
        /// <response code="200">The methods, the Primary one first.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.List)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.PaymentMethod.ListSummary, Description = DonorSwaggerOperationDocs.PaymentMethod.ListDescription)]
        public async Task<IActionResult> List([FromQuery] PaymentMethodQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a card or bank account of the caller.
        /// </summary>
        /// <remarks>
        /// Purpose: Add on My Payment Methods.
        /// Request Flow: Client API POST -> PaymentMethodController.Add() -> IPaymentMethodService.AddAsync() -> MattMoney and Database.
        /// Validation Details: PaymentMethodAddDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentMethodService.AddAsync().
        /// Response Details: Standard ResultArgs holding a PaymentMethodSavedResult with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The card or bank account.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The caller is not a member of the organisation.</response>
        /// <response code="422">The organisation does not take the type, or MattMoney refused the account.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [EnableRateLimiting(PublicRateLimit.PaymentPolicy)]
        [ActionName(ApiActionName.Donor.Add)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.PaymentMethod.AddSummary, Description = DonorSwaggerOperationDocs.PaymentMethod.AddDescription)]
        public async Task<IActionResult> Add([FromBody] PaymentMethodAddDTO input)
        {
            return ApiResultArgs(await service.AddAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Makes one of the caller's methods the Primary one.
        /// </summary>
        /// <remarks>
        /// Purpose: The Primary radio of My Payment Methods.
        /// Request Flow: Client API POST -> PaymentMethodController.SetPrimary() -> IPaymentMethodService.SetPrimaryAsync() -> Database.
        /// Validation Details: PaymentMethodKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentMethodService.SetPrimaryAsync().
        /// Response Details: Standard ResultArgs holding a PaymentMethodSavedResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The method.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">Not one of the caller's methods.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.SetPrimary)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.PaymentMethod.SetPrimarySummary, Description = DonorSwaggerOperationDocs.PaymentMethod.SetPrimaryDescription)]
        public async Task<IActionResult> SetPrimary([FromBody] PaymentMethodKeyDTO input)
        {
            return ApiResultArgs(await service.SetPrimaryAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one of the caller's methods (never the Primary one).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete of My Payment Methods.
        /// Request Flow: Client API DELETE -> PaymentMethodController.Delete() -> IPaymentMethodService.DeleteAsync() -> Database.
        /// Validation Details: PaymentMethodKeyDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentMethodService.DeleteAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The method.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">Not one of the caller's methods.</response>
        /// <response code="422">The Primary method cannot be deleted.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Donor.Delete)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.PaymentMethod.DeleteSummary, Description = DonorSwaggerOperationDocs.PaymentMethod.DeleteDescription)]
        public async Task<IActionResult> Delete([FromQuery] PaymentMethodKeyDTO input)
        {
            return ApiResultArgs(await service.DeleteAsync(input), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
