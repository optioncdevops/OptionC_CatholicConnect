namespace CatholicConnect.Parish.API.Controllers.Ministry
{
    /// <summary>
    /// API controller for the councils of the Parish microservice (menu Council, feature 40): the actions of MinistryControllerBase with the council kind.
    /// </summary>
    /// <param name="service">The ministry service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Councils)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Ministry.CouncilDescription)]
    public class CouncilController(IMinistryService service): MinistryControllerBase(service, MinistryKind.Council)
    {
    }

    /// <summary>
    /// API controller for the associations of the Parish microservice (menu Associations, feature 42): the actions of MinistryControllerBase with the association
    /// kind.
    /// </summary>
    /// <param name="service">The ministry service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Associations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Ministry.AssociationDescription)]
    public class AssociationController(IMinistryService service): MinistryControllerBase(service, MinistryKind.Association)
    {
    }

    /// <summary>
    /// API controller for the communities of the Parish microservice (menu Communities, feature 43): the actions of MinistryControllerBase with the community kind.
    /// </summary>
    /// <param name="service">The ministry service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.Communities)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.Ministry.CommunityDescription)]
    public class CommunityController(IMinistryService service): MinistryControllerBase(service, MinistryKind.Community)
    {
    }
}
