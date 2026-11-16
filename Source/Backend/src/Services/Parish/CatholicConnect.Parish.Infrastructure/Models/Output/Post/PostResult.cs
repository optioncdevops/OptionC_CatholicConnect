namespace CatholicConnect.Parish.Infrastructure.Models.Output.Post
{
    /// <summary>
    /// The columns of a post the list and the view share.
    /// </summary>
    public class PostBaseResult
    {
        /// <summary>Gets or sets the identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the post.</summary>
        public DateTime PostDate { get; set; }

        /// <summary>Gets or sets the category.</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets the name of the category.</summary>
        public string CategoryName { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the post is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the name of the author, or null when the author is unknown.</summary>
        public string? AuthorName { get; set; }

        /// <summary>Gets or sets a value indicating whether the post has an image (read through GetPostImage).</summary>
        public bool HasImage { get; set; }

        /// <summary>Gets or sets the number of likes.</summary>
        public int LikeCount { get; set; }

        /// <summary>Gets or sets the number of dislikes.</summary>
        public int DislikeCount { get; set; }
    }

    /// <summary>
    /// One row of the post list (Parish.usp_Post_Manage ActionId 5).
    /// </summary>
    public class PostListResult: PostBaseResult
    {
        /// <summary>Gets or sets the number of live comments.</summary>
        public int CommentCount { get; set; }
    }

    /// <summary>
    /// One post for the view and the form (Parish.usp_Post_Manage ActionId 4, three result sets): the shared columns, the content, the media link, the image's
    /// file name, the caller's reaction, the tags and the live comments; the stored file name never leaves the server.
    /// </summary>
    public class PostResult: PostBaseResult
    {
        /// <summary>Gets or sets the content.</summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>Gets or sets the media link, or null.</summary>
        public string? MediaLink { get; set; }

        /// <summary>Gets or sets the client's file name of the image (shown only), or null.</summary>
        public string? ImageOriginalName { get; set; }

        /// <summary>Gets or sets the caller's reaction: 1 a like, 0 a dislike, or null for none.</summary>
        public byte? MyReaction { get; set; }

        /// <summary>Gets or sets the tags of the post: the identifier and the name of each.</summary>
        public List<LookupResult> Tags { get; set; } = [];

        /// <summary>Gets or sets the live comments, newest first.</summary>
        public List<PostCommentResult> Comments { get; set; } = [];
    }

    /// <summary>
    /// One comment of a post (the third result set of Parish.usp_Post_Manage ActionId 4).
    /// </summary>
    public class PostCommentResult
    {
        /// <summary>Gets or sets the identifier of the comment.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the comment.</summary>
        public string Comment { get; set; } = string.Empty;

        /// <summary>Gets or sets the name of the author, or null when the author is unknown.</summary>
        public string? AuthorName { get; set; }

        /// <summary>Gets or sets when the comment was written (UTC).</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Gets or sets when the comment was last changed (UTC), or null.</summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may change it (the author).</summary>
        public bool CanEdit { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller may delete it (the author, the Admin or the Pastor).</summary>
        public bool CanDelete { get; set; }
    }

    /// <summary>
    /// A category or tag of the parish with its number of live posts of the kind (the sidebar, Parish.usp_Post_Manage ActionId 6).
    /// </summary>
    public class PostLookupResult: LookupResult
    {
        /// <summary>Gets or sets the number of live posts of the kind.</summary>
        public int PostCount { get; set; }
    }

    /// <summary>
    /// The lists of the post pages (Parish.usp_Post_Manage ActionId 6, two result sets).
    /// </summary>
    public class PostOptionsResult
    {
        /// <summary>Gets or sets the categories of the parish with their post counts.</summary>
        public List<PostLookupResult> Categories { get; set; } = [];

        /// <summary>Gets or sets the tags of the parish with their post counts.</summary>
        public List<PostLookupResult> Tags { get; set; } = [];
    }

    /// <summary>
    /// The file names of the image of a post (Parish.usp_Post_Manage ActionId 7).
    /// </summary>
    public class PostFileResult
    {
        /// <summary>Gets or sets the file name under the post folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the client's file name.</summary>
        public string OriginalFileName { get; set; } = string.Empty;
    }

    /// <summary>
    /// The outcome row of the delete action (ActionId 3) of Parish.usp_Post_Manage and of every action of Parish.usp_PostComment_Manage and
    /// Parish.usp_PostReaction_Manage, and the result every outcome row carries.
    /// </summary>
    public class PostOutcomeResult
    {
        /// <summary>Gets or sets the result: the new identifier after an add (positive), 1 when done, or a PostSaveStatus.</summary>
        public int Result { get; set; }
    }

    /// <summary>
    /// The outcome row of the add (ActionId 1) and update (ActionId 2) actions of Parish.usp_Post_Manage.
    /// </summary>
    public class PostSaveResult: PostOutcomeResult
    {
        /// <summary>Gets or sets the image an update replaced or removed (the service deletes it), or null when the image is kept or the action is an add.</summary>
        public string? PreviousFileName { get; set; }
    }

    /// <summary>
    /// The result codes of Parish.usp_Post_Manage, Parish.usp_PostComment_Manage and Parish.usp_PostReaction_Manage.
    /// </summary>
    public enum PostSaveStatus
    {
        /// <summary>The parish has a live post of the kind with the title.</summary>
        Exists = -99,

        /// <summary>A forum post was sent with an image.</summary>
        ImageNotAllowed = -8,

        /// <summary>The caller may not change (not the author) or delete (not the author, the Admin or the Pastor) the comment.</summary>
        NotAuthor = -7,

        /// <summary>A tag is not one of the parish.</summary>
        TagInvalid = -6,

        /// <summary>The category is not one of the parish.</summary>
        CategoryInvalid = -5,

        /// <summary>Not found (the parish is gone, or the row is not a live post or comment of the parish and kind).</summary>
        NotFound = 0,

        /// <summary>Done.</summary>
        Done = 1
    }
}
