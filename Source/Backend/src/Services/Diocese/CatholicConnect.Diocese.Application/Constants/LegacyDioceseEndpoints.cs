namespace CatholicConnect.Diocese.Application.Constants
{
    /// <summary>
    /// The legacy OptionC Diocese API endpoints the Diocese portal may call through LegacyDioceseController, each with its HTTP method and the
    /// menu feature whose right is checked (Doc/Migration/OptionCDioceseApi/03-implementation-plan.md section 3). Anything not listed is
    /// refused: the legacy sign-in, menu, bell, profile, user, rights, diocese, parish, clergy and staff endpoints (the new portal has its
    /// own pages for them, decision O2), the Religious Ed endpoints (decision O8), the NYS, Terra Nova and Healthy High Five reports (decision O14:
    /// general school reports only), the saint of the day (deferred, D4), the whole Scholarship controller (deferred by the owner: the legacy module
    /// is broken, Inventory G), and DataRequest/GetCategoryListByID (no page uses it). The 24 endpoints whose legacy code did not limit an id to the
    /// caller's diocese (Inventories E, F, H: FileLibrary SaveFile and DeleteFile, Training SaveEvent, RegisterUsers and UpdateEventRegistrationSchool,
    /// CertificationPeriods UpdateCertificationPeriodsList, SecureMessage SendMessage, DataRequest GetSubmissionList, DownloadSubmissionFile and
    /// SaveSubmissionDisposition, and 14 Reports endpoints) are listed since the legacy diocese-scope fixes of 2026-11-19 (legacy repository
    /// BackEnd/Database/DioceseScopeFix, decision O13): an id of another diocese now gets the legacy 404, which the forwarder passes on.
    /// </summary>
    public static class LegacyDioceseEndpoints
    {
        /// <summary>
        /// Gets the allowed endpoints keyed by "{Controller}/{Action}" of the legacy route (case-insensitive): 91 endpoints in 13 legacy controllers.
        /// </summary>
        public static FrozenDictionary<string, LegacyDioceseEndpoint> All { get; } = new Dictionary<string, LegacyDioceseEndpoint>(StringComparer.OrdinalIgnoreCase)
        {
            ["CatholicSchool/GetDetails"] = new(HttpMethod.Get, DioceseFeature.CatholicSchools),
            ["CatholicSchool/GetEnrollmentChartData"] = new(HttpMethod.Get, DioceseFeature.CatholicSchools),
            ["CatholicSchool/GetList"] = new(HttpMethod.Get, DioceseFeature.CatholicSchools),
            ["CatholicSchoolDirectory/GetContacts"] = new(HttpMethod.Get, DioceseFeature.CatholicSchoolDirectory),
            ["CatholicSchoolDirectory/GetSchools"] = new(HttpMethod.Get, DioceseFeature.CatholicSchoolDirectory),
            ["CertificationPeriods/GetCertificationList"] = new(HttpMethod.Get, DioceseFeature.Training),
            ["CertificationPeriods/GetCertificationPeriodsList"] = new(HttpMethod.Get, DioceseFeature.Training),
            ["CertificationPeriods/UpdateCertificationPeriodsList"] = new(HttpMethod.Post, DioceseFeature.Training),
            ["Dashboard/GetDetails"] = new(HttpMethod.Get, DioceseFeature.Dashboard),
            ["DataRequest/CancelDataRequest"] = new(HttpMethod.Post, DioceseFeature.DataRequest),
            ["DataRequest/CompleteDataRequest"] = new(HttpMethod.Post, DioceseFeature.DataRequest),
            ["DataRequest/DeleteCategory"] = new(HttpMethod.Post, DioceseFeature.DataRequest),
            ["DataRequest/DownloadSubmissionFile"] = new(HttpMethod.Get, DioceseFeature.DataRequest),
            ["DataRequest/GetArchivedRequestList"] = new(HttpMethod.Get, DioceseFeature.DataRequest),
            ["DataRequest/GetCategoryList"] = new(HttpMethod.Get, DioceseFeature.DataRequest),
            ["DataRequest/GetNewDataRequestPage"] = new(HttpMethod.Get, DioceseFeature.DataRequest),
            ["DataRequest/GetRequestList"] = new(HttpMethod.Get, DioceseFeature.DataRequest),
            ["DataRequest/GetSchoolList"] = new(HttpMethod.Get, DioceseFeature.DataRequest),
            ["DataRequest/GetSubmissionList"] = new(HttpMethod.Get, DioceseFeature.DataRequest),
            ["DataRequest/InsertCategory"] = new(HttpMethod.Post, DioceseFeature.DataRequest),
            ["DataRequest/SaveDataRequest"] = new(HttpMethod.Post, DioceseFeature.DataRequest),
            ["DataRequest/SaveSubmissionDisposition"] = new(HttpMethod.Post, DioceseFeature.DataRequest),
            ["FileLibrary/DeleteFile"] = new(HttpMethod.Delete, DioceseFeature.FileLibrary),
            ["FileLibrary/GetFileAccessLog"] = new(HttpMethod.Get, DioceseFeature.FileLibrary),
            ["FileLibrary/GetFileDetails"] = new(HttpMethod.Get, DioceseFeature.FileLibrary),
            ["FileLibrary/GetFileList"] = new(HttpMethod.Get, DioceseFeature.FileLibrary),
            ["FileLibrary/PreviewFile"] = new(HttpMethod.Get, DioceseFeature.FileLibrary),
            ["FileLibrary/SaveFile"] = new(HttpMethod.Post, DioceseFeature.FileLibrary),
            ["Notifications/CancelNotification"] = new(HttpMethod.Post, DioceseFeature.Notification),
            ["Notifications/GetForm"] = new(HttpMethod.Get, DioceseFeature.Notification),
            ["Notifications/GetList"] = new(HttpMethod.Get, DioceseFeature.Notification),
            ["Notifications/SaveNotification"] = new(HttpMethod.Post, DioceseFeature.Notification),
            ["Reports/DeleteAdHocReport"] = new(HttpMethod.Delete, DioceseFeature.SchoolReports),
            ["Reports/ExportFeatureUsageData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/ExportNceaData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/ExportNonReportCardCourseData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/ExportProspectContactData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/ExportSchoolArchiveData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/ExportStudentContactData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/ExportStudentProfileData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetAdHocPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetAdHocParentResultsPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetAdHocSchoolResultsPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetAdHocStaffResultsPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetAdHocStudentResultsPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetBusInformationReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetCStarGradesReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetEnrollmentByGradeGenderData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetEnrollmentNextYearGradeSummaryReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetEnrollmentNextYearReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetFreeOrReducedMealsReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetGenericReportPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetMissingAttendanceReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetNonReportCardCourseReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetProfessionalStaffReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetReportListPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetSafeguardingVirtusReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetSchoolAttendanceReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetSchoolClassesAndTeachersData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetSchoolDaysReportPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetSchoolEnrollmentByGradeData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetSchoolEnrollmentByParishAndGradeData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetSchoolEnrollmentTrendData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetSchoolFilterAjaxPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetSchoolProspectCountsReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetStaffListPage"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetStaffProfessionalDevelopmentReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetStudentRetentionSummaryData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/GetTop5ZipCodesReportData"] = new(HttpMethod.Get, DioceseFeature.SchoolReports),
            ["Reports/SaveAdHocReport"] = new(HttpMethod.Post, DioceseFeature.SchoolReports),
            ["Reports/UpdateSchoolDaysApprovalStatus"] = new(HttpMethod.Post, DioceseFeature.SchoolReports),
            ["SchoolGroup/DeleteSchoolGroup"] = new(HttpMethod.Delete, DioceseFeature.SchoolGroups),
            ["SchoolGroup/GetSchoolGroupDetailsPage"] = new(HttpMethod.Get, DioceseFeature.SchoolGroups),
            ["SchoolGroup/GetSchoolGroupListPage"] = new(HttpMethod.Get, DioceseFeature.SchoolGroups),
            ["SchoolGroup/InsertSchoolGroup"] = new(HttpMethod.Post, DioceseFeature.SchoolGroups),
            ["SchoolGroup/UpdateSchoolGroup"] = new(HttpMethod.Post, DioceseFeature.SchoolGroups),
            ["SecureMessage/SendMessage"] = new(HttpMethod.Post, DioceseFeature.Support),
            ["StudentSearch/Search"] = new(HttpMethod.Get, DioceseFeature.StudentSearch),
            ["Training/DeleteEvent"] = new(HttpMethod.Delete, DioceseFeature.Training),
            ["Training/GetEventAttendance"] = new(HttpMethod.Get, DioceseFeature.Training),
            ["Training/GetEventDetails"] = new(HttpMethod.Get, DioceseFeature.Training),
            ["Training/GetEventList"] = new(HttpMethod.Get, DioceseFeature.Training),
            ["Training/GetEventRegistrations"] = new(HttpMethod.Get, DioceseFeature.Training),
            ["Training/GetStaffLookup"] = new(HttpMethod.Get, DioceseFeature.Training),
            ["Training/GetSubCategories"] = new(HttpMethod.Get, DioceseFeature.Training),
            ["Training/RegisterUsers"] = new(HttpMethod.Post, DioceseFeature.Training),
            ["Training/SaveEvent"] = new(HttpMethod.Post, DioceseFeature.Training),
            ["Training/UpdateEventAttendance"] = new(HttpMethod.Post, DioceseFeature.Training),
            ["Training/UpdateEventRegistration"] = new(HttpMethod.Post, DioceseFeature.Training),
            ["Training/UpdateEventRegistrationSchool"] = new(HttpMethod.Post, DioceseFeature.Training),
            ["UsDioceseDirectory/GetDirectory"] = new(HttpMethod.Get, DioceseFeature.DioceseDirectory),
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// One allowed legacy endpoint: the HTTP method the legacy API accepts it with and the menu feature whose right the caller needs.
    /// </summary>
    /// <param name="Method">The HTTP method of the legacy action (GET reads; POST, PUT and DELETE need Read/Write).</param>
    /// <param name="Feature">The Diocese menu feature the endpoint belongs to.</param>
    public sealed record LegacyDioceseEndpoint(HttpMethod Method, DioceseFeature Feature);
}
