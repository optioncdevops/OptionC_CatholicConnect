namespace CatholicConnect.Parish.API.Controllers.Anointing
{
    /// <summary>
    /// API controller for the anointing of the sick register of the Parish microservice (menu feature "Anointing Of The Sick"): the entries of the signed-in user's
    /// parish and the member picker of the form (the legacy register had no certificate). Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IAnointingService applies the business rules and returns ResultArgs; ISacramentMemberService answers the member picker. The parish and the caller are the
    ///   token's, never values of the request (the legacy AnointingoftheSickController was anonymous and deleted by bare ids of any parish).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.AnointingOfTheSick)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Anointing.ControllerDescription)]
    public class AnointingController(IAnointingService service, ISacramentMemberService memberService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the anointing of the sick register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Anointing grid (server-side paging, search, sort and date range).
        /// Request Flow: Client API GET -> AnointingController.GetAnointings() -> IAnointingService.GetAnointingListAsync() -> Database.
        /// Validation Details: SacramentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnointingService.GetAnointingListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of AnointingListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAnointings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Anointing.GetAnointingsSummary, Description = ParishSwaggerOperationDocs.Anointing.GetAnointingsDescription)]
        public async Task<IActionResult> GetAnointings([FromQuery] SacramentQueryDTO query)
        {
            return ApiResultArgs(await service.GetAnointingListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one anointing of the sick entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> AnointingController.GetAnointing() -> IAnointingService.GetAnointingByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnointingService.GetAnointingByIdAsync().
        /// Response Details: Standard ResultArgs holding an AnointingResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The entry.</returns>
        /// <response code="200">The entry.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAnointing)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Anointing.GetAnointingSummary, Description = ParishSwaggerOperationDocs.Anointing.GetAnointingDescription)]
        public async Task<IActionResult> GetAnointing([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetAnointingByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the defaults of the anointing of the sick form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Anointing Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: Client API GET -> AnointingController.GetAnointingOptions() -> IAnointingService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnointingService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a SacramentOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The defaults.</returns>
        /// <response code="200">The defaults.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAnointingOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Anointing.GetAnointingOptionsSummary, Description = ParishSwaggerOperationDocs.Anointing.GetAnointingOptionsDescription)]
        public async Task<IActionResult> GetAnointingOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of the parish for the anointing of the sick form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member select of the form (server-side search).
        /// Request Flow: Client API GET -> AnointingController.SearchAnointingMembers() -> ISacramentMemberService.SearchMembersAsync() -> Database.
        /// Validation Details: SacramentMemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentMemberService.SearchMembersAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of PersonSearchResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging and the search.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature, or a parishioner.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.SearchAnointingMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Anointing.SearchAnointingMembersSummary, Description = ParishSwaggerOperationDocs.Anointing.SearchAnointingMembersDescription)]
        public async Task<IActionResult> SearchAnointingMembers([FromQuery] SacramentMemberQueryDTO query)
        {
            return ApiResultArgs(await memberService.SearchMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member of the parish to prefill the anointing of the sick form.
        /// </summary>
        /// <remarks>
        /// Purpose: Prefill the names when a member is chosen.
        /// Request Flow: Client API GET -> AnointingController.GetAnointingMember() -> ISacramentMemberService.GetMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls ISacramentMemberService.GetMemberAsync().
        /// Response Details: Standard ResultArgs holding a SacramentMemberResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="memberId">The member identifier.</param>
        /// <returns>The member.</returns>
        /// <response code="200">The member.</response>
        /// <response code="403">No right on the feature, or a parishioner.</response>
        /// <response code="404">No such member in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetAnointingMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Anointing.GetAnointingMemberSummary, Description = ParishSwaggerOperationDocs.Anointing.GetAnointingMemberDescription)]
        public async Task<IActionResult> GetAnointingMember([FromQuery] int memberId)
        {
            return ApiResultArgs(await memberService.GetMemberAsync(memberId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds an anointing of the sick entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> AnointingController.SaveAnointing() -> IAnointingService.AddAnointingAsync() -> Database.
        /// Validation Details: AnointingDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnointingService.AddAnointingAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="409">The id is used, or the member already has an anointing of the sick entry on that date.</response>
        /// <response code="422">The id is required, or the member is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveAnointing)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Anointing.SaveAnointingSummary, Description = ParishSwaggerOperationDocs.Anointing.SaveAnointingDescription)]
        public async Task<IActionResult> SaveAnointing([FromBody] AnointingDTO input)
        {
            return ApiResultArgs(await service.AddAnointingAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an anointing of the sick entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> AnointingController.UpdateAnointing() -> IAnointingService.UpdateAnointingAsync() -> Database.
        /// Validation Details: AnointingUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnointingService.UpdateAnointingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="409">The member already has another anointing of the sick entry on that date.</response>
        /// <response code="422">The member is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateAnointing)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Anointing.UpdateAnointingSummary, Description = ParishSwaggerOperationDocs.Anointing.UpdateAnointingDescription)]
        public async Task<IActionResult> UpdateAnointing([FromBody] AnointingUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateAnointingAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an anointing of the sick entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> AnointingController.DeleteAnointing() -> IAnointingService.DeleteAnointingAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAnointingService.DeleteAnointingAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteAnointing)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Anointing.DeleteAnointingSummary, Description = ParishSwaggerOperationDocs.Anointing.DeleteAnointingDescription)]
        public async Task<IActionResult> DeleteAnointing([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteAnointingAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
