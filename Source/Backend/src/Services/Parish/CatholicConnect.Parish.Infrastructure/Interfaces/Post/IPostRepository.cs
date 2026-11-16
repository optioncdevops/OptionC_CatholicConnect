namespace CatholicConnect.Parish.Infrastructure.Interfaces.Post
{
    /// <summary>
    /// Data access of the blog and forum posts (Parish.usp_Post_Manage) for the signed-in user's parish, user and role and the kind of the controller.
    /// </summary>
    public interface IPostRepository
    {
        #region GET Methods

        /// <summary>Reads one page of the live posts of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="query">The paging, search, sort values and the optional category and tag.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<PostListResult>> GetListAsync(PostKind kind, PostQueryDTO query);

        /// <summary>Reads one live post of the kind with its tags and live comments.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>The post, or null.</returns>
        Task<PostResult?> GetByIdAsync(PostKind kind, int id);

        /// <summary>Reads the categories and the tags of the parish with their live post counts of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <returns>The categories and the tags.</returns>
        Task<PostOptionsResult> GetOptionsAsync(PostKind kind);

        /// <summary>Reads the file names of the image of a live post of the kind.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>The file names, or null.</returns>
        Task<PostFileResult?> GetImageFileAsync(PostKind kind, int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>Adds a post of the kind written by the caller, with its stored image when one was sent.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form.</param>
        /// <param name="image">The stored image, or null.</param>
        /// <returns>The outcome.</returns>
        Task<PostSaveResult> AddAsync(PostKind kind, PostDTO input, PostFileDTO? image);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>Updates a post of the kind, and replaces or removes its image.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="image">The new stored image, or null to keep (or remove) the current one.</param>
        /// <returns>The outcome and the replaced image.</returns>
        Task<PostSaveResult> UpdateAsync(PostKind kind, PostUpdateDTO input, PostFileDTO? image);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>Deletes (soft delete) a post of the kind; its image is kept with the row.</summary>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>The outcome.</returns>
        Task<PostOutcomeResult> DeleteAsync(PostKind kind, int id);

        #endregion DELETE Methods
    }
}
