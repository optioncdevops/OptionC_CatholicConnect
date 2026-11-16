namespace CatholicConnect.Diocese.API.Controllers.Activity
{
    /// <summary>
    /// API controller for the activities of the associations of the signed-in user's diocese in the Diocese microservice. It serves the shared actions of ActivityControllerBase for the owner
    /// kind Association and is guarded by the right on the "Associations" menu feature, so only a person who may work with a association may work with its activities.
    /// Service Responsibility:
    /// - IActivityService applies the business rules for the kind Association and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [FeatureAccess(DioceseFeature.Associations)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Activity.AssociationControllerDescription)]
    public class AssociationActivityController(IActivityService service): ActivityControllerBase(service)
    {
        /// <summary>
        /// Gets the kind of owner this controller serves: Association.
        /// </summary>
        protected override ActivityOwnerKind OwnerKind => ActivityOwnerKind.Association;
    }
}
