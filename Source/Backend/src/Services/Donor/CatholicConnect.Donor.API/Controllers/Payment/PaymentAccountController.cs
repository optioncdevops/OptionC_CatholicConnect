namespace CatholicConnect.Donor.API.Controllers.Payment
{
    /// <summary>
    /// API controller for the MattMoney accounts (phase 9, contract 1, 2 and 6; legacy add-mmaccount-info, the anonymous MVC return pages
    /// /donation and addtowishlist, and MMUpdateOrgDetails at the SuperAdmin organisation save): the donor's saved-account page, the signed
    /// return from the MattMoney page, and the registration of an organisation. Signed in on every action; the role is re-checked on the server
    /// by DonorRoleAccessFilter (Donor for the account and the return, SuperAdmin for the registration). The payer and the registering user are
    /// always the token's user.
    /// Service Responsibility:
    /// - IPaymentAccountService opens the page, records the return, registers the organisation and returns ResultArgs.
    /// </summary>
    [Authorize]
    [DonorRoleAccess(DonorRole.Donor)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.PaymentAccount.ControllerDescription)]
    public class PaymentAccountController(IPaymentAccountService service): BaseController
    {
        #region POST Methods

        /// <summary>
        /// Opens the MattMoney page to add or change the caller's saved account.
        /// </summary>
        /// <remarks>
        /// Purpose: Account set-up before Wishlist Pay and the automatic instalments.
        /// Request Flow: Client API POST -> PaymentAccountController.StartSetup() -> IPaymentAccountService.StartSetupAsync() -> MattMoney.
        /// Validation Details: PaymentAccountSetupDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentAccountService.StartSetupAsync().
        /// Response Details: Standard ResultArgs holding a PaymentAccountSetupResult with status 200, or 400, 401, 403, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation.</param>
        /// <returns>The page to open.</returns>
        /// <response code="200">The page (RedirectUrl), or none needed.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="422">The organisation cannot take payments or the caller is not its member.</response>
        /// <response code="500">Internal server error occurred, or MattMoney is not available.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.StartSetup)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.PaymentAccount.StartSetupSummary, Description = DonorSwaggerOperationDocs.PaymentAccount.StartSetupDescription)]
        public async Task<IActionResult> StartSetup([FromBody] PaymentAccountSetupDTO input)
        {
            return ApiResultArgs(await service.StartSetupAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Records a signed return from the MattMoney page.
        /// </summary>
        /// <remarks>
        /// Purpose: The return page of the donor app posts the query MattMoney redirected the browser with, unchanged.
        /// Request Flow: Client API POST -> PaymentAccountController.Return() -> IPaymentAccountService.ReturnAsync() -> Database.
        /// Validation Details: PaymentReturnDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentAccountService.ReturnAsync().
        /// Response Details: Standard ResultArgs holding a PaymentReturnResult with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The signed query.</param>
        /// <returns>The donation's status and whether the account is stored.</returns>
        /// <response code="200">Recorded.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not a Donor.</response>
        /// <response code="404">The donation is not the caller's.</response>
        /// <response code="422">The signature is invalid or expired, the payment was not completed, or the donation cannot take the reference.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.Return)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.PaymentAccount.ReturnSummary, Description = DonorSwaggerOperationDocs.PaymentAccount.ReturnDescription)]
        public async Task<IActionResult> Return([FromBody] PaymentReturnDTO input)
        {
            return ApiResultArgs(await service.ReturnAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Registers an organisation with MattMoney (SuperAdmin).
        /// </summary>
        /// <remarks>
        /// Purpose: Contract 6, MMUpdateOrgDetails.
        /// Request Flow: Client API POST -> PaymentAccountController.RegisterOrganization() -> IPaymentAccountService.RegisterOrganizationAsync() -> MattMoney and Database.
        /// Validation Details: PaymentOrganizationRegisterDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPaymentAccountService.RegisterOrganizationAsync().
        /// Response Details: Standard ResultArgs holding a PaymentRegistrationSavedResult with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The organisation.</param>
        /// <returns>The organisation and MattMoney's id.</returns>
        /// <response code="201">Registered.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="401">No valid token.</response>
        /// <response code="403">The caller is not the SuperAdmin.</response>
        /// <response code="404">Unknown organisation.</response>
        /// <response code="409">Already registered, or MattMoney's id belongs to another organisation.</response>
        /// <response code="422">An OptionC school, or MattMoney refused.</response>
        /// <response code="500">Internal server error occurred, or MattMoney is not available.</response>
        [HttpPost]
        [DonorRoleAccess(DonorRole.SuperAdmin)]
        [ActionName(ApiActionName.Donor.RegisterOrganization)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.PaymentAccount.RegisterOrganizationSummary, Description = DonorSwaggerOperationDocs.PaymentAccount.RegisterOrganizationDescription)]
        public async Task<IActionResult> RegisterOrganization([FromBody] PaymentOrganizationRegisterDTO input)
        {
            return ApiResultArgs(await service.RegisterOrganizationAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
