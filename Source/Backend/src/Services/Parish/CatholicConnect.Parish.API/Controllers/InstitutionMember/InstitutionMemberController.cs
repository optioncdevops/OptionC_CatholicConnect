namespace CatholicConnect.Parish.API.Controllers.InstitutionMember
{
    /// <summary>
    /// API controller for the office bearers of the institutions of the Parish microservice (the Members card of the institution form, menu feature "Institutions") and their person picker. Every action needs a signed-in user with the right on the feature.
    /// Service Responsibility:
    /// - IInstitutionMemberService applies the business rules and returns ResultArgs; the parish is the signed-in user's and the institution of an existing row is
    ///   the row's, never values of the request (decision P27).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Institutions)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.InstitutionMember.ControllerDescription)]
    public class InstitutionMemberController(IInstitutionMemberService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the office bearers of one institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members card of the institution form (a bounded list).
        /// Request Flow: Client API GET -> InstitutionMemberController.GetInstitutionMembers() -> IInstitutionMemberService.GetMembersAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionMemberService.GetMembersAsync().
        /// Response Details: Standard ResultArgs holding a list of InstitutionMemberResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="institutionId">The institution.</param>
        /// <returns>The office bearers.</returns>
        /// <response code="200">The office bearers.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetInstitutionMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionMember.GetInstitutionMembersSummary, Description = ParishSwaggerOperationDocs.InstitutionMember.GetInstitutionMembersDescription)]
        public async Task<IActionResult> GetInstitutionMembers([FromQuery] int institutionId)
        {
            return ApiResultArgs(await service.GetMembersAsync(institutionId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one office bearer of an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit dialog with what is stored.
        /// Request Flow: Client API GET -> InstitutionMemberController.GetInstitutionMember() -> IInstitutionMemberService.GetMemberByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionMemberService.GetMemberByIdAsync().
        /// Response Details: Standard ResultArgs holding an InstitutionMemberResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The office bearer identifier.</param>
        /// <returns>The office bearer.</returns>
        /// <response code="200">The office bearer.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such office bearer in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetInstitutionMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionMember.GetInstitutionMemberSummary, Description = ParishSwaggerOperationDocs.InstitutionMember.GetInstitutionMemberDescription)]
        public async Task<IActionResult> GetInstitutionMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMemberByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the people of one kind the parish may choose.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of the office bearer dialog (server-side search).
        /// Request Flow: Client API GET -> InstitutionMemberController.SearchPeople() -> IInstitutionMemberService.SearchPeopleAsync() -> Database.
        /// Validation Details: PersonSearchQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionMemberService.SearchPeopleAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PersonSearchResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The kind, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchPeople)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionMember.SearchPeopleSummary, Description = ParishSwaggerOperationDocs.InstitutionMember.SearchPeopleDescription)]
        public async Task<IActionResult> SearchPeople([FromQuery] PersonSearchQueryDTO query)
        {
            return ApiResultArgs(await service.SearchPeopleAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an office bearer to an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add dialog.
        /// Request Flow: Client API POST -> InstitutionMemberController.SaveInstitutionMember() -> IInstitutionMemberService.AddMemberAsync() -> Database.
        /// Validation Details: InstitutionMemberDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionMemberService.AddMemberAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The dialog values with the institution.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such institution in the parish.</response>
        /// <response code="409">The person already holds the office.</response>
        /// <response code="422">The person, the role or the dates are not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveInstitutionMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionMember.SaveInstitutionMemberSummary, Description = ParishSwaggerOperationDocs.InstitutionMember.SaveInstitutionMemberDescription)]
        public async Task<IActionResult> SaveInstitutionMember([FromBody] InstitutionMemberDTO input)
        {
            return ApiResultArgs(await service.AddMemberAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an office bearer of an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit dialog.
        /// Request Flow: Client API PUT -> InstitutionMemberController.UpdateInstitutionMember() -> IInstitutionMemberService.UpdateMemberAsync() -> Database.
        /// Validation Details: InstitutionMemberUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionMemberService.UpdateMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such office bearer in the parish.</response>
        /// <response code="409">The person already holds the office.</response>
        /// <response code="422">The person, the role or the dates are not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateInstitutionMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionMember.UpdateInstitutionMemberSummary, Description = ParishSwaggerOperationDocs.InstitutionMember.UpdateInstitutionMemberDescription)]
        public async Task<IActionResult> UpdateInstitutionMember([FromBody] InstitutionMemberUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMemberAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes an office bearer of an institution of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members card.
        /// Request Flow: Client API DELETE -> InstitutionMemberController.DeleteInstitutionMember() -> IInstitutionMemberService.DeleteMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IInstitutionMemberService.DeleteMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The office bearer identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such office bearer in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteInstitutionMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.InstitutionMember.DeleteInstitutionMemberSummary, Description = ParishSwaggerOperationDocs.InstitutionMember.DeleteInstitutionMemberDescription)]
        public async Task<IActionResult> DeleteInstitutionMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMemberAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
