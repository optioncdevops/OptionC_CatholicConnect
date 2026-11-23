namespace CatholicConnect.Donor.API.Controllers.Registration
{
    /// <summary>
    /// API controller for the public sign-up of donors in the Donor microservice. Every action is anonymous on purpose: the visitor has no
    /// account yet. The role of a sign-up is always Donor and never comes from the request.
    /// Service Responsibility:
    /// - IRegistrationService lists the organisations open for sign-up, checks an e-mail and signs up, and returns ResultArgs.
    /// </summary>
    [AllowAnonymous]
    [EnableRateLimiting(PublicRateLimit.CredentialsPolicy)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Donor)]
    [SwaggerTag(DonorSwaggerOperationDocs.Registration.ControllerDescription)]
    public class RegistrationController(IRegistrationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the organisations open for public sign-up.
        /// </summary>
        /// <remarks>
        /// Purpose: The organisation list of the sign-up form.
        /// Request Flow: Client API GET -> RegistrationController.GetOrganizations() -> IRegistrationService.GetOrganizationsAsync() -> Database.
        /// Validation Details: None.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.GetOrganizationsAsync().
        /// Response Details: Standard ResultArgs holding the organisations with status 200 or 500.
        /// </remarks>
        /// <returns>The organisations.</returns>
        /// <response code="200">The organisations.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Donor.GetOrganizations)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Registration.GetOrganizationsSummary, Description = DonorSwaggerOperationDocs.Registration.GetOrganizationsDescription)]
        public async Task<IActionResult> GetOrganizations()
        {
            return ApiResultArgs(await service.GetOrganizationsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Tells whether an e-mail is new, an existing account or already a member of the organisation. A POST, so the e-mail stays out of the URL.
        /// </summary>
        /// <remarks>
        /// Purpose: The e-mail step of the sign-up form.
        /// Request Flow: Client API POST -> RegistrationController.CheckEmail() -> IRegistrationService.CheckEmailAsync() -> Database.
        /// Validation Details: CheckEmailDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.CheckEmailAsync().
        /// Response Details: Standard ResultArgs holding an EmailCheckResult with status 200, or 400, 500.
        /// </remarks>
        /// <param name="input">The organisation and the e-mail.</param>
        /// <returns>The status of the e-mail.</returns>
        /// <response code="200">The status.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.CheckEmail)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Registration.CheckEmailSummary, Description = DonorSwaggerOperationDocs.Registration.CheckEmailDescription)]
        public async Task<IActionResult> CheckEmail([FromBody] CheckEmailDTO input)
        {
            return ApiResultArgs(await service.CheckEmailAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Signs a donor up to an organisation.
        /// </summary>
        /// <remarks>
        /// Purpose: The sign-up form.
        /// Request Flow: Client API POST -> RegistrationController.SignUp() -> IRegistrationService.SignUpAsync() -> Database.
        /// Validation Details: SignUpDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IRegistrationService.SignUpAsync().
        /// Response Details: Standard ResultArgs with status 201 or 200, or 400, 403, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The sign-up form.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">A new donor account was created.</response>
        /// <response code="200">An existing account joined the organisation.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">The account is deleted, or its membership in the organisation was removed.</response>
        /// <response code="409">The account is already a member of the organisation.</response>
        /// <response code="422">The existing account's password is wrong, or the organisation is not open for sign-up.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Donor.SignUp)]
        [SwaggerOperation(Summary = DonorSwaggerOperationDocs.Registration.SignUpSummary, Description = DonorSwaggerOperationDocs.Registration.SignUpDescription)]
        public async Task<IActionResult> SignUp([FromBody] SignUpDTO input)
        {
            return ApiResultArgs(await service.SignUpAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
