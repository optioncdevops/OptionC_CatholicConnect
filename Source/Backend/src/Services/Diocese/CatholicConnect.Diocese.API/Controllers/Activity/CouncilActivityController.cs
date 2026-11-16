namespace CatholicConnect.Diocese.API.Controllers.Activity
{
    /// <summary>
    /// API controller for the activities of the councils of the signed-in user's diocese in the Diocese microservice. It serves the shared actions of ActivityControllerBase for the owner
    /// kind Council and is guarded by the right on the "Council" menu feature, so only a person who may work with a council may work with its activities.
    /// Service Responsibility:
    /// - IActivityService applies the business rules for the kind Council and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [FeatureAccess(DioceseFeature.Council)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Activity.CouncilControllerDescription)]
    public class CouncilActivityController(IActivityService service): ActivityControllerBase(service)
    {
        /// <summary>
        /// Gets the kind of owner this controller serves: Council.
        /// </summary>
        protected override ActivityOwnerKind OwnerKind => ActivityOwnerKind.Council;
    }
}
