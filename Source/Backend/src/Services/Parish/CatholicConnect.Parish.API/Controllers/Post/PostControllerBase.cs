namespace CatholicConnect.Parish.API.Controllers.Post
{
    /// <summary>
    /// The shared actions of the post controllers of the Parish microservice (the blogs and the forums of the parish, decision P59): the posts with their
    /// category, tags, media link and, for a blog, an image stored under the service file root and served through these controllers only. Each derived controller
    /// fixes the post kind and carries the menu feature of its page, so the right of that page is checked on the server: Read Only may read, Read/Write may also
    /// change.
    /// Service Responsibility:
    /// - IPostService applies the business rules, checks and stores the images and returns ResultArgs; the parish, the user and the role are the token's, the
    ///   kind the controller's.
    /// </summary>
    /// <param name="service">The post service.</param>
    /// <param name="kind">The post kind of the derived controller.</param>
    public abstract class PostControllerBase(IPostService service, PostKind kind): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the posts of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The Blogs or Forums list (server-side paging, search, sort, the optional category and tag).
        /// Request Flow: Client API GET -> {Kind}Controller.GetPosts() -> IPostService.GetPostsAsync() -> Database.
        /// Validation Details: PostQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostService.GetPostsAsync() with the post kind.
        /// Response Details: Standard ResultArgs holding a PagedResult of PostListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the optional category and tag.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPosts)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Post.GetPostsSummary, Description = ParishSwaggerOperationDocs.Post.GetPostsDescription)]
        public async Task<IActionResult> GetPosts([FromQuery] PostQueryDTO query)
        {
            return ApiResultArgs(await service.GetPostsAsync(kind, query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one post of the kind with its tags and comments.
        /// </summary>
        /// <remarks>
        /// Purpose: The view and the edit form of a post.
        /// Request Flow: Client API GET -> {Kind}Controller.GetPost() -> IPostService.GetPostAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostService.GetPostAsync() with the post kind.
        /// Response Details: Standard ResultArgs holding PostResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The post identifier.</param>
        /// <returns>The post.</returns>
        /// <response code="200">The post.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="404">No such post of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPost)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Post.GetPostSummary, Description = ParishSwaggerOperationDocs.Post.GetPostDescription)]
        public async Task<IActionResult> GetPost([FromQuery] int id)
        {
            return ApiResultArgs(await service.GetPostAsync(kind, id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the categories and the tags of the parish with their post counts of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The Category and Tags selects of the form and the sidebar of the list.
        /// Request Flow: Client API GET -> {Kind}Controller.GetPostOptions() -> IPostService.GetOptionsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostService.GetOptionsAsync() with the post kind.
        /// Response Details: Standard ResultArgs holding PostOptionsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The categories and the tags.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPostOptions)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Post.GetPostOptionsSummary, Description = ParishSwaggerOperationDocs.Post.GetPostOptionsDescription)]
        public async Task<IActionResult> GetPostOptions()
        {
            return ApiResultArgs(await service.GetOptionsAsync(kind), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the image of a post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: Show the image of a blog post; the browser never receives a file path.
        /// Request Flow: Client API GET -> {Kind}Controller.GetPostImage() -> IPostService.GetImageAsync() -> Database and file folder.
        /// Validation Details: FeatureAccessFilter checks the right on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostService.GetImageAsync() with the post kind.
        /// Response Details: The image (image/jpeg or image/png) with status 200, or the ResultArgs envelope with 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The post identifier.</param>
        /// <returns>The image.</returns>
        /// <response code="200">The image.</response>
        /// <response code="403">No right on the page.</response>
        /// <response code="404">No such post of the kind in the parish, no image, or its file is missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPostImage)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Post.GetPostImageSummary, Description = ParishSwaggerOperationDocs.Post.GetPostImageDescription)]
        public async Task<IActionResult> GetPostImage([FromQuery] int id)
        {
            return ApiFileResultArgs(await service.GetImageAsync(kind, id), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a post of the kind with its optional image.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: Client API POST (multipart) -> {Kind}Controller.SavePost() -> IPostService.AddPostAsync() -> File folder and Database.
        /// Validation Details: PostDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostService.AddPostAsync() with the post kind.
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the optional image.</param>
        /// <returns>The outcome and the new identifier.</returns>
        /// <response code="201">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the page.</response>
        /// <response code="404">The parish is gone.</response>
        /// <response code="409">The title exists for the kind in the parish.</response>
        /// <response code="422">An image on a forum post, the image is not a JPEG or PNG image by its content, or the category or a tag is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePost)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Post.SavePostSummary, Description = ParishSwaggerOperationDocs.Post.SavePostDescription)]
        public async Task<IActionResult> SavePost([FromForm] PostDTO input)
        {
            return ApiResultArgs(await service.AddPostAsync(kind, input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a post of the kind, and replaces or removes its image.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: Client API PUT (multipart) -> {Kind}Controller.UpdatePost() -> IPostService.UpdatePostAsync() -> File folder and Database.
        /// Validation Details: PostUpdateDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostService.UpdatePostAsync() with the post kind.
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The form with the identifier and the optional image.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Updated.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the page.</response>
        /// <response code="404">No such post of the kind in the parish.</response>
        /// <response code="409">The title exists for the kind in the parish.</response>
        /// <response code="422">An image on a forum post, the new image is not a JPEG or PNG image by its content, or the category or a tag is not of the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Parish.UpdatePost)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Post.UpdatePostSummary, Description = ParishSwaggerOperationDocs.Post.UpdatePostDescription)]
        public async Task<IActionResult> UpdatePost([FromForm] PostUpdateDTO input)
        {
            return ApiResultArgs(await service.UpdatePostAsync(kind, input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a post of the kind.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list and the view.
        /// Request Flow: Client API DELETE -> {Kind}Controller.DeletePost() -> IPostService.DeletePostAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on the page.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IPostService.DeletePostAsync() with the post kind.
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The post identifier.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Deleted.</response>
        /// <response code="403">No Read/Write right on the page.</response>
        /// <response code="404">No such post of the kind in the parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [ActionName(ApiActionName.Parish.DeletePost)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.Post.DeletePostSummary, Description = ParishSwaggerOperationDocs.Post.DeletePostDescription)]
        public async Task<IActionResult> DeletePost([FromQuery] int id)
        {
            return ApiResultArgs(await service.DeletePostAsync(kind, id), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
