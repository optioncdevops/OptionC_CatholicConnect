namespace CatholicConnect.Parish.Infrastructure.Models.Input.Post
{
    /// <summary>
    /// The kind of a post (Parish.Post.Kind); the controller fixes it.
    /// </summary>
    public enum PostKind: byte
    {
        /// <summary>A blog post (menu "Blogs"); it may carry an image.</summary>
        Blog = 1,

        /// <summary>A forum post (menu "Forums"); it never carries an image.</summary>
        Forum = 2
    }

    /// <summary>
    /// Input DTO to add a blog or forum post of the parish: the title (unique for the kind in the parish), the date, the content, the media link, the category,
    /// the status, the tags and the image of a blog post. The kind is the controller's, the parish and the author the token's. Bound from the multipart form of
    /// the SavePost action of BlogController and ForumController.
    /// </summary>
    public class PostDTO
    {
        /// <summary>Gets or sets the title (required, at most 100 characters, unique for the kind in the parish).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of the post (required).</summary>
        public DateTime? PostDate { get; set; }

        /// <summary>Gets or sets the content (required, at most 5,000 characters).</summary>
        public string Content { get; set; } = string.Empty;

        /// <summary>Gets or sets the media link, an absolute http or https address of at most 250 characters, or null.</summary>
        public string? MediaLink { get; set; }

        /// <summary>Gets or sets the category (Parish.PostCategory.Id of the parish, required).</summary>
        public int CategoryId { get; set; }

        /// <summary>Gets or sets a value indicating whether the post is active.</summary>
        public bool IsActive { get; set; }

        /// <summary>Gets or sets the tags (Parish.PostTag.Id of the parish): at most twenty, each once.</summary>
        public List<int> TagIds { get; set; } = [];

        /// <summary>Gets or sets the image of a blog post: a JPEG or PNG image of at most 2 MB, or null (a forum post never has one; on an update none keeps the current one).</summary>
        public IFormFile? Image { get; set; }
    }

    /// <summary>
    /// Input DTO to update a blog or forum post of the parish: the fields of an add, the identifier and the image removal. Bound from the multipart form of the
    /// UpdatePost action of BlogController and ForumController.
    /// </summary>
    public class PostUpdateDTO: PostDTO
    {
        /// <summary>Gets or sets the identifier of the post to update.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets a value indicating whether the current image is removed (a new image wins over the removal).</summary>
        public bool RemoveImage { get; set; }
    }

    /// <summary>
    /// Query of the posts of one kind: the shared paging, search (the prefix of the title) and sort (postDate, the default and latest first, or title), and an
    /// optional category and tag. Bound from the query string of the GetPosts action of BlogController and ForumController.
    /// </summary>
    public class PostQueryDTO: PagedQueryDTO
    {
        /// <summary>Gets or sets the category the list is filtered by, or null for every category.</summary>
        public int? CategoryId { get; set; }

        /// <summary>Gets or sets the tag the list is filtered by, or null for every tag.</summary>
        public int? TagId { get; set; }
    }

    /// <summary>
    /// The file names the service sends after it stored the image of a blog post: the client's file name (shown only) and the server's file name under the post
    /// folder.
    /// </summary>
    public class PostFileDTO
    {
        /// <summary>Gets or sets the client's file name (without a path, at most 255 characters).</summary>
        public string OriginalFileName { get; set; } = string.Empty;

        /// <summary>Gets or sets the file name the server chose under the post folder.</summary>
        public string StoredFileName { get; set; } = string.Empty;
    }
}
