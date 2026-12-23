namespace CatholicConnect.Parish.API.Controllers.Ministry
{
    /// <summary>
    /// The shared actions of the council, association and community controllers of the Parish microservice (decision P39: one table pair, three menu entries).
    /// Each derived controller fixes the kind and carries its own menu feature, so the right of that menu entry is checked on the server.
    /// Service Responsibility:
    /// - IMinistryService applies the business rules and returns ResultArgs; the parish and the user are the token's, the kind the controller's.
    /// </summary>
    /// <param name="service">The ministry service.</param>
    /// <param name="kind">The kind of the derived controller.</param>
    public abstract class MinistryControllerBase(IMinistryService service, MinistryKind kind): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the ministries of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The Councils, Associations or Communities grid (server-side paging, search and sort).
        /// Request Flow: Client API GET -> {Kind}Controller.GetMinistries() -> IMinistryService.GetMinistriesAsync() -> Database.
        /// Validation Details: MinistryQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.GetMinistriesAsync() with the kind.
        /// Response Details: Standard ResultArgs holding a PagedResult of MinistryListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMinistries)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.GetMinistriesSummary, Description = ParishSwaggerOperationDocs.Ministry.GetMinistriesDescription)]
        public async Task<IActionResult> GetMinistries([FromQuery] MinistryQueryDTO query)
        {
            return ApiResultArgs(await service.GetMinistriesAsync(kind, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one ministry of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: Client API GET -> {Kind}Controller.GetMinistry() -> IMinistryService.GetMinistryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.GetMinistryAsync() with the kind.
        /// Response Details: Standard ResultArgs holding MinistryResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The ministry.</returns>
        /// <response code="200">The ministry.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such ministry of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMinistry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.GetMinistrySummary, Description = ParishSwaggerOperationDocs.Ministry.GetMinistryDescription)]
        public async Task<IActionResult> GetMinistry([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMinistryAsync(kind, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the member dialog.
        /// </summary>
        /// <remarks>
        /// Purpose: The Role and Member Type selects.
        /// Request Flow: Client API GET -> {Kind}Controller.GetMinistryOptions() -> IMinistryService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding MinistryOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The roles and the member types.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMinistryOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.GetMinistryOptionsSummary, Description = ParishSwaggerOperationDocs.Ministry.GetMinistryOptionsDescription)]
        public async Task<IActionResult> GetMinistryOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(kind), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of one ministry of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members card of the ministry form (server-side paging, search and sort).
        /// Request Flow: Client API GET -> {Kind}Controller.GetMinistryMembers() -> IMinistryService.GetMembersAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.GetMembersAsync() with the kind.
        /// Response Details: Standard ResultArgs holding a PagedResult of MinistryMemberResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The ministry, page, search and sort.</param>
        /// <returns>The members.</returns>
        /// <response code="200">The members.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMinistryMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.GetMinistryMembersSummary, Description = ParishSwaggerOperationDocs.Ministry.GetMinistryMembersDescription)]
        public async Task<IActionResult> GetMinistryMembers([FromQuery] MinistryMemberQueryDTO query)
        {
            return ApiResultArgs(await service.GetMembersAsync(kind, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member of a ministry of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a member.
        /// Request Flow: Client API GET -> {Kind}Controller.GetMinistryMember() -> IMinistryService.GetMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.GetMemberAsync() with the kind.
        /// Response Details: Standard ResultArgs holding MinistryMemberResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The member row identifier.</param>
        /// <returns>The member.</returns>
        /// <response code="200">The member.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="404">No such member row.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMinistryMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.GetMinistryMemberSummary, Description = ParishSwaggerOperationDocs.Ministry.GetMinistryMemberDescription)]
        public async Task<IActionResult> GetMinistryMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMemberAsync(kind, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the people of one type the parish may choose as members.
        /// </summary>
        /// <remarks>
        /// Purpose: The person picker of the member dialog.
        /// Request Flow: Client API GET -> {Kind}Controller.SearchMinistryPeople() -> IMinistryService.SearchPeopleAsync() -> Database.
        /// Validation Details: PersonSearchQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.SearchPeopleAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PersonSearchResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The member type, the paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the menu entry.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchMinistryPeople)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.SearchMinistryPeopleSummary, Description = ParishSwaggerOperationDocs.Ministry.SearchMinistryPeopleDescription)]
        public async Task<IActionResult> SearchMinistryPeople([FromQuery] PersonSearchQueryDTO query)
        {
            return ApiResultArgs(await service.SearchPeopleAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a ministry of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST -> {Kind}Controller.SaveMinistry() -> IMinistryService.AddMinistryAsync() -> Database.
        /// Validation Details: MinistryDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.AddMinistryAsync() with the kind.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 409, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="409">The name exists for the kind.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMinistry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.SaveMinistrySummary, Description = ParishSwaggerOperationDocs.Ministry.SaveMinistryDescription)]
        public async Task<IActionResult> SaveMinistry([FromBody] MinistryDTO input)
        {
            return ApiResultArgs(await service.AddMinistryAsync(kind, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds a member to a ministry of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog of a member.
        /// Request Flow: Client API POST -> {Kind}Controller.SaveMinistryMember() -> IMinistryService.AddMemberAsync() -> Database.
        /// Validation Details: MinistryMemberDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.AddMemberAsync() with the kind.
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The dialog values with the ministry.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such ministry of the kind in the parish.</response>
        /// <response code="409">The ministry is inactive or the person holds the role.</response>
        /// <response code="422">A person, role or date rule is broken.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMinistryMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.SaveMinistryMemberSummary, Description = ParishSwaggerOperationDocs.Ministry.SaveMinistryMemberDescription)]
        public async Task<IActionResult> SaveMinistryMember([FromBody] MinistryMemberDTO input)
        {
            return ApiResultArgs(await service.AddMemberAsync(kind, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a ministry of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT -> {Kind}Controller.UpdateMinistry() -> IMinistryService.UpdateMinistryAsync() -> Database.
        /// Validation Details: MinistryUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.UpdateMinistryAsync() with the kind.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such ministry of the kind in the parish.</response>
        /// <response code="409">The name exists for the kind.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMinistry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.UpdateMinistrySummary, Description = ParishSwaggerOperationDocs.Ministry.UpdateMinistryDescription)]
        public async Task<IActionResult> UpdateMinistry([FromBody] MinistryUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMinistryAsync(kind, input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Updates a member of a ministry of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog of a member.
        /// Request Flow: Client API PUT -> {Kind}Controller.UpdateMinistryMember() -> IMinistryService.UpdateMemberAsync() -> Database.
        /// Validation Details: MinistryMemberUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.UpdateMemberAsync() with the kind.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The dialog values with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The body is invalid.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such member row.</response>
        /// <response code="409">The ministry is inactive or the person holds the role.</response>
        /// <response code="422">A person, role or date rule is broken.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMinistryMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.UpdateMinistryMemberSummary, Description = ParishSwaggerOperationDocs.Ministry.UpdateMinistryMemberDescription)]
        public async Task<IActionResult> UpdateMinistryMember([FromBody] MinistryMemberUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMemberAsync(kind, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a ministry of the kind with its members, meetings and activities.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> {Kind}Controller.DeleteMinistry() -> IMinistryService.DeleteMinistryAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.DeleteMinistryAsync() with the kind.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The ministry identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such ministry of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMinistry)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.DeleteMinistrySummary, Description = ParishSwaggerOperationDocs.Ministry.DeleteMinistryDescription)]
        public async Task<IActionResult> DeleteMinistry([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMinistryAsync(kind, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes a member of a ministry of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members card.
        /// Request Flow: Client API DELETE -> {Kind}Controller.DeleteMinistryMember() -> IMinistryService.DeleteMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the menu entry of the kind.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMinistryService.DeleteMemberAsync() with the kind.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The member row identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the menu entry.</response>
        /// <response code="404">No such member row.</response>
        /// <response code="409">The ministry is inactive.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMinistryMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Ministry.DeleteMinistryMemberSummary, Description = ParishSwaggerOperationDocs.Ministry.DeleteMinistryMemberDescription)]
        public async Task<IActionResult> DeleteMinistryMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMemberAsync(kind, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
