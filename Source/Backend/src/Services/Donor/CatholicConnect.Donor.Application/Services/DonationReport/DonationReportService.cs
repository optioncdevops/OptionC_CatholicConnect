namespace CatholicConnect.Donor.Application.Services.DonationReport
{
    /// <summary>
    /// Business-logic implementation of IDonationReportService for the Donor microservice (PHASE.md 1.1 "One source of donations", "Cash / Online
    /// Transfers vs Gifts", "Grouping as the legacy, paged in SQL", "Donation By Family / Individuals (D-B.24)", "Export and Print").
    /// Service Responsibility:
    /// - Reads the pages through IDonationReportRepository (the organisation is the token's, in the repository; a picked event, category, family
    ///   group or donor of another organisation answers NotFound) and builds the Excel exports through IExcelWorkbookService (BSoft.XlsxForge,
    ///   decision EV11; the Word export is dropped, D-B.28): the title, the filters applied, the columns of the screen (cash or gift columns by
    ///   the tab; every row carries its event or category and group name) and the Grand Total or Estimated Grand Total row.
    /// </summary>
    public class DonationReportService(IDonationReportRepository repository, IExcelWorkbookService excel, UserContextData userContext, ILogger<DonationReportService> logger): IDonationReportService
    {
        private const string EventBasedTitle = "Event Based Donation";

        private const string OrganizationBasedTitle = "Organization Based Donation";

        private const string FamilyTitle = "Donation By Family";

        private const string IndividualTitle = "Donation By Individuals";

        private const string AllText = "All";

        private const string OrganizationMark = " (Organization)";

        #region GET Methods

        /// <summary>
        /// Returns one page of the Event Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Event Based Donation report (legacy: EMS.AutoEventCompleted run inside the read, other organisations' events fetched,
        /// defects 3 and 4).
        /// Request Flow: DonationReportController.GetEventBased() -> DonationReportService.GetEventBasedAsync() -> IDonationReportRepository.GetEventBasedAsync().
        /// Validation Details: EventBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: No page (an event of another organisation) -> NotFound "No Record Found."; an empty page is a success.
        /// Repository Interaction: Calls IDonationReportRepository.GetEventBasedAsync() (Donor.usp_DonationReport_Manage ActionId 1).
        /// Response Details: Success "Data Retrieved Successfully." with a DonationPagedResult of EventBasedReportRowResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, the filters, paging and search.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetEventBasedAsync(EventBasedReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetEventBasedAsync(query, false);
                result.ResultData = page;
                result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, EventBasedTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Builds the Excel workbook of the Event Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel (legacy: the visible HTML tables as .xls, defect 10).
        /// Request Flow: DonationReportController.ExportEventBased() -> DonationReportService.ExportEventBasedAsync() -> IDonationReportRepository.GetEventBasedAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: EventBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: No rows (an event of another organisation) -> NotFound; more than ReportLimits.ExportMaxRows -> UnprocessableEntity
        /// "Too Many Rows To Export. Narrow The Filters.". Else one sheet: the title, the filters, Event Name, Group Name (Group mode), Donor Name,
        /// Email, Phone Number, then Donated As, Donated On, Amount (cash) or Is Inkind, Gift Type, Donated On, Gift Quantity, Amount (gifts), and
        /// the Grand Total row.
        /// Repository Interaction: Calls IDonationReportRepository.GetEventBasedAsync() with isExport (ActionId 1).
        /// Response Details: Success with a FileDownloadResult (EventDonations.xlsx); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab and the filters (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> ExportEventBasedAsync(EventBasedReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetEventBasedAsync(query, true);
                if (page is null || page.TotalCount > ReportLimits.ExportMaxRows)
                {
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : DonorMessages.ReportTooManyRows;
                    return result;
                }

                bool gifts = query.Kind == ReportLimits.KindGift;
                bool groups = query.DonorTypeId == DonationLimits.DonorTypeGroup;
                List<IReadOnlyList<string?>> rows =
                [
                    [EventBasedTitle],
                    ["Tab", gifts ? "Gifts" : "Cash/Online Transfers"],
                    ["Event Status", query.EventStatusId is null ? AllText : ReportLimits.EventStatusNames[query.EventStatusId.Value - 1]],
                    ["Donor Type", groups ? "Group" : "Individual"],
                    ["Events", query.EventId is null ? AllText : page.Items.Select(item => item.EventName).FirstOrDefault() ?? query.EventId.Value.ToString(CultureInfo.InvariantCulture)],
                    ["Start Date", query.DateFrom?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["End Date", query.DateTo?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["Search", string.IsNullOrWhiteSpace(query.Search) ? AllText : query.Search.Trim()],
                    []
                ];
                List<string?> header = groups ? ["Event Name", "Group Name", "Donor Name", "Email", "Phone Number"] : ["Event Name", "Donor Name", "Email", "Phone Number"];
                header.AddRange(gifts ? ["Is Inkind", "Gift Type", "Donated On", "Gift Quantity", "Amount"] : ["Donated As", "Donated On", "Amount"]);
                rows.Add(header);
                foreach (var item in page.Items)
                {
                    List<string?> row = groups ? [item.EventName, item.GroupName, item.DonorName, item.Email, item.PhoneNumber] : [item.EventName, item.DonorName, item.Email, item.PhoneNumber];
                    row.AddRange(gifts ? [item.IsInKind ? "Yes" : "No", item.GiftType, item.DonatedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture), item.Quantity?.ToString(CultureInfo.InvariantCulture), ConversionHelper.ToStringF2<decimal>(item.Amount)] : [item.DonatedAs, item.DonatedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture), ConversionHelper.ToStringF2<decimal>(item.Amount)]);
                    rows.Add(row);
                }

                List<string?> total = [gifts ? "Estimated Grand Total" : "Grand Total"];
                total.AddRange(Enumerable.Repeat<string?>(null, header.Count - 2));
                total.Add(ConversionHelper.ToStringF2<decimal>(page.TotalAmount));
                rows.Add(total);
                byte[] content = excel.CreateWorkbook([new ExcelSheetData { Name = EventBasedTitle, Rows = rows, BoldFirstRow = true }]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.EventBasedFileName };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, EventBasedTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the Organization Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: The Organization Based Donation report (legacy: raw dates in the cash branch, every group of every organisation read, defects 4
        /// and 7).
        /// Request Flow: DonationReportController.GetOrganizationBased() -> DonationReportService.GetOrganizationBasedAsync() -> IDonationReportRepository.GetOrganizationBasedAsync().
        /// Validation Details: OrganizationBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: No page (a category of another organisation) -> NotFound "No Record Found."; an empty page is a success.
        /// Repository Interaction: Calls IDonationReportRepository.GetOrganizationBasedAsync() (Donor.usp_DonationReport_Manage ActionId 2).
        /// Response Details: Success "Data Retrieved Successfully." with a DonationPagedResult of OrganizationBasedReportRowResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, the filters, paging and search.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetOrganizationBasedAsync(OrganizationBasedReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetOrganizationBasedAsync(query, false);
                result.ResultData = page;
                result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, OrganizationBasedTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Builds the Excel workbook of the Organization Based Donation report.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel (legacy: the visible HTML tables as .xls, defect 10).
        /// Request Flow: DonationReportController.ExportOrganizationBased() -> DonationReportService.ExportOrganizationBasedAsync() -> IDonationReportRepository.GetOrganizationBasedAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: OrganizationBasedReportQueryDTOValidator ran before the action.
        /// Business Logic: No rows (a category of another organisation) -> NotFound; more than ReportLimits.ExportMaxRows -> UnprocessableEntity.
        /// Else one sheet: the title, the filters, Category Name, Group Name (Group mode), Donor Name, Email, Phone Number, then Donated As, Donated
        /// On, Amount (cash) or Donated On, Gift Type, Gift Quantity, Amount (gifts), and the Grand Total row.
        /// Repository Interaction: Calls IDonationReportRepository.GetOrganizationBasedAsync() with isExport (ActionId 2).
        /// Response Details: Success with a FileDownloadResult (OrganizationDonation.xlsx); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab and the filters (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> ExportOrganizationBasedAsync(OrganizationBasedReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetOrganizationBasedAsync(query, true);
                if (page is null || page.TotalCount > ReportLimits.ExportMaxRows)
                {
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : DonorMessages.ReportTooManyRows;
                    return result;
                }

                bool gifts = query.Kind == ReportLimits.KindGift;
                bool groups = query.DonorTypeId == DonationLimits.DonorTypeGroup;
                List<IReadOnlyList<string?>> rows =
                [
                    [OrganizationBasedTitle],
                    ["Tab", gifts ? "Gifts" : "Cash/Online Transfers"],
                    ["Category", query.CategoryId is null ? AllText : page.Items.Select(item => item.CategoryName).FirstOrDefault() ?? query.CategoryId.Value.ToString(CultureInfo.InvariantCulture)],
                    ["Donor Type", groups ? "Group" : "Individual"],
                    ["Start Date", query.DateFrom?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["End Date", query.DateTo?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["Search", string.IsNullOrWhiteSpace(query.Search) ? AllText : query.Search.Trim()],
                    []
                ];
                List<string?> header = groups ? ["Category Name", "Group Name", "Donor Name", "Email", "Phone Number"] : ["Category Name", "Donor Name", "Email", "Phone Number"];
                header.AddRange(gifts ? ["Donated On", "Gift Type", "Gift Quantity", "Amount"] : ["Donated As", "Donated On", "Amount"]);
                rows.Add(header);
                foreach (var item in page.Items)
                {
                    List<string?> row = groups ? [item.CategoryName, item.GroupName, item.DonorName, item.Email, item.PhoneNumber] : [item.CategoryName, item.DonorName, item.Email, item.PhoneNumber];
                    row.AddRange(gifts ? [item.DonatedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture), item.GiftType, item.Quantity?.ToString(CultureInfo.InvariantCulture), ConversionHelper.ToStringF2<decimal>(item.Amount)] : [item.DonatedAs, item.DonatedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture), ConversionHelper.ToStringF2<decimal>(item.Amount)]);
                    rows.Add(row);
                }

                List<string?> total = [gifts ? "Estimated Grand Total" : "Grand Total"];
                total.AddRange(Enumerable.Repeat<string?>(null, header.Count - 2));
                total.Add(ConversionHelper.ToStringF2<decimal>(page.TotalAmount));
                rows.Add(total);
                byte[] content = excel.CreateWorkbook([new ExcelSheetData { Name = OrganizationBasedTitle, Rows = rows, BoldFirstRow = true }]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.OrganizationBasedFileName };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, OrganizationBasedTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of Donation By Family.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Family (legacy: the group's donations to any organisation, defect 4).
        /// Request Flow: DonationReportController.GetFamily() -> DonationReportService.GetFamilyAsync() -> IDonationReportRepository.GetFamilyAsync().
        /// Validation Details: FamilyReportQueryDTOValidator ran before the action.
        /// Business Logic: No page (not a family group of the organisation) -> NotFound "No Record Found."; an empty page is a success.
        /// Repository Interaction: Calls IDonationReportRepository.GetFamilyAsync() (Donor.usp_DonationReport_Manage ActionId 3).
        /// Response Details: Success "Data Retrieved Successfully." with a DonationPagedResult of FamilyReportRowResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, the group, the dates, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetFamilyAsync(FamilyReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetFamilyAsync(query, false);
                result.ResultData = page;
                result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, FamilyTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Builds the Excel workbook of Donation By Family.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel (legacy: the visible HTML table as .xls, defect 10).
        /// Request Flow: DonationReportController.ExportFamily() -> DonationReportService.ExportFamilyAsync() -> IDonationReportRepository.GetFamilyAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: FamilyReportQueryDTOValidator ran before the action.
        /// Business Logic: No rows (not a family group of the organisation) -> NotFound; more than ReportLimits.ExportMaxRows -> UnprocessableEntity.
        /// Else one sheet: the title, the filters, Family Member Name, Relation Name, Email, Phone Number, Event Name (the category marked
        /// " (Organization)" for an organisation donation), then Donated As, Donated On, Amount (cash) or Donated On, Gift Type, Gift Quantity,
        /// Amount (gifts), and the Grand Total row.
        /// Repository Interaction: Calls IDonationReportRepository.GetFamilyAsync() with isExport (ActionId 3).
        /// Response Details: Success with a FileDownloadResult (FamilyDonation.xlsx); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, the group, the dates, search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> ExportFamilyAsync(FamilyReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetFamilyAsync(query, true);
                if (page is null || page.TotalCount > ReportLimits.ExportMaxRows)
                {
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : DonorMessages.ReportTooManyRows;
                    return result;
                }

                bool gifts = query.Kind == ReportLimits.KindGift;
                List<IReadOnlyList<string?>> rows =
                [
                    [FamilyTitle],
                    ["Tab", gifts ? "Gifts" : "Cash/Online Transfers"],
                    ["Family Group", page.Items.Select(item => item.GroupName).FirstOrDefault() ?? query.GroupId.ToString(CultureInfo.InvariantCulture)],
                    ["Start Date", query.DateFrom?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["End Date", query.DateTo?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["Search", string.IsNullOrWhiteSpace(query.Search) ? AllText : query.Search.Trim()],
                    []
                ];
                List<string?> header = ["Family Member Name", "Relation Name", "Email", "Phone Number", "Event Name"];
                header.AddRange(gifts ? ["Donated On", "Gift Type", "Gift Quantity", "Amount"] : ["Donated As", "Donated On", "Amount"]);
                rows.Add(header);
                foreach (var item in page.Items)
                {
                    List<string?> row = [item.DonorName, item.RelationName, item.Email, item.PhoneNumber, item.IsOrgDonation ? item.CategoryName + OrganizationMark : item.EventName];
                    row.AddRange(gifts ? [item.DonatedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture), item.GiftType, item.Quantity?.ToString(CultureInfo.InvariantCulture), ConversionHelper.ToStringF2<decimal>(item.Amount)] : [item.DonatedAs, item.DonatedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture), ConversionHelper.ToStringF2<decimal>(item.Amount)]);
                    rows.Add(row);
                }

                List<string?> total = [gifts ? "Estimated Grand Total" : "Grand Total"];
                total.AddRange(Enumerable.Repeat<string?>(null, header.Count - 2));
                total.Add(ConversionHelper.ToStringF2<decimal>(page.TotalAmount));
                rows.Add(total);
                byte[] content = excel.CreateWorkbook([new ExcelSheetData { Name = FamilyTitle, Rows = rows, BoldFirstRow = true }]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.FamilyFileName };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, FamilyTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of Donation By Individuals.
        /// </summary>
        /// <remarks>
        /// Purpose: Donation By Individuals (legacy: the donor's gifts to any organisation, defect 4).
        /// Request Flow: DonationReportController.GetIndividual() -> DonationReportService.GetIndividualAsync() -> IDonationReportRepository.GetIndividualAsync().
        /// Validation Details: IndividualReportQueryDTOValidator ran before the action.
        /// Business Logic: No page (not a member of the organisation) -> NotFound "No Record Found."; an empty page is a success.
        /// Repository Interaction: Calls IDonationReportRepository.GetIndividualAsync() (Donor.usp_DonationReport_Manage ActionId 4).
        /// Response Details: Success "Data Retrieved Successfully." with a DonationPagedResult of DonationReportRowResult; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, the donor, the dates, paging, search and sort.</param>
        /// <returns>ResultArgs with the page.</returns>
        public async Task<ResultArgs> GetIndividualAsync(IndividualReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetIndividualAsync(query, false);
                result.ResultData = page;
                result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.Success;
                result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, IndividualTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Builds the Excel workbook of Donation By Individuals.
        /// </summary>
        /// <remarks>
        /// Purpose: Export To Excel (legacy: the visible HTML table as .xls, defect 10).
        /// Request Flow: DonationReportController.ExportIndividual() -> DonationReportService.ExportIndividualAsync() -> IDonationReportRepository.GetIndividualAsync() and IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: IndividualReportQueryDTOValidator ran before the action.
        /// Business Logic: No rows (not a member of the organisation) -> NotFound; more than ReportLimits.ExportMaxRows -> UnprocessableEntity.
        /// Else one sheet: the title, the filters, Donor Name, Email, Phone Number, Event Name (the category marked " (Organization)"), Group Name,
        /// then Donated As, Donated On, Amount (cash) or Donated On, Gift Type, Gift Quantity, Amount (gifts), and the Grand Total row.
        /// Repository Interaction: Calls IDonationReportRepository.GetIndividualAsync() with isExport (ActionId 4).
        /// Response Details: Success with a FileDownloadResult (IndividualDonation.xlsx); NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The tab, the donor, the dates, search and sort (the page is ignored).</param>
        /// <returns>ResultArgs with the file.</returns>
        public async Task<ResultArgs> ExportIndividualAsync(IndividualReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                var page = await repository.GetIndividualAsync(query, true);
                if (page is null || page.TotalCount > ReportLimits.ExportMaxRows)
                {
                    result.StatusCode = page is null ? ErrorCodes.NotFound : ErrorCodes.UnprocessableEntity;
                    result.StatusMessage = page is null ? ErrorMessages.NoRecordFound : DonorMessages.ReportTooManyRows;
                    return result;
                }

                bool gifts = query.Kind == ReportLimits.KindGift;
                List<IReadOnlyList<string?>> rows =
                [
                    [IndividualTitle],
                    ["Tab", gifts ? "Gifts" : "Cash/Online Transfers"],
                    ["Donor", page.Items.Select(item => item.DonorName).FirstOrDefault() ?? query.DonorId.ToString(CultureInfo.InvariantCulture)],
                    ["Start Date", query.DateFrom?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["End Date", query.DateTo?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture) ?? AllText],
                    ["Search", string.IsNullOrWhiteSpace(query.Search) ? AllText : query.Search.Trim()],
                    []
                ];
                List<string?> header = ["Donor Name", "Email", "Phone Number", "Event Name", "Group Name"];
                header.AddRange(gifts ? ["Donated On", "Gift Type", "Gift Quantity", "Amount"] : ["Donated As", "Donated On", "Amount"]);
                rows.Add(header);
                foreach (var item in page.Items)
                {
                    List<string?> row = [item.DonorName, item.Email, item.PhoneNumber, item.IsOrgDonation ? item.CategoryName + OrganizationMark : item.EventName, item.GroupName];
                    row.AddRange(gifts ? [item.DonatedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture), item.GiftType, item.Quantity?.ToString(CultureInfo.InvariantCulture), ConversionHelper.ToStringF2<decimal>(item.Amount)] : [item.DonatedAs, item.DonatedOn?.ToString(ReportLimits.DateFormat, CultureInfo.InvariantCulture), ConversionHelper.ToStringF2<decimal>(item.Amount)]);
                    rows.Add(row);
                }

                List<string?> total = [gifts ? "Estimated Grand Total" : "Grand Total"];
                total.AddRange(Enumerable.Repeat<string?>(null, header.Count - 2));
                total.Add(ConversionHelper.ToStringF2<decimal>(page.TotalAmount));
                rows.Add(total);
                byte[] content = excel.CreateWorkbook([new ExcelSheetData { Name = IndividualTitle, Rows = rows, BoldFirstRow = true }]);
                result.ResultData = new FileDownloadResult { Content = content, ContentType = ReportLimits.ExportContentType, FileName = ReportLimits.IndividualFileName };
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, DonorLogMessages.ReportFailed, IndividualTitle, userContext.UserId, userContext.OrganizationId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
