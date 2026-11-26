namespace CatholicConnect.ParishAcutis.API.Controllers.ParishAcutis
{
    /// <summary>
    /// API controller for ParishAcutis operations in the ParishAcutis microservice.
    /// Endpoints are added here as the ParishAcutis service is built.
    /// </summary>
    [Authorize]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.ParishAcutis)]
    [SwaggerTag(ParishAcutisSwaggerOperationDocs.ParishAcutisControllerDescription)]
    public class ParishAcutisController: BaseController
    {
    }
}
