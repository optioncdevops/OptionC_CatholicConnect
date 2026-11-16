namespace CatholicConnect.Diocese.API.Controllers.Activity
{
    /// <summary>
    /// API controller for the activities of the communities of the signed-in user's diocese in the Diocese microservice. It serves the shared actions of ActivityControllerBase for the owner
    /// kind Community and is guarded by the right on the "Communities" menu feature, so only a person who may work with a community may work with its activities.
    /// Service Responsibility:
    /// - IActivityService applies the business rules for the kind Community and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [FeatureAccess(DioceseFeature.Communities)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Activity.CommunityControllerDescription)]
    public class CommunityActivityController(IActivityService service): ActivityControllerBase(service)
    {
        /// <summary>
        /// Gets the kind of owner this controller serves: Community.
        /// </summary>
        protected override ActivityOwnerKind OwnerKind => ActivityOwnerKind.Community;
    }
}
