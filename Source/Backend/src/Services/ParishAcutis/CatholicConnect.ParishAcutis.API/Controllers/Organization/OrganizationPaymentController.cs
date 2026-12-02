namespace CatholicConnect.ParishAcutis.API.Controllers.Organization
{
    /// <summary>
    /// API controller of the MattMoney payment settings of a Donor and Event organisation (the Payment Settings tab of Edit Organization; owner decision 2026-12-01: moved from
    /// Donor's Admin Payment Settings page so every product reads one set-up). The organisation is the one chosen on the screen and is sent in the request; the right is
    /// feature 14 (Organizations), checked on the server by FeatureAccessFilter (Read for the read, Read/Write for the save). The keys are write-only.
    /// Service Responsibility:
    /// - IOrganizationPaymentService checks a new Organization Key with MattMoney, stores the settings in optionccom_ed and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishAcutisFeature.Organizations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.OrganizationPayment.ControllerDescription)]
    public class OrganizationPaymentController(IOrganizationPaymentService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the payment settings of an organisation (never a key).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings tab.
        /// Request Flow: Client API GET -> OrganizationPaymentController.GetOrganizationPayment() -> IOrganizationPaymentService.GetOrganizationPaymentAsync() -> Database (optionccom_ed).
        /// Validation Details: The service refuses an id that is not positive; FeatureAccessFilter needs Read on feature 14.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationPaymentService.GetOrganizationPaymentAsync().
        /// Response Details: Standard ResultArgs holding an OrganizationPaymentResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="organizationId">The organisation identifier.</param>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="400">The id is not positive.</response>
        /// <response code="401">No signed-in user.</response>
        /// <response code="403">The role has no right on Organizations.</response>
        /// <response code="404">The organisation does not exist.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.ParishAcutis.GetOrganizationPayment)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.OrganizationPayment.GetOrganizationPaymentSummary, Description = ParishAcutisSwaggerOperationDocs.OrganizationPayment.GetOrganizationPaymentDescription)]
        public async Task<IActionResult> GetOrganizationPayment([FromQuery] int organizationId)
        {
            return ApiResultArgs(await service.GetOrganizationPaymentAsync(organizationId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings of an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save of the Payment Settings tab.
        /// Request Flow: Client API POST -> OrganizationPaymentController.SaveOrganizationPayment() -> IOrganizationPaymentService.SaveOrganizationPaymentAsync() -> MattMoney and Database (optionccom_ed).
        /// Validation Details: OrganizationPaymentDTOValidator runs before the action; FeatureAccessFilter needs Read/Write on feature 14.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IOrganizationPaymentService.SaveOrganizationPaymentAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 401, 403, 404, 409, 422, 500, 503.
        /// </remarks>
        /// <param name="input">The organisation and its settings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Saved; the body says whether the organisation can now take payments.</response>
        /// <response code="400">A field is invalid.</response>
        /// <response code="401">No signed-in user.</response>
        /// <response code="403">The role cannot change Organizations.</response>
        /// <response code="404">The organisation does not exist.</response>
        /// <response code="409">The MattMoney organisation id belongs to another organisation.</response>
        /// <response code="422">MattMoney did not accept the Organization Key.</response>
        /// <response code="500">The MattMoney settings of the API are incomplete, or an internal server error occurred.</response>
        /// <response code="503">MattMoney could not be reached.</response>
        [HttpPost]
        [ActionName(ApiActionName.ParishAcutis.SaveOrganizationPayment)]
        [SwaggerOperation(Summary = ParishAcutisSwaggerOperationDocs.OrganizationPayment.SaveOrganizationPaymentSummary, Description = ParishAcutisSwaggerOperationDocs.OrganizationPayment.SaveOrganizationPaymentDescription)]
        public async Task<IActionResult> SaveOrganizationPayment([FromBody] OrganizationPaymentDTO input)
        {
            return ApiResultArgs(await service.SaveOrganizationPaymentAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
