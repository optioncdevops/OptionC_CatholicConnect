namespace CatholicConnect.Parish.Application.Contracts.Post
{
    /// <summary>
    /// Business operations of the blog and forum posts of the parish (decision P59): the list, one post with its tags and comments, the categories and tags with
    /// their post counts, the image of a blog post served from the service file root, and the add, update and delete of a post; the kind is the controller's.
    /// </summary>
    public interface IPostService
    {
        #region GET Methods

        /// <summary>Returns one page of the live posts of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="query">The paging, search, sort values and the optional category and tag.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetPostsAsync(PostKind kind, PostQueryDTO query);

        /// <summary>Returns one live post of the kind with its tags and comments.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>ResultArgs containing the post.</returns>
        Task<ResultArgs> GetPostAsync(PostKind kind, int id);

        /// <summary>Returns the categories and the tags of the parish with their post counts of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>ResultArgs containing the categories and the tags.</returns>
        Task<ResultArgs> GetOptionsAsync(PostKind kind);

        /// <summary>Returns the image of a live post of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>ResultArgs containing the image.</returns>
        Task<ResultArgs> GetImageAsync(PostKind kind, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Stores the image of a blog post when one is uploaded and adds a post of the kind written by the caller.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form with the optional image.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddPostAsync(PostKind kind, PostDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a post of the kind, and replaces or removes its image.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form with the identifier and the optional image.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdatePostAsync(PostKind kind, PostUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes a post of the kind; its image is kept with the row.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeletePostAsync(PostKind kind, int id);

        #endregion DELETE Methods
    }
}
