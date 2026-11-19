namespace CatholicConnect.Donor.Application.Services.DonorReport
{
    /// <summary>
    /// Business-logic implementation of IDonorReportService for the Donor microservice (PHASE.md 1.1 "Donor List (D-B.21)", "Top Donor List
    /// (D-A.21)", "Export and Print").
    /// Service Responsibility:
    /// - Reads the filter bounds and the pages through IDonorReportRepository (the organisation is the token's, in the repository) and builds the
    ///   Excel exports through IExcelWorkbookService (BSoft.XlsxForge, decision EV11; the legacy exported the visible HTML page, the Word export
    ///   is dropped, D-B.28): the title, the filters applied, the columns of the screen and the total row, every cell written as a value.
    /// </summary>
    public class DonorReportService(IDonorReportRepository repository, IExcelWorkbookService excel, UserContextData userContext, ILogger<DonorReportService> logger): IDonorReportService
    {
        private const string DonorListTitle = "Donor List";

        private const string TopDonorTitle = "Top Donor Details";

        private const string AllText = "All";

        #region GET Methods

        /// <summary>
        /// Returns the bounds of the Donor List range filters.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donated Events Count, Funds Donated and Donor's Association options (legacy Onlyfilters 1).
        /// Request Flow: DonorReportController.GetFilters() -> DonorReportService.GetFiltersAsync() -> IDonorReportRepository.GetFiltersAsync().
        /// Validation Details: None.
        /// Business Logic: None.
        /// Repository Interaction: Calls IDonorReportRepository.GetFiltersAsync() (Donor.usp_DonorReport_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with the DonorReportFilterResult; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs with the bounds.</returns>
        public async Task<ResultArgs> GetFiltersAsync()
        {
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetFiltersAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, DonorListTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: The Donor List report (legacy: the whole set to the browser, defect 8).
        /// Request Flow: DonorReportController.GetList() -> DonorReportService.GetListAsync() -> IDonorReportRepository.GetListAsync().
        /// Validation Details: DonorReportQueryDTOValidator ran before the action.
        /// Business Logic: None; an empty page is a success.
        /// Repository Interaction: Calls IDonorReportRepository.GetListAsync() (Donor.usp_DonorReport_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with a DonationPagedResult of DonorReportRowResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search, sort and the filters.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetListAsync(DonorReportQueryDTO query)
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
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, DonorListTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Builds the Excel workbook of the Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Donor List (legacy: the visible HTML page as .xls, defect 10).
        /// Request Flow: DonorReportController.Export() -> DonorReportService.ExportAsync() -> IDonorReportRepository.GetListAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: DonorReportQueryDTOValidator ran before the action.
        /// Business Logic: More than ReportLimits.ExportMaxRows rows -> UnprocessableEntity "Too Many Rows To Export. Narrow The Filters.". Else one
        /// sheet: the title, the filters applied, the 13 columns of the screen (the " * " mark of an OptionC user kept) and the Total row.
        /// Repository Interaction: Calls IDonorReportRepository.GetListAsync() with isExport (Donor.usp_DonorReport_Manage ActionId 2).
        /// Response Details: Success with a FileDownloadResult (DonorList.xlsx); UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort and the filters (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> ExportAsync(DonorReportQueryDTO query)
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

                string status = query.DonorStatus is null ? AllText : query.DonorStatus == ReportLimits.DonorStatusInactive ? "Inactive" : "Active";
                List<IReadOnlyList<string?>> rows =
                [
                    [DonorListTitle],
                    ["Donor State", query.StateId is null ? AllText : page.Items.Select(item => item.StateName).FirstOrDefault(name => !string.IsNullOrEmpty(name)) ?? query.StateId.Value.ToString(CultureInfo.InvariantCulture)],
                    ["Donor Status", status],
                    ["Start Date", query.DateFrom?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["End Date", query.DateTo?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["Donated Events Count", query.EventsFrom is null && query.EventsTo is null ? AllText : $"{query.EventsFrom?.ToString(CultureInfo.InvariantCulture) ?? "0"} To {query.EventsTo?.ToString(CultureInfo.InvariantCulture) ?? "-"}"],
                    ["Donor's Association", query.AssociationYears is null ? AllText : query.AssociationYears == 0 ? "Below 1 Year" : $"{query.AssociationYears.Value.ToString(CultureInfo.InvariantCulture)} Year"],
                    ["Funds Donated", query.AmountFrom is null && query.AmountTo is null ? AllText : $"{ConversionHelper.ToStringF2<decimal>(query.AmountFrom)} To {(query.AmountTo is null ? "-" : ConversionHelper.ToStringF2<decimal>(query.AmountTo))}"],
                    ["Search", string.IsNullOrWhiteSpace(query.Search) ? AllText : query.Search.Trim()],
                    [],
                    ["Donor Name", "Gender", "Email", "Phone Number", "Address", "City", "State", "Zip Code", "Invited On", "Group Associated", "Donated Events", "Associated", "Funds Donated"]
                ];
                foreach (var item in page.Items)
                {
                    rows.Add([item.IsOptionCUser ? item.DonorName + " * " : item.DonorName, item.GenderName, item.Email, item.PhoneNumber, item.Address, item.City, item.StateName, item.ZipCode, item.InvitedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture), item.GroupCount.ToString(CultureInfo.InvariantCulture), item.DonatedEventCount.ToString(CultureInfo.InvariantCulture), item.AssociationYears == 0 ? "Below 1 Year" : $"{item.AssociationYears.ToString(CultureInfo.InvariantCulture)} Year", ConversionHelper.ToStringF2<decimal>(item.FundsDonated)]);
                }

                rows.Add(["Total", null, null, null, null, null, null, null, null, null, null, null, ConversionHelper.ToStringF2<decimal>(page.TotalAmount)]);
                byte[] content = excel.CreateWorkbook([new ExcelSheetData { Name = DonorListTitle, Rows = rows, BoldFirstRow = true }]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.DonorListFileName };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, DonorListTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the Top Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: The Top Donor List (legacy: every donor to the browser, rows without an e-mail skipped there).
        /// Request Flow: DonorReportController.GetTopDonors() -> DonorReportService.GetTopDonorsAsync() -> IDonorReportRepository.GetTopDonorsAsync().
        /// Validation Details: TopDonorQueryDTOValidator ran before the action.
        /// Business Logic: None; an empty page is a success.
        /// Repository Interaction: Calls IDonorReportRepository.GetTopDonorsAsync() (Donor.usp_DonorReport_Manage ActionId 3).
        /// Response Details: Success "Data Retrieved Successfully." with a TopDonorPagedResult; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">Paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetTopDonorsAsync(TopDonorQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                result.ResultData = await repository.GetTopDonorsAsync(query, false);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, TopDonorTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Builds the Excel workbook of the Top Donor List.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel of the Top Donor List (the legacy page had none; every report of phase 6 gets one, D-B.28).
        /// Request Flow: DonorReportController.ExportTopDonors() -> DonorReportService.ExportTopDonorsAsync() -> IDonorReportRepository.GetTopDonorsAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: TopDonorQueryDTOValidator ran before the action.
        /// Business Logic: More than ReportLimits.ExportMaxRows rows -> UnprocessableEntity "Too Many Rows To Export. Narrow The Filters.". Else one
        /// sheet: the title, the search, the columns Donor Name, Phone Number, Email, Estimated Gifts Value, Funds Raised and the Total row.
        /// Repository Interaction: Calls IDonorReportRepository.GetTopDonorsAsync() with isExport (Donor.usp_DonorReport_Manage ActionId 3).
        /// Response Details: Success with a FileDownloadResult (TopDonorList.xlsx); UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> ExportTopDonorsAsync(TopDonorQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetTopDonorsAsync(query, true);
                if (page.TotalCount > ReportLimits.ExportMaxRows)
                {
                    result.StatusCode = ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = DonorMessages.ReportTooManyRows;
                    return result;
                }

                List<IReadOnlyList<string?>> rows =
                [
                    [TopDonorTitle],
                    ["Search", string.IsNullOrWhiteSpace(query.Search) ? AllText : query.Search.Trim()],
                    [],
                    ["Donor Name", "Phone Number", "Email", "Estimated Gifts Value", "Funds Raised"]
                ];
                rows.AddRange(page.Items.Select(item => (IReadOnlyList<string?>)[item.DonorName, item.PhoneNumber, item.Email, ConversionHelper.ToStringF2<decimal>(item.EstimatedGiftsValue), ConversionHelper.ToStringF2<decimal>(item.FundsRaised)]));
                rows.Add(["Total", null, null, ConversionHelper.ToStringF2<decimal>(page.TotalGifts), ConversionHelper.ToStringF2<decimal>(page.TotalFunds)]);
                byte[] content = excel.CreateWorkbook([new ExcelSheetData { Name = TopDonorTitle, Rows = rows, BoldFirstRow = true }]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.TopDonorFileName };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, TopDonorTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
