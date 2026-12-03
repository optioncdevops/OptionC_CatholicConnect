namespace CatholicConnect.Parish.Application.Services.StorePayment
{
    /// <summary>
    /// Business-logic implementation of IStorePaymentOfficeService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the office side of the online payment (feature 126): the payment settings and the merchant account (the key is write-only), the payments
    ///   queue, detail and report, and the refunds (request, retry, mark done), which also check the right on the returns feature (121) on the server. Maps the typed procedure outcomes to
    ///   catalog messages and explicit status codes (StoreOrderService.MapRefusal) and logs failures without any card data, key or reference; the parish and the user are the token's.
    /// </summary>
    public class StorePaymentOfficeService(IStorePaymentRepository repository, IReportRepository reportRepository, IAuthenticationService authentication, IStoreRefundService refunds, IPaymentGateway gateway, IStorePaymentGateway storeGateway, IOptions<MattMoneyGatewaySetting> mattMoney, UserContextData userContext, ILogger<StorePaymentOfficeService> logger): IStorePaymentOfficeService
    {
        #region GET Methods

        /// <summary>
        /// Returns the payment settings and the account status.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Settings and Account sub-tabs.
        /// Request Flow: StorePaymentOfficeController.GetPaymentSettings() -> StorePaymentOfficeService.GetPaymentSettingsAsync() -> IStorePaymentRepository.GetSettingsAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: The merchant key is never answered, only whether one is saved.
        /// Repository Interaction: Calls IStorePaymentRepository.GetSettingsAsync().
        /// Response Details: Success with the settings; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        public async Task<ResultArgs> GetPaymentSettingsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetSettingsAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.GetPaymentFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the MattMoney settings of the parish (never a key).
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Payment Settings page (a copy of Donor's).
        /// Request Flow: StorePaymentOfficeController.GetPaymentAccount() -> StorePaymentOfficeService.GetPaymentAccountAsync() -> IStorePaymentRepository.GetAccountAsync().
        /// Validation Details: The request must carry a user.
        /// Business Logic: Only whether each key is saved is answered, never a key.
        /// Repository Interaction: Calls IStorePaymentRepository.GetAccountAsync().
        /// Response Details: Success with the settings; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the settings.</returns>
        public async Task<ResultArgs> GetPaymentAccountAsync()
        {
            var result = new ResultArgs();
            try
            {
                var account = userContext.UserId > 0 ? await repository.GetAccountAsync() : null;
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if (account is null)
                {
                    result.StatusCode = ErrorCodes.NotFound;
                    result.StatusMessage = ErrorMessages.NoRecordFound;
                }
                else
                {
                    result.ResultData = account;
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.GetPaymentFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the payments queue with its cards.
        /// </summary>
        /// <remarks>
        /// Purpose: The Payments sub-tab.
        /// Request Flow: StorePaymentOfficeController.GetPayments() -> StorePaymentOfficeService.GetPaymentsAsync() -> IStorePaymentRepository.GetPaymentsAsync().
        /// Validation Details: StorePaymentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentsAsync().
        /// Response Details: Success with the page and the cards; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the queue.</returns>
        public async Task<ResultArgs> GetPaymentsAsync(StorePaymentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetPaymentsAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.GetPaymentFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one payment with its events, refunds and history.
        /// </summary>
        /// <remarks>
        /// Purpose: The payment detail.
        /// Request Flow: StorePaymentOfficeController.GetPayment() -> StorePaymentOfficeService.GetPaymentAsync() -> IStorePaymentRepository.GetPaymentAsync().
        /// Validation Details: StorePaymentIdDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A payment of another parish is not found; no body of a provider event is answered.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentAsync().
        /// Response Details: Success with the payment; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The attempt.</param>
        /// <returns>ResultArgs containing the payment.</returns>
        public async Task<ResultArgs> GetPaymentAsync(StorePaymentIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var payment = await repository.GetPaymentAsync(input);
                    (result.StatusCode, result.StatusMessage) = payment is null ? (ErrorCodes.NotFound, StorePaymentMessages.PaymentNotFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                    result.ResultData = payment;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.GetPaymentFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the payments report by day.
        /// </summary>
        /// <remarks>
        /// Purpose: The Report sub-tab.
        /// Request Flow: StorePaymentOfficeController.GetPaymentReport() -> StorePaymentOfficeService.GetPaymentReportAsync() -> IStorePaymentRepository.GetReportAsync().
        /// Validation Details: StorePaymentReportQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: The procedure defaults and limits the days.
        /// Repository Interaction: Calls IStorePaymentRepository.GetReportAsync().
        /// Response Details: Success with the days and the totals; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The days.</param>
        /// <returns>ResultArgs containing the report.</returns>
        public async Task<ResultArgs> GetPaymentReportAsync(StorePaymentReportQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetReportAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.GetPaymentFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Exports the payments that match the filters to Excel.
        /// </summary>
        /// <remarks>
        /// Purpose: The Export To Excel button of the Payment Queue sub-tab.
        /// Request Flow: StorePaymentOfficeController.ExportPayments() -> StorePaymentOfficeService.ExportPaymentsAsync() -> IStorePaymentRepository.GetPaymentsAsync(), IReportRepository.GetHeaderAsync().
        /// Validation Details: StorePaymentQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads the first ReportLimits.ExportRowsMax rows (the paging of the request is ignored); more matching rows are refused; the sheet holds the letterhead, the title, the filters, the typed rows and the footer.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentsAsync() and IReportRepository.GetHeaderAsync().
        /// Response Details: Success with a FileDownloadResult (.xlsx); UnAuthorized; UnprocessableEntity (too many rows); NotFound (the parish is gone); InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The search, sort values and the filters.</param>
        /// <returns>ResultArgs containing the file.</returns>
        public async Task<ResultArgs> ExportPaymentsAsync(StorePaymentQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    query.PageNumber = Constant.Paging.DefaultPageNumber;
                    query.PageSize = ReportLimits.ExportRowsMax;
                    var queue = await repository.GetPaymentsAsync(query);
                    var header = queue.Page.TotalCount > ReportLimits.ExportRowsMax ? null : await reportRepository.GetHeaderAsync();
                    if (queue.Page.TotalCount > ReportLimits.ExportRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.ReportTooManyRowsToExport;
                    }
                    else if (header is null)
                    {
                        result.StatusCode = ErrorCodes.NotFound;
                        result.StatusMessage = ErrorMessages.NoRecordFound;
                    }
                    else
                    {
                        var definition = new ExcelListDefinition
                        {
                            SheetName = ReportTexts.StorePaymentsTitle,
                            TitleLines = ReportTexts.TitleLines(header, ReportTexts.StorePaymentsTitle,
                            [
                                ReportTexts.RangeLine(ReportTexts.SalesDateRangeHeader, query.DateFrom, query.DateTo),
                                ReportTexts.SearchLine(query.Search)
                            ]),
                            Columns =
                            [
                                new ExcelListColumn { Header = ReportTexts.PaymentNumberHeader },
                                new ExcelListColumn { Header = ReportTexts.OrderNumberHeader },
                                new ExcelListColumn { Header = ReportTexts.OrderMemberHeader },
                                new ExcelListColumn { Header = ReportTexts.AmountHeader, Kind = ExcelListValueKind.Number },
                                new ExcelListColumn { Header = ReportTexts.StatusHeader },
                                new ExcelListColumn { Header = ReportTexts.PaymentStartedHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.PaymentPaidHeader, Kind = ExcelListValueKind.Date },
                                new ExcelListColumn { Header = ReportTexts.RefundedAmountHeader, Kind = ExcelListValueKind.Number }
                            ],
                            Rows =
                            [
                                .. queue.Page.Items.Select(row => (IReadOnlyList<object?>)[row.PaymentNumber, row.OrderNumber, row.MemberName, row.Amount, row.StatusName, row.CreatedAt, row.PaidAt, row.RefundedAmount])
                            ],
                            FooterLine = ReportTexts.FooterLine(DateTime.UtcNow, header.PrintedBy)
                        };
                        result.ResultData = new FileDownloadResult { Content = ExcelListWriter.Build(definition), ContentType = ExcelWorkbookHelper.ContentType };
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.GetPaymentFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the payment settings.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Settings sub-tab.
        /// Request Flow: StorePaymentOfficeController.SavePaymentSettings() -> StorePaymentOfficeService.SavePaymentSettingsAsync() -> IStorePaymentRepository.SaveSettingsAsync().
        /// Validation Details: StorePaymentSettingDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Turning online payment on needs a ready merchant account (the procedure answers -47).
        /// Repository Interaction: Calls IStorePaymentRepository.SaveSettingsAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SavePaymentSettingsAsync(StorePaymentSettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var outcome = await repository.SaveSettingsAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result > 0 ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : StoreOrderService.MapRefusal(outcome.Result);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.SavePaymentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves the MattMoney settings of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the Payment Settings (a copy of Donor's).
        /// Request Flow: StorePaymentOfficeController.SavePaymentAccount() -> StorePaymentOfficeService.SavePaymentAccountAsync() -> IStorePaymentGateway.CheckOrganizationKeyAsync() -> IStorePaymentRepository.SaveAccountAsync().
        /// Validation Details: StorePaymentAccountDTOValidator ran before the action (MattMoney id above 0, Organization Key at most 200 and Application Key at most 64 characters); the request must carry a user.
        /// Business Logic: A server without the passphrase of the keys (32 to 128 characters) answers 503 when a key is sent. A new Organization Key that MattMoney's health check does not accept is refused (UnprocessableEntity
        /// "The Organization Key Was Not Accepted By MattMoney."); an empty key keeps the stored one (also the Application Key). A MattMoney id of another parish is refused (Conflict "The Payment Provider Id Belongs To Another Parish.").
        /// The keys are written once, encrypted in SQL Server with the passphrase, and never answered or logged.
        /// Repository Interaction: Calls IStorePaymentRepository.SaveAccountAsync().
        /// Response Details: Success with "Updated Successfully." and whether the parish can take payments; UnAuthorized; Conflict; UnprocessableEntity; 503; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The settings.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SavePaymentAccountAsync(StorePaymentAccountDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                string passphrase = mattMoney.Value.OrgKeyEncryptionKey;
                string? orgKey = string.IsNullOrWhiteSpace(input.OrgKey) ? null : input.OrgKey.Trim();
                string? appKey = string.IsNullOrWhiteSpace(input.AppKey) ? null : input.AppKey.Trim();
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if ((orgKey is not null || appKey is not null) && (passphrase.Length < PaymentLimits.EncryptionKeyMinLength || passphrase.Length > PaymentLimits.EncryptionKeyMaxLength))
                {
                    (result.StatusCode, result.StatusMessage) = (StatusCodes.Status503ServiceUnavailable, StorePaymentMessages.NotConfigured);
                }
                else if (orgKey is not null && !await storeGateway.CheckOrganizationKeyAsync(orgKey))
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.UnprocessableEntity, StorePaymentMessages.OrgKeyNotAccepted);
                }
                else
                {
                    var outcome = await repository.SaveAccountAsync(new StorePaymentAccountSaveDTO
                    {
                        ProviderOrganizationId = input.ProviderOrganizationId,
                        OrgKey = orgKey,
                        AppKey = appKey,
                        IsCardEnabled = input.IsCardEnabled,
                        IsAchEnabled = input.IsAchEnabled,
                        EncryptionKey = passphrase
                    });
                    (result.StatusCode, result.StatusMessage) = outcome.Result switch
                    {
                        > 0 => (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully),
                        StorePaymentAccountOutcomeResult.ProviderIdTakenResult => (ErrorCodes.Conflict, StorePaymentMessages.ProviderIdTaken),
                        _ => StoreOrderService.MapRefusal(outcome.Result)
                    };
                    result.ResultData = outcome.Result > 0 ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.SavePaymentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Requests a refund of a cancelled paid order or of a return and sends it to the gateway.
        /// </summary>
        /// <remarks>
        /// Purpose: The Refund button.
        /// Request Flow: StorePaymentOfficeController.RequestRefund() -> StorePaymentOfficeService.RequestRefundAsync() -> IStorePaymentRepository.RequestRefundAsync(), IStoreRefundService.SendRefundAsync().
        /// Validation Details: StorePaymentRefundRequestDTOValidator ran before the action; the request must carry a user; the user also needs Read/Write on the returns feature (121).
        /// Business Logic: A gateway without a refund call creates the refund Manual Pending; otherwise the refund is sent after the commit and a failure never undoes the request.
        /// Repository Interaction: Calls IStorePaymentRepository.RequestRefundAsync() and IStoreRefundService.SendRefundAsync().
        /// Response Details: Created with "Refund Requested Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The request.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RequestRefundAsync(StorePaymentRefundRequestDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if ((await authentication.CheckFeatureAccessAsync(ParishFeature.StoreReturns, true)).StatusCode != ErrorCodes.Success)
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.Forbidden, StorePaymentMessages.RefundNotAllowed);
                }
                else
                {
                    var outcome = await repository.RequestRefundAsync(new StorePaymentRefundCreateDTO
                    {
                        OrderId = input.OrderId,
                        ReturnId = input.ReturnId,
                        Amount = input.Amount,
                        Reason = input.Reason,
                        IdempotencyKey = input.IdempotencyKey,
                        ManualOnly = !gateway.SupportsRefund
                    });
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Created, StorePaymentMessages.RefundRequested) : StoreOrderService.MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                    if (outcome.Result == (int)StoreSaveStatus.Done && !outcome.Replayed && outcome.Status == 1 && outcome.RefundId is not null && outcome.AttemptId is not null)
                    {
                        _ = await refunds.SendRefundAsync(new StorePaymentRefundDueResult
                        {
                            RefundId = outcome.RefundId.Value,
                            ParishId = outcome.ParishId ?? userContext.ParishId,
                            AttemptId = outcome.AttemptId.Value,
                            OrderId = outcome.OrderId ?? 0,
                            Amount = outcome.Amount ?? 0m,
                            Currency = outcome.Currency,
                            GatewayReference = outcome.GatewayReference,
                            IdempotencyKey = input.IdempotencyKey
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.SavePaymentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Sends a Failed or Manual Pending refund to the gateway again.
        /// </summary>
        /// <remarks>
        /// Purpose: The Retry Refund button.
        /// Request Flow: StorePaymentOfficeController.RetryRefund() -> StorePaymentOfficeService.RetryRefundAsync() -> IStorePaymentRepository.GetPaymentAsync(), IStoreRefundService.SendRefundAsync().
        /// Validation Details: StorePaymentRefundIdDTOValidator ran before the action; the request must carry a user; the user also needs Read/Write on the returns feature (121).
        /// Business Logic: Only a Failed or Manual Pending refund of the parish; a refund the gateway cannot make stays Manual Pending.
        /// Repository Interaction: Calls IStorePaymentRepository.GetPaymentAsync() and IStoreRefundService.SendRefundAsync().
        /// Response Details: Success with "Refund Sent Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity; 503; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The refund and its payment.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RetryRefundAsync(StorePaymentRefundIdDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if ((await authentication.CheckFeatureAccessAsync(ParishFeature.StoreReturns, true)).StatusCode != ErrorCodes.Success)
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.Forbidden, StorePaymentMessages.RefundNotAllowed);
                }
                else
                {
                    var payment = await repository.GetPaymentAsync(new StorePaymentIdDTO { AttemptId = input.AttemptId });
                    var refund = payment?.Refunds.FirstOrDefault(row => row.RefundId == input.RefundId);
                    if (payment is null || refund is null)
                    {
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.NotFound, StorePaymentMessages.PaymentNotFound);
                    }
                    else if (refund.Status is not (StorePaymentLimits.RefundStatusFailed or StorePaymentLimits.RefundStatusManualPending))
                    {
                        (result.StatusCode, result.StatusMessage) = (ErrorCodes.Conflict, StorePaymentMessages.RefundNotRetryable);
                    }
                    else
                    {
                        var sent = await refunds.SendRefundAsync(new StorePaymentRefundDueResult
                        {
                            RefundId = refund.RefundId,
                            ParishId = userContext.ParishId,
                            AttemptId = payment.Header.AttemptId,
                            OrderId = payment.Header.OrderId,
                            Amount = refund.Amount,
                            Currency = payment.Header.Currency,
                            GatewayReference = payment.Header.GatewayReference,
                            AttemptCount = refund.AttemptCount,
                            IdempotencyKey = refund.RefundNumber
                        });
                        (result.StatusCode, result.StatusMessage) = (sent.StatusCode, sent.StatusMessage);
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.SavePaymentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Closes a refund the office made by hand in the provider's admin.
        /// </summary>
        /// <remarks>
        /// Purpose: The Mark Refund Done button.
        /// Request Flow: StorePaymentOfficeController.MarkRefundDone() -> StorePaymentOfficeService.MarkRefundDoneAsync() -> IStorePaymentRepository.MarkRefundDoneAsync().
        /// Validation Details: StorePaymentRefundDoneDTOValidator ran before the action; the request must carry a user; the user also needs Read/Write on the returns feature (121).
        /// Business Logic: Only a Failed or Manual Pending refund is closed; a reference that looks like a card number is refused.
        /// Repository Interaction: Calls IStorePaymentRepository.MarkRefundDoneAsync().
        /// Response Details: Success with "Refund Marked As Done Successfully."; UnAuthorized; Forbidden; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The refund and the reference.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> MarkRefundDoneAsync(StorePaymentRefundDoneDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else if ((await authentication.CheckFeatureAccessAsync(ParishFeature.StoreReturns, true)).StatusCode != ErrorCodes.Success)
                {
                    (result.StatusCode, result.StatusMessage) = (ErrorCodes.Forbidden, StorePaymentMessages.RefundNotAllowed);
                }
                else
                {
                    var outcome = await repository.MarkRefundDoneAsync(input);
                    (result.StatusCode, result.StatusMessage) = outcome.Result == (int)StoreSaveStatus.Done ? (ErrorCodes.Success, StorePaymentMessages.RefundMarkedDone) : StoreOrderService.MapRefusal(outcome.Result);
                    result.ResultData = outcome.Result == (int)StoreSaveStatus.Done ? outcome : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, StorePaymentLogMessages.SavePaymentFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods
    }
}
