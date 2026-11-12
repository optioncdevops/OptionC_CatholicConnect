namespace CatholicConnect.Parish.API.Controllers.Member
{
    /// <summary>
    /// API controller for the Members and Archived Users screens of the Parish microservice (menu feature "Members"; the archived list and the restore carry the
    /// "Archive Users" feature on the action): the members of the signed-in user's parish with their photo, sign-in access and sacrament summary. Every action
    /// needs a signed-in user with the right on its feature: Read Only may read, Read/Write may also change.
    /// Service Responsibility:
    /// - IMemberService applies the business rules, stores the photo files and returns ResultArgs; the parish and the caller are the signed-in user's, never values
    ///   of the request, and a password never appears in any answer.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.Members)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Member.ControllerDescription)]
    public class MemberController(IMemberService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the live, not archived members of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Members grid (server-side paging, search and sort); a Member sees the own family only.
        /// Request Flow: Client API GET -> MemberController.GetMembers() -> IMemberService.GetMemberListAsync() -> Database.
        /// Validation Details: MemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.GetMemberListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of MemberBaseResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.GetMembersSummary, Description = ParishSwaggerOperationDocs.Member.GetMembersDescription)]
        public async Task<IActionResult> GetMembers([FromQuery] MemberQueryDTO query)
        {
            return ApiResultArgs(await service.GetMemberListAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one member of the parish with its sacrament summary.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the edit form; the password is never part of the answer.
        /// Request Flow: Client API GET -> MemberController.GetMember() -> IMemberService.GetMemberByIdAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.GetMemberByIdAsync().
        /// Response Details: Standard ResultArgs holding a MemberDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The member and the sacraments.</returns>
        /// <response code="200">The member.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No such member in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.GetMemberSummary, Description = ParishSwaggerOperationDocs.Member.GetMemberDescription)]
        public async Task<IActionResult> GetMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetMemberByIdAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the lists of the member form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Family and lookup selects and the code setting.
        /// Request Flow: Client API GET -> MemberController.GetMemberOptions() -> IMemberService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.GetOptionsAsync().
        /// Response Details: Standard ResultArgs holding a MemberOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMemberOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.GetMemberOptionsSummary, Description = ParishSwaggerOperationDocs.Member.GetMemberOptionsDescription)]
        public async Task<IActionResult> GetMemberOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the photo of a member of the parish as an image file.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the photo on the member form; the browser never receives a file path.
        /// Request Flow: Client API GET -> MemberController.GetMemberPhoto() -> IMemberService.GetPhotoAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.GetPhotoAsync().
        /// Response Details: The image file (image/png or image/jpeg) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="404">No photo.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetMemberPhoto)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.GetMemberPhotoSummary, Description = ParishSwaggerOperationDocs.Member.GetMemberPhotoDescription)]
        public async Task<IActionResult> GetMemberPhoto([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetPhotoAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the archived members of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Archived Users grid.
        /// Request Flow: Client API GET -> MemberController.GetArchivedMembers() -> IMemberService.GetArchivedListAsync() -> Database.
        /// Validation Details: MemberQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the Archive Users feature (the attribute of the action).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.GetArchivedListAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of ArchivedMemberResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [FeatureAccess(ParishFeature.ArchivedMembers)]
        [ActionName(ApiActionName.Parish.GetArchivedMembers)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.GetArchivedMembersSummary, Description = ParishSwaggerOperationDocs.Member.GetArchivedMembersDescription)]
        public async Task<IActionResult> GetArchivedMembers([FromQuery] MemberQueryDTO query)
        {
            return ApiResultArgs(await service.GetArchivedListAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a member of the parish, with its photo and its sign-in account when access is given.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the add form.
        /// Request Flow: Client API POST (multipart) -> MemberController.SaveMember() -> IMemberService.AddMemberAsync() -> File folder and Database.
        /// Validation Details: MemberDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.AddMemberAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the optional photo.</param>
        /// <returns>The new identifier.</returns>
        /// <response code="201">Created.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">The parish no longer exists.</response>
        /// <response code="409">The member code or sign-in e-mail is already used.</response>
        /// <response code="422">The family, a lookup, a missing code or the sign-in data is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SaveMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.SaveMemberSummary, Description = ParishSwaggerOperationDocs.Member.SaveMemberDescription)]
        public async Task<IActionResult> SaveMember([FromForm] MemberDTO input)
        {
            return ApiResultArgs(await service.AddMemberAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a member of the parish, with a new or removed photo.
        /// </summary>
        /// <remarks>
        /// Purpose: The Save button of the edit form; an empty password keeps the current one.
        /// Request Flow: Client API PUT (multipart) -> MemberController.UpdateMember() -> IMemberService.UpdateMemberAsync() -> File folder and Database.
        /// Validation Details: MemberUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.UpdateMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier and the optional photo.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such member in the parish.</response>
        /// <response code="409">The sign-in e-mail is used by another account.</response>
        /// <response code="422">The family, a lookup or the sign-in data is not valid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdateMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.UpdateMemberSummary, Description = ParishSwaggerOperationDocs.Member.UpdateMemberDescription)]
        public async Task<IActionResult> UpdateMember([FromForm] MemberUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateMemberAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Archives a member of the parish who is not the head of a family.
        /// </summary>
        /// <remarks>
        /// Purpose: The archive action of the Members grid; an archived member stays in the family and loses sign-in.
        /// Request Flow: Client API PUT -> MemberController.ArchiveMember() -> IMemberService.ArchiveMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.ArchiveMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Archived.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such member in the parish.</response>
        /// <response code="409">The member is the head of a family.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.ArchiveMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.ArchiveMemberSummary, Description = ParishSwaggerOperationDocs.Member.ArchiveMemberDescription)]
        public async Task<IActionResult> ArchiveMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.ArchiveMemberAsync(id), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Restores an archived member of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The restore action of the Archived Users grid.
        /// Request Flow: Client API PUT -> MemberController.RestoreMember() -> IMemberService.RestoreMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the Archive Users feature (the attribute of the action).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.RestoreMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Restored.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such archived member in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(ParishFeature.ArchivedMembers)]
        [ActionName(ApiActionName.Parish.RestoreMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.RestoreMemberSummary, Description = ParishSwaggerOperationDocs.Member.RestoreMemberDescription)]
        public async Task<IActionResult> RestoreMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.RestoreMemberAsync(id), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a member of the parish who is not the head of a family.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Members grid; the sign-in account is deleted with the member.
        /// Request Flow: Client API DELETE -> MemberController.DeleteMember() -> IMemberService.DeleteMemberAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IMemberService.DeleteMemberAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="id">The member identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the feature.</response>
        /// <response code="404">No such member in the parish.</response>
        /// <response code="409">The member is the head of a family.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeleteMember)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Member.DeleteMemberSummary, Description = ParishSwaggerOperationDocs.Member.DeleteMemberDescription)]
        public async Task<IActionResult> DeleteMember([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteMemberAsync(id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
