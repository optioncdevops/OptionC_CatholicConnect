namespace CatholicConnect.Parish.Application.Services.Post
{
    /// <summary>
    /// Business-logic implementation of IPostInteractionService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the comments and reactions of the blog and forum posts (decision P59: a comment is published at once, its author changes
    ///   it, its author, the Admin or the Pastor deletes it; one like or dislike per user and post), maps the typed procedure outcomes to catalog messages and
    ///   explicit status codes, and logs failures; the parish, the user and the role are the token's, the kind the controller's.
    /// </summary>
    public class PostInteractionService(IPostInteractionRepository repository, UserContextData userContext, ILogger<PostInteractionService> logger): IPostInteractionService
    {
        #region POST Methods

        /// <summary>
        /// Adds a comment of the caller to a live post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The comment box of a post.
        /// Request Flow: {Kind}InteractionController.SavePostComment() -> PostInteractionService.AddCommentAsync() -> IPostInteractionRepository.AddCommentAsync().
        /// Validation Details: PostCommentDTOValidator ran before the action (the post, the comment); the request must carry a user.
        /// Business Logic: The caller becomes the author; the comment is published at once; a post that is not a live one of the parish and kind is not found;
        /// maps the procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IPostInteractionRepository.AddCommentAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the comment.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddCommentAsync(PostKind kind, PostCommentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.AddCommentAsync(kind, input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapRefusal((PostSaveStatus)saved.Result, false);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SavePostCommentFailed, kind, input.PostId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sets the caller's like or dislike of a live post of the kind, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The like and dislike buttons of a post.
        /// Request Flow: {Kind}InteractionController.SavePostReaction() -> PostInteractionService.SaveReactionAsync() -> IPostInteractionRepository.SetReactionAsync().
        /// Validation Details: PostReactionDTOValidator ran before the action (the post); the request must carry a user.
        /// Business Logic: One reaction per user and post; a post that is not a live one of the parish and kind is not found; maps the procedure outcome
        /// (MapRefusal).
        /// Repository Interaction: Calls IPostInteractionRepository.SetReactionAsync().
        /// Response Details: Success with "Saved Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the reaction.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveReactionAsync(PostKind kind, PostReactionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = (PostSaveStatus)(await repository.SetReactionAsync(kind, input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == PostSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.SavedSuccessfully) : MapRefusal(status, false);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SavePostReactionFailed, userContext.UserId, kind, input.PostId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a comment of the caller on a live post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit action of a comment.
        /// Request Flow: {Kind}InteractionController.UpdatePostComment() -> PostInteractionService.UpdateCommentAsync() -> IPostInteractionRepository.UpdateCommentAsync().
        /// Validation Details: PostCommentUpdateDTOValidator ran before the action (the comment identifier and text); the request must carry a user.
        /// Business Logic: Only the author may change a comment; a comment that is not a live one of a live post of the parish and kind is not found; maps the
        /// procedure outcome (MapRefusal).
        /// Repository Interaction: Calls IPostInteractionRepository.UpdateCommentAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Forbidden (not the author); InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The comment identifier and text.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateCommentAsync(PostKind kind, PostCommentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = (PostSaveStatus)(await repository.UpdateCommentAsync(kind, input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == PostSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapRefusal(status, false);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.UpdatePostCommentFailed, input.Id, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a comment on a live post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a comment.
        /// Request Flow: {Kind}InteractionController.DeletePostComment() -> PostInteractionService.DeleteCommentAsync() -> IPostInteractionRepository.DeleteCommentAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: The author, the Admin or the Pastor may delete a comment (soft delete); a comment that is not a live one of a live post of the parish
        /// and kind is not found; maps the procedure outcome (MapRefusal, the delete text).
        /// Repository Interaction: Calls IPostInteractionRepository.DeleteCommentAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; Forbidden (not the author, the Admin or the Pastor);
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The comment identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteCommentAsync(PostKind kind, int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = id > 0 ? (PostSaveStatus)(await repository.DeleteCommentAsync(kind, id)).Result : PostSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == PostSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status, true);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeletePostCommentFailed, id, kind, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Removes the caller's reaction to a live post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Undo a like or dislike.
        /// Request Flow: {Kind}InteractionController.DeletePostReaction() -> PostInteractionService.DeleteReactionAsync() -> IPostInteractionRepository.ClearReactionAsync().
        /// Validation Details: A non-positive post is not found without a database call; the request must carry a user.
        /// Business Logic: Removes only the caller's reaction; a post that is not a live one of the parish and kind is not found; maps the procedure outcome
        /// (MapRefusal).
        /// Repository Interaction: Calls IPostInteractionRepository.ClearReactionAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="postId">The post.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteReactionAsync(PostKind kind, int postId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = postId > 0 ? (PostSaveStatus)(await repository.ClearReactionAsync(kind, postId)).Result : PostSaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == PostSaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapRefusal(status, true);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeletePostReactionFailed, userContext.UserId, kind, postId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_PostComment_Manage or Parish.usp_PostReaction_Manage to its status code and catalog message; a refused author
        /// check answers the update text or, for a delete, the delete text.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <param name="deleting">True when the outcome is that of a delete (the comment delete lets the Admin and the Pastor in as well).</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapRefusal(PostSaveStatus status, bool deleting)
        {
            return status switch
            {
                PostSaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                PostSaveStatus.NotAuthor => (ErrorCodes.Forbidden, deleting ? ParishMessages.PostCommentCannotDelete : ParishMessages.PostCommentNotAuthor),
                PostSaveStatus.Exists => (ErrorCodes.Conflict, ErrorMessages.Exist),
                PostSaveStatus.CategoryInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.PostCategoryInvalid),
                PostSaveStatus.TagInvalid => (ErrorCodes.UnprocessableEntity, ParishMessages.PostTagInvalid),
                PostSaveStatus.ImageNotAllowed => (ErrorCodes.UnprocessableEntity, ParishMessages.PostImageNotAllowed),
                PostSaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
