namespace CatholicConnect.Parish.API.Controllers.Post
{
    /// <summary>
    /// API controller for the comments and likes of the blogs of the Parish microservice (menu "Blogs", feature 109, Read Only is enough): the actions of
    /// PostInteractionControllerBase with the blog kind.
    /// </summary>
    /// <param name="service">The post interaction service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Blogs, ReadIsEnough = true)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.PostInteraction.BlogDescription)]
    public class BlogInteractionController(IPostInteractionService service): PostInteractionControllerBase(service, PostKind.Blog)
    {
    }

    /// <summary>
    /// API controller for the comments and likes of the forums of the Parish microservice (menu "Forums", feature 110, Read Only is enough): the actions of
    /// PostInteractionControllerBase with the forum kind.
    /// </summary>
    /// <param name="service">The post interaction service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Forums, ReadIsEnough = true)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.PostInteraction.ForumDescription)]
    public class ForumInteractionController(IPostInteractionService service): PostInteractionControllerBase(service, PostKind.Forum)
    {
    }
}
