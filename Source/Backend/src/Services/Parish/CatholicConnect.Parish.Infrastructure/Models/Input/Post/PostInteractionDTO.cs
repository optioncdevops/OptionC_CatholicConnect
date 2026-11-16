namespace CatholicConnect.Parish.Infrastructure.Models.Input.Post
{
    /// <summary>
    /// The field every comment save sends (add and update): the comment text. The author is the token's.
    /// </summary>
    public class PostCommentBaseDTO
    {
        /// <summary>Gets or sets the comment (required, at most 500 characters).</summary>
        public string Comment { get; set; } = string.Empty;
    }

    /// <summary>
    /// Input DTO to add a comment to a live post of the parish and kind (published at once, decision P59). Bound from the JSON body of the SavePostComment action
    /// of BlogInteractionController and ForumInteractionController.
    /// </summary>
    public class PostCommentDTO: PostCommentBaseDTO
    {
        /// <summary>Gets or sets the post the comment is added to.</summary>
        public int PostId { get; set; }
    }

    /// <summary>
    /// Input DTO to change a comment; only its author may. Bound from the JSON body of the UpdatePostComment action of BlogInteractionController and
    /// ForumInteractionController.
    /// </summary>
    public class PostCommentUpdateDTO: PostCommentBaseDTO
    {
        /// <summary>Gets or sets the identifier of the comment to change.</summary>
        public int Id { get; set; }
    }

    /// <summary>
    /// Input DTO to set the caller's like or dislike of a live post of the parish and kind, replacing the previous one. Bound from the JSON body of the
    /// SavePostReaction action of BlogInteractionController and ForumInteractionController.
    /// </summary>
    public class PostReactionDTO
    {
        /// <summary>Gets or sets the post the reaction is about.</summary>
        public int PostId { get; set; }

        /// <summary>Gets or sets a value indicating whether the reaction is a like (true) or a dislike (false).</summary>
        public bool IsLike { get; set; }
    }
}
