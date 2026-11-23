namespace CatholicConnect.Donor.Application.Services.GroupReport
{
    /// <summary>
    /// Business-logic implementation of IGroupReportService for the Donor microservice (PHASE.md 1.1 "Donor Groups (D-B.27)").
    /// Service Responsibility:
    /// - Reads the picker and the pages through IGroupReportRepository (the organisation is the token's, in the repository; a group of another
    ///   organisation answers NotFound) and builds the Excel export through IExcelWorkbookService: the Family Groups and Friends Groups
    ///   sub-header rows as the screen.
    /// </summary>
    public class GroupReportService(IGroupReportRepository repository, IExcelWorkbookService excel, UserContextData userContext, ILogger<GroupReportService> logger): IGroupReportService
    {
        private const string Title = "Donor Groups";

        private const string AllText = "All";

        #region GET Methods

        /// <summary>
        /// Returns the groups of the report picker.
        /// </summary>
        /// <remarks>
        /// Purpose: The Group filter (All, optgroups Family Groups / Friends Groups).
        /// Request Flow: GroupReportController.GetGroups() -> GroupReportService.GetGroupsAsync() -> IGroupReportRepository.GetGroupsAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls IGroupReportRepository.GetGroupsAsync() (Donor.usp_GroupReport_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with the groups; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the groups.</returns>
        public async Task<ResultArgs> GetGroupsAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetGroupsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, Title, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the Donor Groups report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor Groups report (legacy: other organisations' groups, no paging, defects 4 and 8).
        /// Request Flow: GroupReportController.GetList() -> GroupReportService.GetListAsync() -> IGroupReportRepository.GetListAsync().
        /// Validation Details: GroupReportQueryDTOValidator ran before the action.
        /// Business Logic: No page (a group that is not the organisation's) -> NotFound "No Record Found."; an empty page is a success.
        /// Repository Interaction: Calls IGroupReportRepository.GetListAsync() (Donor.usp_GroupReport_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with a PagedResult of GroupReportRowResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The group, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(GroupReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetListAsync(query, false);
                result.ResultData = page;
                result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, Title, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Builds the Excel workbook of the Donor Groups report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel (legacy: the HTML table as .xls, defect 10).
        /// Request Flow: GroupReportController.Export() -> GroupReportService.ExportAsync() -> IGroupReportRepository.GetListAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: GroupReportQueryDTOValidator ran before the action.
        /// Business Logic: No rows (a group of another organisation) -> NotFound; more than ReportLimits.ExportMaxRows -> UnprocessableEntity "Too
        /// Many Rows To Export. Narrow The Filters.". Else one sheet: the title, the filters, Group Name, Group Purpose ("-" when none), Active
        /// Members, Inactive Members, with a "Family Groups" / "Friends Groups" row before each block, and the Total row (the group count).
        /// Repository Interaction: Calls IGroupReportRepository.GetListAsync() with isExport (ActionId 2).
        /// Response Details: Success with a FileDownloadResult (DonorGroups.xlsx); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The group, search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> ExportAsync(GroupReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetListAsync(query, true);
                if (page is null || page.TotalCount > ReportLimits.ExportMaxRows)
                {
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : DonorMessages.ReportTooManyRows;
                    return result;
                }

                List<IReadOnlyList<string?>> rows =
                [
                    [Title],
                    ["Group", query.GroupId is null ? AllText : page.Items.Select(item => item.GroupName).FirstOrDefault() ?? query.GroupId.Value.ToString(CultureInfo.InvariantCulture)],
                    ["Search", string.IsNullOrWhiteSpace(query.Search) ? AllText : query.Search.Trim()],
                    [],
                    ["Group Name", "Group Purpose", "Active Members", "Inactive Members"]
                ];
                bool? family = null;
                foreach (var item in page.Items)
                {
                    if (family != item.IsFamilyGroup)
                    {
                        family = item.IsFamilyGroup;
                        rows.Add([item.IsFamilyGroup ? "Family Groups" : "Friends Groups"]);
                    }

                    rows.Add([item.GroupName, string.IsNullOrEmpty(item.Purpose) ? "-" : item.Purpose, item.ActiveCount.ToString(CultureInfo.InvariantCulture), item.InactiveCount.ToString(CultureInfo.InvariantCulture)]);
                }

                rows.Add(["Total Groups", page.TotalCount.ToString(CultureInfo.InvariantCulture)]);
                byte[] content = excel.CreateWorkbook([new ExcelSheetData { Name = Title, Rows = rows, BoldFirstRow = true }]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.GroupFileName };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, Title, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
