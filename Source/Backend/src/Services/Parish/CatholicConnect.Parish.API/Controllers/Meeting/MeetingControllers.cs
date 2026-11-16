namespace CatholicConnect.Parish.API.Controllers.Meeting
{
    /// <summary>
    /// API controller for the minutes of meeting of the councils of the Parish microservice (the Council page's right, feature 40): the actions of
    /// MeetingControllerBase with the council kind.
    /// </summary>
    /// <param name="service">The meeting service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Councils)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Meeting.CouncilDescription)]
    public class CouncilMeetingController(IMeetingService service): MeetingControllerBase(service, MinistryKind.Council)
    {
    }

    /// <summary>
    /// API controller for the minutes of meeting of the associations of the Parish microservice (the Associations page's right, feature 42): the actions of
    /// MeetingControllerBase with the association kind.
    /// </summary>
    /// <param name="service">The meeting service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Associations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Meeting.AssociationDescription)]
    public class AssociationMeetingController(IMeetingService service): MeetingControllerBase(service, MinistryKind.Association)
    {
    }

    /// <summary>
    /// API controller for the minutes of meeting of the communities of the Parish microservice (the Communities page's right, feature 43): the actions of
    /// MeetingControllerBase with the community kind.
    /// </summary>
    /// <param name="service">The meeting service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Communities)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Meeting.CommunityDescription)]
    public class CommunityMeetingController(IMeetingService service): MeetingControllerBase(service, MinistryKind.Community)
    {
    }
}
