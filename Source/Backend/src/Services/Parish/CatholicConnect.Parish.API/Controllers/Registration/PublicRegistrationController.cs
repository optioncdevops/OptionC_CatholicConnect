namespace CatholicConnect.Parish.API.Controllers.Registration
{
    /// <summary>
    /// API controller for the public online registration of a parish (no sign-in): the page of a registration key and the family and member submissions.
    /// Service Responsibility:
    /// - IPublicRegistrationService applies the business rules and returns ResultArgs; the parish is the registration key's (a random key per parish, decision P36),
    ///   nothing saved is ever answered, and every action is rate limited per client address (P37). The legacy endpoints were anonymous too, but read and changed
    ///   drafts by sequential ids and exposed the pastor's e-mail and mobile.
    /// </summary>
    [AllowAnonymous]
    [EnableRateLimiting(PublicRateLimit.PolicyName)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.PublicRegistration.ControllerDescription)]
    public class PublicRegistrationController(IPublicRegistrationService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the public registration page of a registration key.
        /// </summary>
        /// <remarks>
        /// Purpose: The landing of the registration link (/register?key=).
        /// Request Flow: Client API GET -> PublicRegistrationController.GetRegistrationForm() -> IPublicRegistrationService.GetFormAsync() -> Database.
        /// Validation Details: None at the controller level; an empty or unknown key is not found.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicRegistrationService.GetFormAsync().
        /// Response Details: Standard ResultArgs holding RegistrationFormResult with status 200, or 404, 429, 500.
        /// </remarks>
        /// <param name="key">The registration key of the parish.</param>
        /// <returns>The parish card and the lists of the forms.</returns>
        /// <response code="200">The page.</response>
        /// <response code="404">The key is not valid.</response>
        /// <response code="429">Too many requests from the address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetRegistrationForm)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PublicRegistration.GetRegistrationFormSummary, Description = ParishSwaggerOperationDocs.PublicRegistration.GetRegistrationFormDescription)]
        public async Task<IActionResult> GetRegistrationForm([FromQuery] Guid key)
        {
            return ApiResultArgs(await service.GetFormAsync(key), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a family with its members to the parish of the registration key.
        /// </summary>
        /// <remarks>
        /// Purpose: The family form of the public registration page.
        /// Request Flow: Client API POST -> PublicRegistrationController.RegisterFamily() -> IPublicRegistrationService.SubmitFamilyAsync() -> Database.
        /// Validation Details: PublicFamilyRegistrationDTOValidator runs before the action.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicRegistrationService.SubmitFamilyAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 404, 409, 422, 429, 500.
        /// </remarks>
        /// <param name="input">The key, the family and its people.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The registration was sent.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="404">The key is not valid.</response>
        /// <response code="409">Registration is closed, or the e-mail is already used.</response>
        /// <response code="422">A state or a selected value is not valid.</response>
        /// <response code="429">Too many requests from the address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.RegisterFamily)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PublicRegistration.RegisterFamilySummary, Description = ParishSwaggerOperationDocs.PublicRegistration.RegisterFamilyDescription)]
        public async Task<IActionResult> RegisterFamily([FromBody] PublicFamilyRegistrationDTO input)
        {
            return ApiResultArgs(await service.SubmitFamilyAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sends one person who wants to join a family to the parish of the registration key.
        /// </summary>
        /// <remarks>
        /// Purpose: The member form of the public registration page.
        /// Request Flow: Client API POST -> PublicRegistrationController.RegisterMember() -> IPublicRegistrationService.SubmitMemberAsync() -> Database.
        /// Validation Details: PublicMemberRegistrationDTOValidator runs before the action (the profile, the e-mail, the person's address, the study level, program,
        /// occupation and annual income).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPublicRegistrationService.SubmitMemberAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 404, 409, 422, 429, 500.
        /// </remarks>
        /// <param name="input">The key, the person and the person's address.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The registration was sent.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="404">The key is not valid.</response>
        /// <response code="409">Registration is closed, or the e-mail is already used.</response>
        /// <response code="422">A selected value is not valid.</response>
        /// <response code="429">Too many requests from the address.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.RegisterMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PublicRegistration.RegisterMemberSummary, Description = ParishSwaggerOperationDocs.PublicRegistration.RegisterMemberDescription)]
        public async Task<IActionResult> RegisterMember([FromBody] PublicMemberRegistrationDTO input)
        {
            return ApiResultArgs(await service.SubmitMemberAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
