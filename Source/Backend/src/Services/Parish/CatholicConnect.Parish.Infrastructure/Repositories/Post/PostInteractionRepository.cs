namespace CatholicConnect.Parish.Infrastructure.Repositories.Post
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPostInteractionRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_PostComment_Manage and Parish.usp_PostReaction_Manage through IDapperHandler with the parish and the user of UserContextData (and the
    ///   role for the comments) and the kind of the controller on every action (the procedures scope every action to a live post of the parish and kind); only
    ///   Result DTOs leave this layer.
    /// </summary>
    public class PostInteractionRepository(IDapperHandler dapperHandler, UserContextData userContext): IPostInteractionRepository
    {
        #region POST Methods

        /// <summary>
        /// Adds a comment of the caller to a live post of the kind in the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The comment box of a post (published at once, decision P59).
        /// Request Flow: IPostInteractionService.AddCommentAsync() -> IPostInteractionRepository.AddCommentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId as the author (CreatedBy); a post that is not a live one of the parish and kind is not found.
        /// Repository Interaction: Runs StoredProcedure.PostCommentManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or PostSaveStatus.NotFound.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the comment.</param>
        /// <returns>The outcome.</returns>
        public async Task<PostOutcomeResult> AddCommentAsync(PostKind kind, PostCommentDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, kind);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Post.PostId, input.PostId, DbType.Int32);
            parameters.Add(Params.Post.Comment, input.Comment, DbType.String, size: PostLimits.CommentMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<PostOutcomeResult>(StoredProcedure.PostCommentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Sets the caller's like or dislike of a live post of the kind in the signed-in user's parish, replacing the previous one.
        /// </summary>
        /// <remarks>
        /// Purpose: The like and dislike buttons of a post.
        /// Request Flow: IPostInteractionService.SaveReactionAsync() -> IPostInteractionRepository.SetReactionAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: One reaction per user and post: the procedure updates the caller's row or inserts it under a lock (the legacy upsert could change every
        /// like of a user); a post that is not a live one of the parish and kind is not found.
        /// Repository Interaction: Runs StoredProcedure.PostReactionManage with ActionId DefaultNumber.One (set) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: PostSaveStatus.Done or NotFound.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the reaction.</param>
        /// <returns>The outcome.</returns>
        public async Task<PostOutcomeResult> SetReactionAsync(PostKind kind, PostReactionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.One, kind);
            parameters.Add(Params.Post.PostId, input.PostId, DbType.Int32);
            parameters.Add(Params.Post.IsLike, input.IsLike, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<PostOutcomeResult>(StoredProcedure.PostReactionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a comment of the caller on a live post of the kind in the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit action of a comment.
        /// Request Flow: IPostInteractionService.UpdateCommentAsync() -> IPostInteractionRepository.UpdateCommentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the procedure stamps UpdatedBy with it and refuses a caller who is not the author); a
        /// comment that is not a live one of a live post of the parish and kind is not found.
        /// Repository Interaction: Runs StoredProcedure.PostCommentManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: PostSaveStatus.Done, NotFound or NotAuthor.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The comment identifier and text.</param>
        /// <returns>The outcome.</returns>
        public async Task<PostOutcomeResult> UpdateCommentAsync(PostKind kind, PostCommentUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = Scope(DefaultNumber.Two, kind);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Post.Comment, input.Comment, DbType.String, size: PostLimits.CommentMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<PostOutcomeResult>(StoredProcedure.PostCommentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a comment on a live post of the kind in the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of a comment.
        /// Request Flow: IPostInteractionService.DeleteCommentAsync() -> IPostInteractionRepository.DeleteCommentAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish, UserContextData.UserId and UserContextData.RoleId (the procedure lets the author, the Admin and the Pastor delete,
        /// and stamps UpdatedBy); a comment that is not a live one of a live post of the parish and kind is not found.
        /// Repository Interaction: Runs StoredProcedure.PostCommentManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: PostSaveStatus.Done, NotFound or NotAuthor.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The comment identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<PostOutcomeResult> DeleteCommentAsync(PostKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Three, kind);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PostOutcomeResult>(StoredProcedure.PostCommentManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Removes the caller's reaction to a live post of the kind in the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Undo a like or dislike.
        /// Request Flow: IPostInteractionService.DeleteReactionAsync() -> IPostInteractionRepository.ClearReactionAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Removes only the caller's row; a post that is not a live one of the parish and kind is not found.
        /// Repository Interaction: Runs StoredProcedure.PostReactionManage with ActionId DefaultNumber.Two (clear) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: PostSaveStatus.Done or NotFound.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="postId">The post.</param>
        /// <returns>The outcome.</returns>
        public async Task<PostOutcomeResult> ClearReactionAsync(PostKind kind, int postId)
        {
            var parameters = Scope(DefaultNumber.Two, kind);
            parameters.Add(Params.Post.PostId, postId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PostOutcomeResult>(StoredProcedure.PostReactionManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish and the user of the token, and the kind of the controller (the parameters both procedures
        /// take; the comment calls add the role).
        /// </summary>
        /// <param name="action">The ActionId.</param>
        /// <param name="kind">The post kind.</param>
        /// <returns>The parameter set.</returns>
        public DynamicParameters Scope(DefaultNumber action, PostKind kind)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)action, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Post.Kind, (byte)kind, DbType.Byte);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            return parameters;
        }

        #endregion Helpers
    }
}
