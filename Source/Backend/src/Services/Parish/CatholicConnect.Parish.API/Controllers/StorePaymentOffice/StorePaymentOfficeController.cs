namespace CatholicConnect.Parish.API.Controllers.StorePaymentOffice
{
    /// <summary>
    /// API controller for the online payments of the Virtual Store of the Parish microservice, office side (menu Administration > Virtual Store, the Online Payment tab, feature 126,
    /// Admin and Pastor Read/Write and Staff Read Only by default): the payment settings and the merchant account (the key is write-only), the payments queue with its detail and
    /// report, and the refunds. A refund (request, retry, mark done) also needs Read/Write on the returns feature (121), checked by the service. Every action needs a signed-in user
    /// with the right (Read for the reads, Read/Write for a change); the parish and the user are the token's.
    /// Service Responsibility:
    /// - IStorePaymentOfficeService applies the business rules, maps the procedure outcomes and returns ResultArgs.
    /// </summary>
    [Authorize]
    [FeatureAccess(ParishFeature.StoreOnlinePayment)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Parish)]
    [SwaggerTag(ParishSwaggerOperationDocs.StorePaymentOffice.ControllerDescription)]
    public class StorePaymentOfficeController(IStorePaymentOfficeService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the payment settings and the merchant account status of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Settings and Account sub-tabs.
        /// Request Flow: Client API GET -> StorePaymentOfficeController.GetPaymentSettings() -> IStorePaymentOfficeService.GetPaymentSettingsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the online payment feature.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IStorePaymentOfficeService.GetPaymentSettingsAsync().
        /// Response Details: Standard ResultArgs holding a StorePaymentSettingResult with status 200, or 401, 403, 500. The merchant key is never part of it.
        /// </remarks>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings.</response>
        /// <response code="403">No right on the online payment feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPaymentSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentSettingsSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentSettingsDescription)]
        public async Task<IActionResult> GetPaymentSettings()
        {
            return ApiResultArgs(await service.GetPaymentSettingsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the online payments queue with its cards.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payments sub-tab.
        /// Request Flow: Client API GET -> StorePaymentOfficeController.GetPayments() -> IStorePaymentOfficeService.GetPaymentsAsync() -> Database.
        /// Validation Details: StorePaymentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the online payment feature.
        /// Business Logic: None at the controller level; paging, search and sort happen in SQL.
        /// Service Interaction: Calls IStorePaymentOfficeService.GetPaymentsAsync().
        /// Response Details: Standard ResultArgs holding a StorePaymentQueueResult (the page and the cards) with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>The page and the cards.</returns>
        /// <response code="200">The page and the cards.</response>
        /// <response code="400">The query is invalid.</response>
        /// <response code="403">No right on the online payment feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPayments)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentsSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentsDescription)]
        public async Task<IActionResult> GetPayments([FromQuery] StorePaymentQueryDTO query)
        {
            return ApiResultArgs(await service.GetPaymentsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one online payment with its events, refunds and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment detail.
        /// Request Flow: Client API GET -> StorePaymentOfficeController.GetPayment() -> IStorePaymentOfficeService.GetPaymentAsync() -> Database.
        /// Validation Details: StorePaymentIdDTOValidator runs before the action; FeatureAccessFilter checks the right on the online payment feature.
        /// Business Logic: None at the controller level; a payment of another parish is not found.
        /// Service Interaction: Calls IStorePaymentOfficeService.GetPaymentAsync().
        /// Response Details: Standard ResultArgs holding a StorePaymentDetailResult with status 200, or 400, 401, 403, 404, 500.
        /// </remarks>
        /// <param name="input">The payment attempt.</param>
        /// <returns>The payment.</returns>
        /// <response code="200">The payment.</response>
        /// <response code="400">The identifier is invalid.</response>
        /// <response code="403">No right on the online payment feature.</response>
        /// <response code="404">The payment was not found.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPayment)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentDescription)]
        public async Task<IActionResult> GetPayment([FromQuery] StorePaymentIdDTO input)
        {
            return ApiResultArgs(await service.GetPaymentAsync(input), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the online payments report by day.
        /// </summary>
        /// <remarks>
        /// Purpose: The Report sub-tab.
        /// Request Flow: Client API GET -> StorePaymentOfficeController.GetPaymentReport() -> IStorePaymentOfficeService.GetPaymentReportAsync() -> Database.
        /// Validation Details: StorePaymentReportQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the online payment feature.
        /// Business Logic: None at the controller level; the days default to the last 30 and are limited to 366.
        /// Service Interaction: Calls IStorePaymentOfficeService.GetPaymentReportAsync().
        /// Response Details: Standard ResultArgs holding a StorePaymentReportResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>The report.</returns>
        /// <response code="200">The report.</response>
        /// <response code="400">The days are invalid.</response>
        /// <response code="403">No right on the online payment feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPaymentReport)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentReportSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentReportDescription)]
        public async Task<IActionResult> GetPaymentReport([FromQuery] StorePaymentReportQueryDTO query)
        {
            return ApiResultArgs(await service.GetPaymentReportAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Exports the online payments that match the filters to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Payment Queue sub-tab.
        /// Request Flow: Client API GET -> StorePaymentOfficeController.ExportPayments() -> IStorePaymentOfficeService.ExportPaymentsAsync() -> Database.
        /// Validation Details: StorePaymentQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on the online payment feature.
        /// Business Logic: None at the controller level; the service reads the matching rows up to the export limit.
        /// Service Interaction: Calls IStorePaymentOfficeService.ExportPaymentsAsync().
        /// Response Details: The .xlsx file with status 200, or 400, 401, 403, 422 (too many rows), 500.
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>The Excel file.</returns>
        /// <response code="200">The file.</response>
        /// <response code="400">A value is invalid.</response>
        /// <response code="403">No right on the online payment feature.</response>
        /// <response code="422">More rows match than an export can hold.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.ExportPayments)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.ExportPaymentsSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.ExportPaymentsDescription)]
        public async Task<IActionResult> ExportPayments([FromQuery] StorePaymentQueryDTO query)
        {
            return ApiFileResultArgs(await service.ExportPaymentsAsync(query), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Settings sub-tab.
        /// Request Flow: Client API POST -> StorePaymentOfficeController.SavePaymentSettings() -> IStorePaymentOfficeService.SavePaymentSettingsAsync() -> Database.
        /// Validation Details: StorePaymentSettingDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the online payment feature.
        /// Business Logic: None at the controller level; turning online payment on needs a ready merchant account.
        /// Service Interaction: Calls IStorePaymentOfficeService.SavePaymentSettingsAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Updated Successfully.", or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the online payment feature.</response>
        /// <response code="422">Online payment cannot be turned on yet.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePaymentSettings)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.SavePaymentSettingsSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.SavePaymentSettingsDescription)]
        public async Task<IActionResult> SavePaymentSettings([FromBody] StorePaymentSettingDTO input)
        {
            return ApiResultArgs(await service.SavePaymentSettingsAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Returns the MattMoney settings of the parish (never a key).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings (a copy of Donor's).
        /// Request Flow: Client API GET -> StorePaymentOfficeController.GetPaymentAccount() -> IStorePaymentOfficeService.GetPaymentAccountAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on the online payment feature.
        /// Business Logic: None at the controller level; only whether each key is saved is answered.
        /// Service Interaction: Calls IStorePaymentOfficeService.GetPaymentAccountAsync().
        /// Response Details: Standard ResultArgs holding a StorePaymentAccountResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <returns>The settings.</returns>
        /// <response code="200">The settings (HasOrgKey and HasAppKey, never a key).</response>
        /// <response code="403">No right on the online payment feature.</response>
        /// <response code="404">Unknown parish.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Parish.GetPaymentAccount)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentAccountSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.GetPaymentAccountDescription)]
        public async Task<IActionResult> GetPaymentAccount()
        {
            return ApiResultArgs(await service.GetPaymentAccountAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Saves the MattMoney settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Payment Settings (a copy of Donor's).
        /// Request Flow: Client API POST -> StorePaymentOfficeController.SavePaymentAccount() -> IStorePaymentOfficeService.SavePaymentAccountAsync() -> Database.
        /// Validation Details: StorePaymentAccountDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the online payment feature.
        /// Business Logic: None at the controller level; the keys are write-only: encrypted in the database and never returned.
        /// Service Interaction: Calls IStorePaymentOfficeService.SavePaymentAccountAsync().
        /// Response Details: Standard ResultArgs with status 200, "Updated Successfully." and whether the parish can take payments, or 400, 401, 403, 409, 422, 503, 500.
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Saved.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the online payment feature.</response>
        /// <response code="409">The MattMoney id belongs to another parish.</response>
        /// <response code="422">A value is out of range, or MattMoney did not accept the organization key.</response>
        /// <response code="503">The server has no passphrase for the keys.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.SavePaymentAccount)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.SavePaymentAccountSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.SavePaymentAccountDescription)]
        public async Task<IActionResult> SavePaymentAccount([FromBody] StorePaymentAccountDTO input)
        {
            return ApiResultArgs(await service.SavePaymentAccountAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Requests a refund of a cancelled paid order or of a return.
        /// </summary>
        /// <remarks>
        /// Purpose: The Refund button.
        /// Request Flow: Client API POST -> StorePaymentOfficeController.RequestRefund() -> IStorePaymentOfficeService.RequestRefundAsync() -> Database, payment gateway.
        /// Validation Details: StorePaymentRefundRequestDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the online payment feature; the service also checks Read/Write on the returns feature.
        /// Business Logic: None at the controller level; one refund per return, never above what was paid.
        /// Service Interaction: Calls IStorePaymentOfficeService.RequestRefundAsync().
        /// Response Details: Standard ResultArgs with status 201 and "Refund Requested Successfully.", or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The refund request.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">Requested.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the online payment or the returns feature.</response>
        /// <response code="404">The order or the return was not found.</response>
        /// <response code="409">The key or the return was already used.</response>
        /// <response code="422">The refund is above what is left, or the order is not paid.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.RequestRefund)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.RequestRefundSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.RequestRefundDescription)]
        public async Task<IActionResult> RequestRefund([FromBody] StorePaymentRefundRequestDTO input)
        {
            return ApiResultArgs(await service.RequestRefundAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Sends a failed or manual pending refund to the payment gateway again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry Refund button.
        /// Request Flow: Client API POST -> StorePaymentOfficeController.RetryRefund() -> IStorePaymentOfficeService.RetryRefundAsync() -> Database, payment gateway.
        /// Validation Details: StorePaymentRefundIdDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the online payment feature; the service also checks Read/Write on the returns feature.
        /// Business Logic: None at the controller level; only a failed or manual pending refund can be sent again.
        /// Service Interaction: Calls IStorePaymentOfficeService.RetryRefundAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Refund Sent Successfully.", or 400, 401, 403, 404, 409, 422, 503, 500.
        /// </remarks>
        /// <param name="input">The refund and its payment.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Sent.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the online payment or the returns feature.</response>
        /// <response code="404">The refund was not found.</response>
        /// <response code="409">The refund is not failed or manual pending.</response>
        /// <response code="422">The gateway cannot make the refund: it stays for a manual refund.</response>
        /// <response code="503">The payment provider is not available.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.RetryRefund)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.RetryRefundSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.RetryRefundDescription)]
        public async Task<IActionResult> RetryRefund([FromBody] StorePaymentRefundIdDTO input)
        {
            return ApiResultArgs(await service.RetryRefundAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Closes a refund the office made by hand in the payment provider admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark Refund Done button.
        /// Request Flow: Client API POST -> StorePaymentOfficeController.MarkRefundDone() -> IStorePaymentOfficeService.MarkRefundDoneAsync() -> Database.
        /// Validation Details: StorePaymentRefundDoneDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on the online payment feature; the service also checks Read/Write on the returns feature.
        /// Business Logic: None at the controller level; a reference that looks like a card number is refused.
        /// Service Interaction: Calls IStorePaymentOfficeService.MarkRefundDoneAsync().
        /// Response Details: Standard ResultArgs with status 200 and "Refund Marked As Done Successfully.", or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The refund and the provider reference.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">Closed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right on the online payment or the returns feature.</response>
        /// <response code="404">The refund was not found.</response>
        /// <response code="409">The refund is not failed or manual pending.</response>
        /// <response code="422">The reference looks like a card number.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Parish.MarkRefundDone)]
        [SwaggerOperation(Summary = ParishSwaggerOperationDocs.StorePaymentOffice.MarkRefundDoneSummary, Description = ParishSwaggerOperationDocs.StorePaymentOffice.MarkRefundDoneDescription)]
        public async Task<IActionResult> MarkRefundDone([FromBody] StorePaymentRefundDoneDTO input)
        {
            return ApiResultArgs(await service.MarkRefundDoneAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods
    }
}
