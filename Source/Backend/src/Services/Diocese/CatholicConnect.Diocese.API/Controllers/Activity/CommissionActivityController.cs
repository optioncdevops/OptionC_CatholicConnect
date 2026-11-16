namespace CatholicConnect.Diocese.API.Controllers.Activity
{
    /// <summary>
    /// API controller for the activities of the commissions of the signed-in user's diocese in the Diocese microservice. It serves the shared actions of ActivityControllerBase for the owner
    /// kind Commission and is guarded by the right on the "Commissions" menu feature, so only a person who may work with a commission may work with its activities.
    /// Service Responsibility:
    /// - IActivityService applies the business rules for the kind Commission and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [FeatureAccess(DioceseFeature.Commissions)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Activity.CommissionControllerDescription)]
    public class CommissionActivityController(IActivityService service): ActivityControllerBase(service)
    {
        /// <summary>
        /// Gets the kind of owner this controller serves: Commission.
        /// </summary>
        protected override ActivityOwnerKind OwnerKind => ActivityOwnerKind.Commission;
    }
}
