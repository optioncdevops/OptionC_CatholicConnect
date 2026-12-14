namespace CatholicConnect.Parish.API.Controllers.Registration
{
    /// <summary>
    /// API controller of the family member requests of the member portal (script 884): on the Family Profile page the Head of Family asks for a new member of
    /// the family; the request waits on the parish's New Registrations page (Member Requests, source Application) and, once approved, the person is a member of
    /// that family. The actions need the right on Family Profile (feature 301; role 10 Member Read Only by default, enough for the request); they take no family
    /// identifier, so no other family can be asked for, and the procedure accepts only the Head of Family.
    /// Service Responsibility:
    /// - IFamilyMemberRequestService returns ResultArgs; the parish and the account are the token's.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.FamilyProfile)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.FamilyMemberRequest.ControllerDescription)]
    public class FamilyMemberRequestController(IFamilyMemberRequestService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the signed-in Head of Family's requests for new family members.
        /// </summary>
        /// <remarks>
        /// Purpose: The Family Member Requests card of the Family Profile.
        /// Request Flow: Client API GET -> FamilyMemberRequestController.GetMyFamilyMemberRequests() -> IFamilyMemberRequestService.GetMyRequestsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Family Profile.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyMemberRequestService.GetMyRequestsAsync().
        /// Response Details: Standard ResultArgs holding the requests with status 200, or 401, 403 (no right, or not the Head of Family), 500.
        /// </remarks>
        /// <returns>The requests, newest first.</returns>
        /// <response code="200">The requests.</response>
        /// <response code="403">No right on the feature, or not the Head of Family.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMyFamilyMemberRequests)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyMemberRequest.GetMyFamilyMemberRequestsSummary, Description = ParishSwaggerOperationDocs.FamilyMemberRequest.GetMyFamilyMemberRequestsDescription)]
        public async Task<IActionResult> GetMyFamilyMemberRequests()
        {
            return ApiResultArgs(await service.GetMyRequestsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the Add Family Member dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the Add Family Member dialog.
        /// Request Flow: Client API GET -> FamilyMemberRequestController.GetFamilyMemberRequestOptions() -> IFamilyMemberRequestService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Family Profile.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyMemberRequestService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding the prefixes, ethnicities, blood groups and relationship types with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFamilyMemberRequestOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyMemberRequest.GetFamilyMemberRequestOptionsSummary, Description = ParishSwaggerOperationDocs.FamilyMemberRequest.GetFamilyMemberRequestOptionsDescription)]
        public async Task<IActionResult> GetFamilyMemberRequestOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves a request of the signed-in Head of Family for a new member of the family.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Family Member dialog of the Family Profile.
        /// Request Flow: Client API POST -> FamilyMemberRequestController.AddMyFamilyMemberRequest() -> IFamilyMemberRequestService.AddRequestAsync() -> Database.
        /// Validation Details: FamilyMemberProfileDTOValidator runs before the action; FeatureAccessFilter checks the right on Family Profile, read is enough (the
        /// Member role holds Read Only; the procedure accepts only the Head of Family).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFamilyMemberRequestService.AddRequestAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The person (names, birth, gender, ethnicity, relationship, contacts, blood group, marital status; the head flag is ignored).</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The request was sent to the parish.</response>
        /// <response code="400">A field is not valid.</response>
        /// <response code="403">No right on the feature, or not the Head of Family.</response>
        /// <response code="404">The account is not linked to a family of the parish.</response>
        /// <response code="409">The family is inactive, the person is a member or a waiting request already, or a waiting registration has the e-mail.</response>
        /// <response code="422">A selected value is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(ParishFeature.FamilyProfile, ReadIsEnough = true)]
        [ActionName(ApiActionName.Parish.AddMyFamilyMemberRequest)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.FamilyMemberRequest.AddMyFamilyMemberRequestSummary, Description = ParishSwaggerOperationDocs.FamilyMemberRequest.AddMyFamilyMemberRequestDescription)]
        public async Task<IActionResult> AddMyFamilyMemberRequest([FromBody] FamilyMemberProfileDTO input)
        {
            return ApiResultArgs(await service.AddRequestAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
