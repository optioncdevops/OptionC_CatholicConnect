namespace CatholicConnect.Diocese.API.Controllers.Meeting
{
    /// <summary>
    /// API controller for the minutes of meeting of the associations of the signed-in user's diocese in the Diocese microservice. It serves the shared actions of MeetingControllerBase for the
    /// ministry kind Association and is guarded by the right on the "Associations" menu feature, so only a person who may work with a association may work with its minutes.
    /// Service Responsibility:
    /// - IMeetingService applies the business rules for the kind Association and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [FeatureAccess(DioceseFeature.Associations)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Meeting.AssociationControllerDescription)]
    public class AssociationMeetingController(IMeetingService service): MeetingControllerBase(service)
    {
        /// <summary>
        /// Gets the kind of ministry this controller serves: Association.
        /// </summary>
        protected override MinistryKind Kind => MinistryKind.Association;
    }
}
