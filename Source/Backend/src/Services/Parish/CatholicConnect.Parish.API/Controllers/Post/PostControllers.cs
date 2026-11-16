namespace CatholicConnect.Parish.API.Controllers.Post
{
    /// <summary>
    /// API controller for the blogs of the Parish microservice (menu "Blogs", feature 109): the actions of PostControllerBase with the blog kind; a blog post may
    /// carry an image.
    /// </summary>
    /// <param name="service">The post service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Blogs)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Post.BlogDescription)]
    public class BlogController(IPostService service): PostControllerBase(service, PostKind.Blog)
    {
    }

    /// <summary>
    /// API controller for the forums of the Parish microservice (menu "Forums", feature 110): the actions of PostControllerBase with the forum kind; a forum post
    /// never carries an image.
    /// </summary>
    /// <param name="service">The post service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Forums)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Post.ForumDescription)]
    public class ForumController(IPostService service): PostControllerBase(service, PostKind.Forum)
    {
    }
}
