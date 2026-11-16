namespace CatholicConnect.Parish.API.Controllers.Post
{
    /// <summary>
    /// The shared actions of the post interaction controllers of the Parish microservice (the comments and the likes of the blogs and the forums, decision P59).
    /// Each derived controller fixes the post kind and carries the menu feature of its page with ReadIsEnough, so every user who may read the page may comment and
    /// react; the procedures limit a change to the author (and a comment delete to the author, the Admin or the Pastor).
    /// Service Responsibility:
    /// - IPostInteractionService applies the business rules and returns ResultArgs; the parish, the user and the role are the token's, the kind the controller's.
    /// </summary>
    /// <param name="service">The post interaction service.</param>
    /// <param name="kind">The post kind of the derived controller.</param>
    public abstract class PostInteractionControllerBase(IPostInteractionService service, PostKind kind): BaseController
    {
        #region POST Methods

        /// <summary>
        /// Adds a comment of the caller to a post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The comment box of a post.
        /// Request Flow: Client API POST -> {Kind}InteractionController.SavePostComment() -> IPostInteractionService.AddCommentAsync() -> Database.
        /// Validation Details: PostCommentDTOValidator runs before the action; FeatureAccessFilter checks the right on the page (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostInteractionService.AddCommentAsync() with the post kind.
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The post and the comment.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The comment is invalid.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="404">No such post of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePostComment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PostInteraction.SavePostCommentSummary, Description = ParishSwaggerOperationDocs.PostInteraction.SavePostCommentDescription)]
        public async Task<IActionResult> SavePostComment([FromBody] PostCommentDTO input)
        {
            return ApiResultArgs(await service.AddCommentAsync(kind, input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sets the caller's like or dislike of a post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The like and dislike buttons of a post.
        /// Request Flow: Client API POST -> {Kind}InteractionController.SavePostReaction() -> IPostInteractionService.SaveReactionAsync() -> Database.
        /// Validation Details: PostReactionDTOValidator runs before the action; FeatureAccessFilter checks the right on the page (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostInteractionService.SaveReactionAsync() with the post kind.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The post and the reaction.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The reaction is invalid.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="404">No such post of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePostReaction)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PostInteraction.SavePostReactionSummary, Description = ParishSwaggerOperationDocs.PostInteraction.SavePostReactionDescription)]
        public async Task<IActionResult> SavePostReaction([FromBody] PostReactionDTO input)
        {
            return ApiResultArgs(await service.SaveReactionAsync(kind, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a comment of the caller on a post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit action of a comment.
        /// Request Flow: Client API PUT -> {Kind}InteractionController.UpdatePostComment() -> IPostInteractionService.UpdateCommentAsync() -> Database.
        /// Validation Details: PostCommentUpdateDTOValidator runs before the action; FeatureAccessFilter checks the right on the page (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostInteractionService.UpdateCommentAsync() with the post kind.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The comment identifier and text.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The comment is invalid.</response>
        /// <response code="403">No right on the page, or the caller is not the author.</response>
        /// <response code="404">No such comment on a post of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdatePostComment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PostInteraction.UpdatePostCommentSummary, Description = ParishSwaggerOperationDocs.PostInteraction.UpdatePostCommentDescription)]
        public async Task<IActionResult> UpdatePostComment([FromBody] PostCommentUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdateCommentAsync(kind, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a comment on a post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a comment.
        /// Request Flow: Client API DELETE -> {Kind}InteractionController.DeletePostComment() -> IPostInteractionService.DeleteCommentAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the page (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostInteractionService.DeleteCommentAsync() with the post kind.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The comment identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right on the page, or the caller is not the author, the Admin or the Pastor.</response>
        /// <response code="404">No such comment on a post of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeletePostComment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PostInteraction.DeletePostCommentSummary, Description = ParishSwaggerOperationDocs.PostInteraction.DeletePostCommentDescription)]
        public async Task<IActionResult> DeletePostComment([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeleteCommentAsync(kind, id), APIHttpType.HttpDelete);
        }

        /// <summary>
        /// Removes the caller's reaction to a post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Undo a like or dislike.
        /// Request Flow: Client API DELETE -> {Kind}InteractionController.DeletePostReaction() -> IPostInteractionService.DeleteReactionAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the page (Read Only is enough).
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostInteractionService.DeleteReactionAsync() with the post kind.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="postId">The post.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="404">No such post of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeletePostReaction)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.PostInteraction.DeletePostReactionSummary, Description = ParishSwaggerOperationDocs.PostInteraction.DeletePostReactionDescription)]
        public async Task<IActionResult> DeletePostReaction([FromQuery] int postId)
        {
            return ApiResultArgs(await service.DeleteReactionAsync(kind, postId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
