namespace CatholicConnect.Parish.Infrastructure.Repositories.Post
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPostRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Post_Manage through IDapperHandler with the parish, the user and the role of UserContextData and the kind of the controller on every
    ///   action (the procedure scopes every action to the parish and kind); the tags travel as Parish.PostTagType on the add and the update; the file names come
    ///   from the service, which stored the image; only Result DTOs leave this layer.
    /// </summary>
    public class PostRepository(IDapperHandler dapperHandler, UserContextData userContext): IPostRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the live posts of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Blogs or Forums list.
        /// Request Flow: IPostService.GetPostsAsync() -> IPostRepository.GetListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: The live posts of the parish and kind, filtered by the category and the tag when given; the search (the prefix of the title), the
        /// paging and the sort (postDate latest first by default, or title) are passed as given; the page and the total count come in one round trip.
        /// Repository Interaction: Runs StoredProcedure.PostManage with ActionId DefaultNumber.Five (list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PostListResult.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="query">The paging, search, sort values and the optional category and tag.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PostListResult>> GetListAsync(PostKind kind, PostQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = Scope(DefaultNumber.Five, kind);
            parameters.Add(Params.Post.CategoryId, query.CategoryId, DbType.Int32);
            parameters.Add(Params.Post.TagId, query.TagId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PostManage, parameters, async grid => new PagedResult<PostListResult>
            {
                Items = [.. await grid.ReadAsync<PostListResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one live post of the kind with its tags and live comments.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the view and the edit form of a post.
        /// Request Flow: IPostService.GetPostAsync() -> IPostRepository.GetByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A post of another parish or kind, or a deleted one, has no result set; the caller's reaction and, per comment, whether the caller may
        /// change (the author) or delete (the author, the Admin or the Pastor) it come from the user and the role passed.
        /// Repository Interaction: Runs StoredProcedure.PostManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync (the
        /// post, its tags, its comments).
        /// Response Details: The post with its tags and comments, or null.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>The post, or null.</returns>
        public async Task<PostResult?> GetByIdAsync(PostKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Four, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var post = await dapperHandler.QueryMultipleAsync(StoredProcedure.PostManage, parameters, async grid =>
            {
                if (grid.IsConsumed)
                {
                    return null;
                }

                var row = await grid.ReadFirstOrDefaultAsync<PostResult>();
                row?.Tags = [.. await grid.ReadAsync<LookupResult>()];
                row?.Comments = [.. await grid.ReadAsync<PostCommentResult>()];
                return row;
            }, CommandType.StoredProcedure);
            return post;
        }

        /// <summary>
        /// Reads the categories and the tags of the parish with their live post counts of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Category and Tags selects of the form and the sidebar of the list.
        /// Request Flow: IPostService.GetOptionsAsync() -> IPostRepository.GetOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The Data Acquisition lists of the parish (two short lists, unpaged), each entry with its number of live posts of the kind.
        /// Repository Interaction: Runs StoredProcedure.PostManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The categories and the tags.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <returns>The categories and the tags.</returns>
        public async Task<PostOptionsResult> GetOptionsAsync(PostKind kind)
        {
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.PostManage, Scope(DefaultNumber.Six, kind), async grid => new PostOptionsResult
            {
                Categories = [.. await grid.ReadAsync<PostLookupResult>()],
                Tags = [.. await grid.ReadAsync<PostLookupResult>()]
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the file names of the image of a live post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the image of a post; the browser never receives the stored name or a path.
        /// Request Flow: IPostService.GetImageAsync() -> IPostRepository.GetImageFileAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A post without an image, of another parish or kind, or a deleted one, has no row.
        /// Repository Interaction: Runs StoredProcedure.PostManage with ActionId DefaultNumber.Seven (image file) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file names, or null.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>The file names, or null.</returns>
        public async Task<PostFileResult?> GetImageFileAsync(PostKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Seven, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var file = await dapperHandler.QueryFirstOrDefaultAsync<PostFileResult>(StoredProcedure.PostManage, parameters, CommandType.StoredProcedure);
            return file;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a post of the kind written by the caller to the signed-in user's parish, with its stored image when one was sent.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form, after the service stored the image.
        /// Request Flow: IPostService.AddPostAsync() -> IPostRepository.AddAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId as the author (CreatedBy); the procedure checks the parish, the category and the tags of
        /// the parish, refuses an image on a forum post and a title that exists for the kind, and writes the post and its tags in one transaction.
        /// Repository Interaction: Runs StoredProcedure.PostManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a PostSaveStatus.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form.</param>
        /// <param name="image">The stored image, or null.</param>
        /// <returns>The outcome.</returns>
        public async Task<PostSaveResult> AddAsync(PostKind kind, PostDTO input, PostFileDTO? image)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var tags = ToTagTable(input.TagIds);
            var parameters = Scope(DefaultNumber.One, kind);
            AddPostParameters(parameters, input, image);
            parameters.Add(Params.Post.Tags, tags.AsTableValuedParameter(StoredProcedure.PostTagType));
            var outcome = await dapperHandler.QuerySingleAsync<PostSaveResult>(StoredProcedure.PostManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a post of the kind in the signed-in user's parish, and replaces or removes its image.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IPostService.UpdatePostAsync() -> IPostRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the procedure stamps UpdatedBy with it); without a new image the image parameters are
        /// not sent, so the procedure keeps the current one unless RemoveImage is set; the tags are replaced in the same transaction; the procedure answers the
        /// replaced or removed image for the service to delete.
        /// Repository Interaction: Runs StoredProcedure.PostManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a PostSaveStatus and the previous image file name (null when kept).
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="input">The form with the identifier.</param>
        /// <param name="image">The new stored image, or null to keep (or remove) the current one.</param>
        /// <returns>The outcome and the replaced image.</returns>
        public async Task<PostSaveResult> UpdateAsync(PostKind kind, PostUpdateDTO input, PostFileDTO? image)
        {
            ArgumentNullException.ThrowIfNull(input);
            using var tags = ToTagTable(input.TagIds);
            var parameters = Scope(DefaultNumber.Two, kind);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            AddPostParameters(parameters, input, image);
            parameters.Add(Params.Post.RemoveImage, input.RemoveImage, DbType.Boolean);
            parameters.Add(Params.Post.Tags, tags.AsTableValuedParameter(StoredProcedure.PostTagType));
            var outcome = await dapperHandler.QuerySingleAsync<PostSaveResult>(StoredProcedure.PostManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a post of the kind in the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list and the view.
        /// Request Flow: IPostService.DeletePostAsync() -> IPostRepository.DeleteAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes the parish and UserContextData.UserId (the procedure stamps UpdatedBy with it); the image is kept with the soft-deleted row.
        /// Repository Interaction: Runs StoredProcedure.PostManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a PostSaveStatus.
        /// </remarks>
        /// <param name="kind">The post kind.</param>
        /// <param name="id">The post identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<PostOutcomeResult> DeleteAsync(PostKind kind, int id)
        {
            var parameters = Scope(DefaultNumber.Three, kind);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<PostOutcomeResult>(StoredProcedure.PostManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Starts the parameter set of a call: the action, the parish, the user and the role of the token, and the kind of the controller.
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
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            return parameters;
        }

        /// <summary>
        /// Builds the table-valued parameter of the tags of a post (Parish.PostTagType; each tag once).
        /// </summary>
        /// <param name="tagIds">The tags.</param>
        /// <returns>The table to pass as StoredProcedure.PostTagType.</returns>
        public static DataTable ToTagTable(IEnumerable<int> tagIds)
        {
            ArgumentNullException.ThrowIfNull(tagIds);
            var table = new DataTable();
            table.Columns.Add(nameof(PostQueryDTO.TagId), typeof(int));
            foreach (int tagId in tagIds.Distinct())
            {
                table.Rows.Add(tagId);
            }

            return table;
        }

        /// <summary>
        /// Adds the columns an add and an update share: the title, the date, the content, the media link, the category, the status, and the new image when one
        /// was stored.
        /// </summary>
        /// <param name="parameters">The parameter set of the call.</param>
        /// <param name="input">The form.</param>
        /// <param name="image">The stored image, or null.</param>
        public static void AddPostParameters(DynamicParameters parameters, PostDTO input, PostFileDTO? image)
        {
            ArgumentNullException.ThrowIfNull(parameters);
            ArgumentNullException.ThrowIfNull(input);
            parameters.Add(Params.Post.Title, input.Title, DbType.String, size: PostLimits.TitleMaxLength);
            parameters.Add(Params.Post.PostDate, input.PostDate, DbType.Date);
            parameters.Add(Params.Post.Content, input.Content, DbType.String, size: PostLimits.UnboundedTextSize);
            parameters.Add(Params.Post.MediaLink, input.MediaLink, DbType.String, size: PostLimits.MediaLinkMaxLength);
            parameters.Add(Params.Post.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.IsActive, input.IsActive, DbType.Boolean);
            if (image is not null)
            {
                parameters.Add(Params.Post.ImageOriginalName, image.OriginalFileName, DbType.String, size: PostLimits.OriginalFileNameMaxLength);
                parameters.Add(Params.Post.ImageStoredName, image.StoredFileName, DbType.String, size: PostLimits.StoredFileNameMaxLength);
            }
        }

        #endregion Helpers
    }
}
