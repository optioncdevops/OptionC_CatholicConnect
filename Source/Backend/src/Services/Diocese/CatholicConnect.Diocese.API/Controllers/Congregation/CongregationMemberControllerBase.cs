namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// The shared actions of the member controllers of the Religious Men and Religious Women Congregations menus (decision RC11: one base controller, two menus). Each
    /// derived controller fixes the type and carries its own menu feature (71 or 72).
    /// Service Responsibility:
    /// - ICongregationMemberService (DPCommon) applies the business rules and returns ResultArgs; the diocese and the user are the token's, the type the controller's.
    /// </summary>
    /// <param name="service">The congregation member service.</param>
    /// <param name="type">The type of the derived controller.</param>
    public abstract class CongregationMemberControllerBase(ICongregationMemberService service, CongregationType type): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the members of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members tab of the Congregation Details page.
        /// Request Flow: Client API GET -> {Men|Women}CongregationMemberController.GetMembers() -> ICongregationMemberService.GetListAsync() -> Database.
        /// Validation Details: CongregationMemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationMemberService.GetListAsync() with the type.
        /// Response Details: Standard ResultArgs holding a PagedResult of CongregationMemberListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The presence, paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMembers)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationMember.GetMembersSummary, Description = DioceseSwaggerOperationDocs.CongregationMember.GetMembersDescription)]
        public async Task<IActionResult> GetMembers([FromQuery] CongregationMemberQueryDTO query)
        {
            return ApiResultArgs(await service.GetListAsync(type, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member Details page.
        /// Request Flow: Client API GET -> {Men|Women}CongregationMemberController.GetMember() -> ICongregationMemberService.GetByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationMemberService.GetByIdAsync() with the type.
        /// Response Details: Standard ResultArgs holding a CongregationMemberDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member.</returns>
        /// <response code="200">The member.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such member of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetMember)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationMember.GetMemberSummary, Description = DioceseSwaggerOperationDocs.CongregationMember.GetMemberDescription)]
        public async Task<IActionResult> GetMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetByIdAsync(type, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the persons of the signed-in user's diocese who can become members of a congregation of the type.
        /// </summary>
        /// <remarks>
        /// Purpose: The person search of the Add Member dialog.
        /// Request Flow: Client API GET -> {Men|Women}CongregationMemberController.GetPersonOptions() -> ICongregationMemberService.GetPersonOptionsAsync() -> Database.
        /// Validation Details: CongregationMemberPersonQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationMemberService.GetPersonOptionsAsync() with the type.
        /// Response Details: Standard ResultArgs holding a list of CongregationMemberPersonOptionResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The search text.</param>
        /// <returns>At most 20 persons.</returns>
        /// <response code="200">The persons.</response>
        /// <response code="400">The search text is too long.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Diocese.GetPersonOptions)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationMember.GetPersonOptionsSummary, Description = DioceseSwaggerOperationDocs.CongregationMember.GetPersonOptionsDescription)]
        public async Task<IActionResult> GetPersonOptions([FromQuery] CongregationMemberPersonQueryDTO query)
        {
            return ApiResultArgs(await service.GetPersonOptionsAsync(type, query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an existing person to a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Add Member dialog.
        /// Request Flow: Client API POST -> {Men|Women}CongregationMemberController.SaveMember() -> ICongregationMemberService.AddAsync() -> Database.
        /// Validation Details: CongregationMemberDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationMemberService.AddAsync() with the type.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The presence, the person and the member fields.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid or the dates are not in order.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such congregation of the type in the diocese.</response>
        /// <response code="409">The person is already a member of a congregation.</response>
        /// <response code="422">The person is not in the diocese or not of the congregation's type.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Diocese.SaveMember)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationMember.SaveMemberSummary, Description = DioceseSwaggerOperationDocs.CongregationMember.SaveMemberDescription)]
        public async Task<IActionResult> SaveMember([FromBody] CongregationMemberDTO input)
        {
            return ApiResultArgs(await service.AddAsync(type, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates the member fields of a member of a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the Details tab of the Member Details page.
        /// Request Flow: Client API PUT -> {Men|Women}CongregationMemberController.UpdateMember() -> ICongregationMemberService.UpdateAsync() -> Database.
        /// Validation Details: CongregationMemberUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationMemberService.UpdateAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The member and its fields.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid or the dates are not in order.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such member of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Diocese.UpdateMember)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationMember.UpdateMemberSummary, Description = DioceseSwaggerOperationDocs.CongregationMember.UpdateMemberDescription)]
        public async Task<IActionResult> UpdateMember([FromBody] CongregationMemberUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAsync(type, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unlinks a member from a congregation of the type in the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The Delete action of the Members tab.
        /// Request Flow: Client API DELETE -> {Men|Women}CongregationMemberController.DeleteMember() -> ICongregationMemberService.DeleteAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the type.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ICongregationMemberService.DeleteAsync() with the type.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the menu entry.</response>
        /// <response code="404">No such member of the type in the diocese.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Diocese.DeleteMember)]
        [SwaggerOperation(Summary = DioceseSwaggerOperationDocs.CongregationMember.DeleteMemberSummary, Description = DioceseSwaggerOperationDocs.CongregationMember.DeleteMemberDescription)]
        public async Task<IActionResult> DeleteMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAsync(type, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
