namespace CatholicConnect.Diocese.API.Controllers.Activity
{
    /// <summary>
    /// API controller for the activities of the programs of the signed-in user's diocese in the Diocese microservice. It serves the shared actions of ActivityControllerBase for the owner
    /// kind Program and is guarded by the right on the "Programs" menu feature, so only a person who may work with a program may work with its activities.
    /// Service Responsibility:
    /// - IActivityService applies the business rules for the kind Program and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [FeatureAccess(DioceseFeature.Programs)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Activity.ProgramControllerDescription)]
    public class ProgramActivityController(IActivityService service): ActivityControllerBase(service)
    {
        /// <summary>
        /// Gets the kind of owner this controller serves: Program.
        /// </summary>
        protected override ActivityOwnerKind OwnerKind => ActivityOwnerKind.Program;
    }
}
