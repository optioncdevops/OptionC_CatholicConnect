namespace CatholicConnect.Parish.API.Controllers.WorshipPlanner
{
    /// <summary>
    /// API controller for the parish-level worship teams of the Parish microservice (the Teams and Roles page's right, feature 60): the actions of
    /// WorshipTeamControllerBase with the scope of the parish (no service, whatever the request sends).
    /// </summary>
    /// <param name="service">The worship team service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.TeamsAndRoles)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.WorshipTeam.ParishDescription)]
    public class WorshipTeamController(IWorshipTeamService service): WorshipTeamControllerBase(service)
    {
        /// <summary>
        /// The scope of the parish-level teams: always null, the service the request names is ignored.
        /// </summary>
        /// <param name="serviceId">The worship service the request names (ignored).</param>
        /// <returns>Null.</returns>
        protected override int? ToScope(int? serviceId)
        {
            return null;
        }
    }

    /// <summary>
    /// API controller for the worship teams of one service of the Parish microservice (the Worship Services page's right, feature 92): the actions of
    /// WorshipTeamControllerBase with the scope of the service the request names.
    /// </summary>
    /// <param name="service">The worship team service.</param>
    [Authorize]
    [FeatureAccess(ParishFeature.WorshipServices)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.WorshipTeam.ServiceDescription)]
    public class WorshipServiceTeamController(IWorshipTeamService service): WorshipTeamControllerBase(service)
    {
        /// <summary>
        /// The scope of the teams of a service: the service the request names, or 0 when it names none (the procedure then answers not found or no rows).
        /// </summary>
        /// <param name="serviceId">The worship service the request names.</param>
        /// <returns>The worship service, or 0.</returns>
        protected override int? ToScope(int? serviceId)
        {
            return serviceId ?? 0;
        }
    }
}
