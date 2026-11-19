namespace CatholicConnect.Donor.Application.Services.FailedDonationReport
{
    /// <summary>
    /// Business-logic implementation of IFailedDonationReportService for the Donor microservice (PHASE.md 1.1 "Failed Donations, Admin
    /// (D-B.25)", owner Q2 2026-11-19: the legacy online rule).
    /// Service Responsibility:
    /// - Reads the pages through IFailedDonationReportRepository (the organisation is the token's, in the repository) and builds the Excel export
    ///   through IExcelWorkbookService (the legacy page loaded the export script but rendered no icon, H 1.6): one sheet named after the tab.
    /// </summary>
    public class FailedDonationReportService(IFailedDonationReportRepository repository, IExcelWorkbookService excel, UserContextData userContext, ILogger<FailedDonationReportService> logger): IFailedDonationReportService
    {
        private const string Title = "Failed Donations";

        private const string OnlineSheet = "Online Donations";

        private const string ChequeSheet = "Check Donations";

        private const string AllText = "All";

        private const string OrganizationMark = " (Organization)";

        #region GET Methods

        /// <summary>
        /// Returns one page of the Online Donations or Check Donations tab.
        /// </summary>
        /// <remarks>
        /// Purpose: The Failed Donations report (legacy: members' donations only, cheques filtered on ChequeDate, no paging, defects 5, 7, 8).
        /// Request Flow: FailedDonationReportController.GetList() -> FailedDonationReportService.GetListAsync() -> IFailedDonationReportRepository.GetListAsync().
        /// Validation Details: FailedDonationReportQueryDTOValidator ran before the action.
        /// Business Logic: None; an empty page is a success.
        /// Repository Interaction: Calls IFailedDonationReportRepository.GetListAsync() (Donor.usp_FailedDonationReport_Manage ActionId 1 or 2).
        /// Response Details: Success "Data Retrieved Successfully." with a DonationPagedResult of FailedDonationReportRowResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, the dates, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(FailedDonationReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetListAsync(query, false);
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
        /// Builds the Excel workbook of one tab of the Failed Donations report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel (the legacy page forgot its export icons, H 1.6).
        /// Request Flow: FailedDonationReportController.Export() -> FailedDonationReportService.ExportAsync() -> IFailedDonationReportRepository.GetListAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: FailedDonationReportQueryDTOValidator ran before the action.
        /// Business Logic: More than ReportLimits.ExportMaxRows rows -> UnprocessableEntity "Too Many Rows To Export. Narrow The Filters.". Else one
        /// sheet "Online Donations" (Donor Name, Email, Phone Number, Event Name (the category marked " (Organization)"), Group Name, Donated On,
        /// Payment Type, Payment Status, Failed Reason, Amount) or "Check Donations" (Donor Name, Email, Phone Number, Event Name, Group Name,
        /// Donated On, Check Number, Rejected Reason, Amount), after the title and the filters, and the Grand Total row.
        /// Repository Interaction: Calls IFailedDonationReportRepository.GetListAsync() with isExport.
        /// Response Details: Success with a FileDownloadResult (FailedDonations.xlsx); UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, the dates, search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> ExportAsync(FailedDonationReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetListAsync(query, true);
                if (page.TotalCount > ReportLimits.ExportMaxRows)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.ReportTooManyRows;
                    return result;
                }

                bool cheques = query.ListKind == ReportLimits.ListCheque;
                List<IReadOnlyList<string?>> rows =
                [
                    [Title],
                    ["Tab", cheques ? ChequeSheet : OnlineSheet],
                    ["Start Date", query.DateFrom?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["End Date", query.DateTo?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["Search", string.IsNullOrWhiteSpace(query.Search) ? AllText : query.Search.Trim()],
                    [],
                    cheques ? ["Donor Name", "Email", "Phone Number", "Event Name", "Group Name", "Donated On", "Check Number", "Rejected Reason", "Amount"] : ["Donor Name", "Email", "Phone Number", "Event Name", "Group Name", "Donated On", "Payment Type", "Payment Status", "Failed Reason", "Amount"]
                ];
                foreach (var item in page.Items)
                {
                    string? eventName = item.IsOrgDonation ? item.CategoryName + OrganizationMark : item.EventName;
                    string? donatedOn = item.DonatedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture);
                    rows.Add(cheques ? [item.DonorName, item.Email, item.PhoneNumber, eventName, item.GroupName, donatedOn, item.ChequeNumber, item.FailedReason, ConversionHelper.ToStringF2<decimal>(item.Amount)] : [item.DonorName, item.Email, item.PhoneNumber, eventName, item.GroupName, donatedOn, item.PaymentType, item.PaymentStatusName, item.FailedReason, ConversionHelper.ToStringF2<decimal>(item.Amount)]);
                }

                rows.Add(cheques ? ["Grand Total", null, null, null, null, null, null, null, ConversionHelper.ToStringF2<decimal>(page.TotalAmount)] : ["Grand Total", null, null, null, null, null, null, null, null, ConversionHelper.ToStringF2<decimal>(page.TotalAmount)]);
                byte[] content = excel.CreateWorkbook([new ExcelSheetData { Name = cheques ? ChequeSheet : OnlineSheet, Rows = rows, BoldFirstRow = true }]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.FailedFileName };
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
