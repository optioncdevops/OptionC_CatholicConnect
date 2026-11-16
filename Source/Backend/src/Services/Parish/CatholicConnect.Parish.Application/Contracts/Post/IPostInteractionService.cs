namespace CatholicConnect.Parish.Application.Contracts.Post
{
    /// <summary>
    /// Business operations of the comments and reactions of the blog and forum posts of the parish (decision P59): a comment is published at once, its author
    /// changes it, its author, the Admin or the Pastor deletes it; one like or dislike per user and post. The kind is the controller's.
    /// </summary>
    public interface IPostInteractionService
    {
        #region POST Methods

        /// <summary>Adds a comment of the caller to a live post of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the comment.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddCommentAsync(PostKind kind, PostCommentDTO input);

        /// <summary>Sets the caller's like or dislike of a live post of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The post and the reaction.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveReactionAsync(PostKind kind, PostReactionDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Changes a comment of the caller on a live post of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The comment identifier and text.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateCommentAsync(PostKind kind, PostCommentUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a comment on a live post of the kind (the author, the Admin or the Pastor).</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The comment identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteCommentAsync(PostKind kind, int id);

        /// <summary>Removes the caller's reaction to a live post of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="postId">The post.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteReactionAsync(PostKind kind, int postId);

        #endregion DELETE Methods
    }
}
