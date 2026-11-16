namespace CatholicConnect.Parish.Infrastructure.Interfaces.Post
{
    /// <summary>
    /// Data access of the comments and reactions of the blog and forum posts (Parish.usp_PostComment_Manage and Parish.usp_PostReaction_Manage) for the
    /// signed-in user's parish, user and role and the kind of the controller.
    /// </summary>
    public interface IPostInteractionRepository
    {
        #region POST Methods

        /// <summary>Adds a comment of the caller to a live post of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the comment.</param>
        /// <returns>The outcome: the new identifier, or a PostSaveStatus.</returns>
        Task<PostOutcomeResult> AddCommentAsync(PostKind kind, PostCommentDTO input);

        /// <summary>Sets the caller's like or dislike of a live post of the kind, replacing the previous one.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the reaction.</param>
        /// <returns>The outcome.</returns>
        Task<PostOutcomeResult> SetReactionAsync(PostKind kind, PostReactionDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Changes a comment of the caller on a live post of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The comment identifier and text.</param>
        /// <returns>The outcome.</returns>
        Task<PostOutcomeResult> UpdateCommentAsync(PostKind kind, PostCommentUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes (soft delete) a comment on a live post of the kind (the author, the Admin or the Pastor).</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The comment identifier.</param>
        /// <returns>The outcome.</returns>
        Task<PostOutcomeResult> DeleteCommentAsync(PostKind kind, int id);

        /// <summary>Removes the caller's reaction to a live post of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="postId">The post.</param>
        /// <returns>The outcome.</returns>
        Task<PostOutcomeResult> ClearReactionAsync(PostKind kind, int postId);

        #endregion DELETE Methods
    }
}
