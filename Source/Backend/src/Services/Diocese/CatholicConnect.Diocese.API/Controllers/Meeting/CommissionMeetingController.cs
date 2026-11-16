namespace CatholicConnect.Diocese.API.Controllers.Meeting
{
    /// <summary>
    /// API controller for the minutes of meeting of the commissions of the signed-in user's diocese in the Diocese microservice. It serves the shared actions of MeetingControllerBase for the
    /// ministry kind Commission and is guarded by the right on the "Commissions" menu feature, so only a person who may work with a commission may work with its minutes.
    /// Service Responsibility:
    /// - IMeetingService applies the business rules for the kind Commission and returns ResultArgs; every action is limited to the user's diocese.
    /// </summary>
    [FeatureAccess(DioceseFeature.Commissions)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Meeting.CommissionControllerDescription)]
    public class CommissionMeetingController(IMeetingService service): MeetingControllerBase(service)
    {
        /// <summary>
        /// Gets the kind of ministry this controller serves: Commission.
        /// </summary>
        protected override MinistryKind Kind => MinistryKind.Commission;
    }
}
