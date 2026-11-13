namespace CatholicConnect.Parish.API.Controllers.Funeral
{
    /// <summary>
    /// API controller for the bereavement and funerals register of the Parish microservice (menu feature "Bereavement And Funerals"): the entries of the signed-in user's parish, the member picker of
    /// the form and the certificate. Every action needs a signed-in user with the right on the feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IFuneralService applies the business rules and returns ResultArgs; ISacramentMemberService answers the member picker. The parish and the caller are the
    ///   token's, never values of the request (the legacy AnointingoftheSickController served the funerals anonymously, by bare ids of any parish, and the
    ///   certificate controller was anonymous).
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Funerals)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Funeral.ControllerDescription)]
    public class FuneralController(IFuneralService service, ISacramentMemberService memberService): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the funeral register.
        /// </summary>
        /// <remarks>
        /// Purpose: The Funeral grid (server-side paging, search, sort and date range).
        /// Request Flow: Client API GET -> FuneralController.GetFunerals() -> IFuneralService.GetFuneralListAsync() -> Database.
        /// Validation Details: SacramentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFuneralService.GetFuneralListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of FuneralListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort and date range.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFunerals)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Funeral.GetFuneralsSummary, Description = ParishSwaggerOperationDocs.Funeral.GetFuneralsDescription)]
        public async Task<IActionResult> GetFunerals([FromQuery] SacramentQueryDTO query)
        {
            return ApiResultArgs(await service.GetFuneralListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one funeral entry.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form.
        /// Request Flow: Client API GET -> FuneralController.GetFuneral() -> IFuneralService.GetFuneralByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFuneralService.GetFuneralByIdAsync().
        /// Response Details: Standard ResultArgs holding a FuneralResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The entry.</returns>
        /// <response code="200">The entry.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFuneral)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Funeral.GetFuneralSummary, Description = ParishSwaggerOperationDocs.Funeral.GetFuneralDescription)]
        public async Task<IActionResult> GetFuneral([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetFuneralByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the defaults of the funeral form.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the Funeral Id field only when the parish types its codes, and prefill the place and the minister.
        /// Request Flow: Client API GET -> FuneralController.GetFuneralOptions() -> IFuneralService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFuneralService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a SacramentOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The defaults.</returns>
        /// <response code="200">The defaults.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFuneralOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Funeral.GetFuneralOptionsSummary, Description = ParishSwaggerOperationDocs.Funeral.GetFuneralOptionsDescription)]
        public async Task<IActionResult> GetFuneralOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the members of the parish for the funeral form.
        /// </summary>
        /// <remarks>
        /// Purpose: The Member select of the form (server-side search).
        /// Request Flow: Client API GET -> FuneralController.SearchFuneralMembers() -> ISacramentMemberService.SearchMembersAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.SearchFuneralMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Funeral.SearchFuneralMembersSummary, Description = ParishSwaggerOperationDocs.Funeral.SearchFuneralMembersDescription)]
        public async Task<IActionResult> SearchFuneralMembers([FromQuery] SacramentMemberQueryDTO query)
        {
            return ApiResultArgs(await memberService.SearchMembersAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member of the parish to prefill the funeral form.
        /// </summary>
        /// <remarks>
        /// Purpose: Prefill the names when a member is chosen.
        /// Request Flow: Client API GET -> FuneralController.GetFuneralMember() -> ISacramentMemberService.GetMemberAsync() -> Database.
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
        [ActionName(ApiActionName.Parish.GetFuneralMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Funeral.GetFuneralMemberSummary, Description = ParishSwaggerOperationDocs.Funeral.GetFuneralMemberDescription)]
        public async Task<IActionResult> GetFuneralMember([FromQuery] int memberId)
        {
            return ApiResultArgs(await memberService.GetMemberAsync(memberId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the data of a funeral certificate.
        /// </summary>
        /// <remarks>
        /// Purpose: The certificate print page (printed by the browser; nothing is stored).
        /// Request Flow: Client API GET -> FuneralController.GetFuneralCertificate() -> IFuneralService.GetCertificateAsync() -> Database and the file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFuneralService.GetCertificateAsync().
        /// Response Details: Standard ResultArgs holding a SacramentCertificateResult of FuneralResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The certificate data.</returns>
        /// <response code="200">The certificate data.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetFuneralCertificate)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Funeral.GetFuneralCertificateSummary, Description = ParishSwaggerOperationDocs.Funeral.GetFuneralCertificateDescription)]
        public async Task<IActionResult> GetFuneralCertificate([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetCertificateAsync(id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a funeral entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST -> FuneralController.SaveFuneral() -> IFuneralService.AddFuneralAsync() -> Database.
        /// Validation Details: FuneralDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFuneralService.AddFuneralAsync().
        /// Response Details: Standard ResultArgs holding the new identifier with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="409">The id is used, or the member already has a funeral entry.</response>
        /// <response code="422">The id is required, or the member is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveFuneral)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Funeral.SaveFuneralSummary, Description = ParishSwaggerOperationDocs.Funeral.SaveFuneralDescription)]
        public async Task<IActionResult> SaveFuneral([FromBody] FuneralDTO input)
        {
            return ApiResultArgs(await service.AddFuneralAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a funeral entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form.
        /// Request Flow: Client API PUT -> FuneralController.UpdateFuneral() -> IFuneralService.UpdateFuneralAsync() -> Database.
        /// Validation Details: FuneralUpdateDTOValidator runs before the action; FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFuneralService.UpdateFuneralAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="409">The member already has another funeral entry.</response>
        /// <response code="422">The member is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateFuneral)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Funeral.UpdateFuneralSummary, Description = ParishSwaggerOperationDocs.Funeral.UpdateFuneralDescription)]
        public async Task<IActionResult> UpdateFuneral([FromBody] FuneralUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateFuneralAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a funeral entry.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: Client API DELETE -> FuneralController.DeleteFuneral() -> IFuneralService.DeleteFuneralAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the Read/Write right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IFuneralService.DeleteFuneralAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The entry identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right to change the feature.</response>
        /// <response code="404">No such entry in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteFuneral)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Funeral.DeleteFuneralSummary, Description = ParishSwaggerOperationDocs.Funeral.DeleteFuneralDescription)]
        public async Task<IActionResult> DeleteFuneral([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteFuneralAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
