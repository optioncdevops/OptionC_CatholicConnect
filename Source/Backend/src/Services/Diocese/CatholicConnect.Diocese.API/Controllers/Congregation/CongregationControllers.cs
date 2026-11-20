namespace CatholicConnect.Diocese.API.Controllers.Congregation
{
    /// <summary>
    /// API controller for the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions of CongregationControllerBase
    /// with the type Men.
    /// </summary>
    /// <param name="service">The congregation presence service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Congregation.MenCongregationControllerDescription)]
    public sealed class MenCongregationController(ICongregationPresenceService service): CongregationControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the congregations of women present in the diocese (menu Religious Women Congregations, feature 72): the actions of
    /// CongregationControllerBase with the type Women.
    /// </summary>
    /// <param name="service">The congregation presence service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.Congregation.WomenCongregationControllerDescription)]
    public sealed class WomenCongregationController(ICongregationPresenceService service): CongregationControllerBase(service, CongregationType.Women)
    {
    }

    /// <summary>
    /// API controller for the diocese's requests for a new congregation of men (menu Religious Men Congregations, feature 71): the actions of
    /// CongregationRequestControllerBase with the type Men.
    /// </summary>
    /// <param name="service">The congregation request service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationRequest.MenCongregationRequestControllerDescription)]
    public sealed class MenCongregationRequestController(ICongregationRequestService service): CongregationRequestControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the diocese's requests for a new congregation of women (menu Religious Women Congregations, feature 72): the actions of
    /// CongregationRequestControllerBase with the type Women.
    /// </summary>
    /// <param name="service">The congregation request service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationRequest.WomenCongregationRequestControllerDescription)]
    public sealed class WomenCongregationRequestController(ICongregationRequestService service): CongregationRequestControllerBase(service, CongregationType.Women)
    {
    }

    /// <summary>
    /// API controller for the houses of the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions of
    /// CongregationHouseControllerBase with the type Men.
    /// </summary>
    /// <param name="service">The congregation house service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationHouse.MenCongregationHouseControllerDescription)]
    public sealed class MenCongregationHouseController(ICongregationHouseService service): CongregationHouseControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the houses of the congregations of women present in the diocese (menu Religious Women Congregations, feature 72): the actions of
    /// CongregationHouseControllerBase with the type Women.
    /// </summary>
    /// <param name="service">The congregation house service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationHouse.WomenCongregationHouseControllerDescription)]
    public sealed class WomenCongregationHouseController(ICongregationHouseService service): CongregationHouseControllerBase(service, CongregationType.Women)
    {
    }

    /// <summary>
    /// API controller for the parish links of the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions of
    /// CongregationParishControllerBase with the type Men.
    /// </summary>
    /// <param name="service">The congregation parish link service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationParish.MenCongregationParishControllerDescription)]
    public sealed class MenCongregationParishController(ICongregationParishService service): CongregationParishControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the parish links of the congregations of women present in the diocese (menu Religious Women Congregations, feature 72) (an Entrusted link is refused): the actions of
    /// CongregationParishControllerBase with the type Women.
    /// </summary>
    /// <param name="service">The congregation parish link service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationParish.WomenCongregationParishControllerDescription)]
    public sealed class WomenCongregationParishController(ICongregationParishService service): CongregationParishControllerBase(service, CongregationType.Women)
    {
    }

    /// <summary>
    /// API controller for the documents of the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions of
    /// CongregationDocumentControllerBase with the type Men.
    /// </summary>
    /// <param name="service">The congregation document service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationDocument.MenCongregationDocumentControllerDescription)]
    public sealed class MenCongregationDocumentController(ICongregationDocumentService service): CongregationDocumentControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the documents of the congregations of women present in the diocese (menu Religious Women Congregations, feature 72): the actions of
    /// CongregationDocumentControllerBase with the type Women.
    /// </summary>
    /// <param name="service">The congregation document service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationDocument.WomenCongregationDocumentControllerDescription)]
    public sealed class WomenCongregationDocumentController(ICongregationDocumentService service): CongregationDocumentControllerBase(service, CongregationType.Women)
    {
    }

    /// <summary>
    /// API controller for the members of the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions of
    /// CongregationMemberControllerBase with the type Men (religious men, seminarians and pastors).
    /// </summary>
    /// <param name="service">The congregation member service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationMember.MenCongregationMemberControllerDescription)]
    public sealed class MenCongregationMemberController(ICongregationMemberService service): CongregationMemberControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the members of the congregations of women present in the diocese (menu Religious Women Congregations, feature 72): the actions of
    /// CongregationMemberControllerBase with the type Women (religious women; a pastor is refused).
    /// </summary>
    /// <param name="service">The congregation member service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationMember.WomenCongregationMemberControllerDescription)]
    public sealed class WomenCongregationMemberController(ICongregationMemberService service): CongregationMemberControllerBase(service, CongregationType.Women)
    {
    }

    /// <summary>
    /// API controller for the formation of the members of the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions of
    /// CongregationFormationControllerBase with the type Men (religious men and religious seminarians; the men's stages including Diaconate).
    /// </summary>
    /// <param name="service">The congregation formation service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationFormation.MenCongregationFormationControllerDescription)]
    public sealed class MenCongregationFormationController(ICongregationFormationService service): CongregationFormationControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the formation of the members of the congregations of women present in the diocese (menu Religious Women Congregations, feature 72): the actions
    /// of CongregationFormationControllerBase with the type Women (religious women; the women's stages).
    /// </summary>
    /// <param name="service">The congregation formation service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationFormation.WomenCongregationFormationControllerDescription)]
    public sealed class WomenCongregationFormationController(ICongregationFormationService service): CongregationFormationControllerBase(service, CongregationType.Women)
    {
    }

    /// <summary>
    /// API controller for the assignments of the members of the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions
    /// of CongregationAssignmentControllerBase with the type Men.
    /// </summary>
    /// <param name="service">The congregation assignment service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationAssignment.MenCongregationAssignmentControllerDescription)]
    public sealed class MenCongregationAssignmentController(ICongregationAssignmentService service): CongregationAssignmentControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the assignments of the members of the congregations of women present in the diocese (menu Religious Women Congregations, feature 72): the
    /// actions of CongregationAssignmentControllerBase with the type Women.
    /// </summary>
    /// <param name="service">The congregation assignment service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationAssignment.WomenCongregationAssignmentControllerDescription)]
    public sealed class WomenCongregationAssignmentController(ICongregationAssignmentService service): CongregationAssignmentControllerBase(service, CongregationType.Women)
    {
    }

    /// <summary>
    /// API controller for the absences of the members of the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions of
    /// CongregationAbsenceControllerBase with the type Men.
    /// </summary>
    /// <param name="service">The congregation absence service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationAbsence.MenCongregationAbsenceControllerDescription)]
    public sealed class MenCongregationAbsenceController(ICongregationAbsenceService service): CongregationAbsenceControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the absences of the members of the congregations of women present in the diocese (menu Religious Women Congregations, feature 72): the actions
    /// of CongregationAbsenceControllerBase with the type Women.
    /// </summary>
    /// <param name="service">The congregation absence service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationAbsence.WomenCongregationAbsenceControllerDescription)]
    public sealed class WomenCongregationAbsenceController(ICongregationAbsenceService service): CongregationAbsenceControllerBase(service, CongregationType.Women)
    {
    }

    /// <summary>
    /// API controller for the works of the congregations of men present in the diocese (menu Religious Men Congregations, feature 71): the actions of
    /// CongregationWorkControllerBase with the type Men.
    /// </summary>
    /// <param name="service">The congregation work service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousMenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationWork.MenCongregationWorkControllerDescription)]
    public sealed class MenCongregationWorkController(ICongregationWorkService service): CongregationWorkControllerBase(service, CongregationType.Men)
    {
    }

    /// <summary>
    /// API controller for the works of the congregations of women present in the diocese (menu Religious Women Congregations, feature 72): the actions of
    /// CongregationWorkControllerBase with the type Women.
    /// </summary>
    /// <param name="service">The congregation work service.</param>
    [Authorize]
    [FeatureAccess(DioceseFeature.ReligiousWomenCongregations)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Diocese)]
    [SwaggerTag(DioceseSwaggerOperationDocs.CongregationWork.WomenCongregationWorkControllerDescription)]
    public sealed class WomenCongregationWorkController(ICongregationWorkService service): CongregationWorkControllerBase(service, CongregationType.Women)
    {
    }
}
