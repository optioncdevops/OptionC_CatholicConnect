namespace CatholicConnect.Parish.Application.Tests.Services.StorePayment
{
    /// <summary>
    /// Tests for <see cref="StorePaymentOfficeService"/>: the reads (settings, queue, payment, report), the settings and account saves (the key is write-only and needs the server
    /// passphrase), and the refunds (request, retry, mark done) that also need the returns right (121), with every refused outcome mapped to its status code and catalog message, the
    /// manual refund of a gateway without a refund call, the unauthenticated refusal without a call and the logged exception path.
    /// </summary>
    public class StorePaymentOfficeServiceTests
    {
        private readonly FakeStorePaymentRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeAccessService _access = new();
        private readonly FakeStoreRefundService _refunds = new();
        private readonly ScriptedPaymentGateway _gateway = new();
        private readonly FakeStorePaymentGateway _storeGateway = new();
        private readonly MessageLogger<StorePaymentOfficeService> _logger = new();

        /// <summary>Gets every refused outcome of the payment procedures with the status code and message the mapping gives it.</summary>
        public static TheoryData<int, int, string> Refusals { get; } = new()
        {
            { (int)StoreSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { (int)StorePaymentRefusal.NotEnabled, ErrorCodes.UnprocessableEntity, StorePaymentMessages.NotEnabled },
            { (int)StorePaymentRefusal.NotPaid, ErrorCodes.Conflict, StorePaymentMessages.NotPaid },
            { (int)StorePaymentRefusal.RefundTooHigh, ErrorCodes.UnprocessableEntity, StorePaymentMessages.RefundTooHigh },
            { (int)StorePaymentRefusal.RefundMethodNotAllowed, ErrorCodes.UnprocessableEntity, StorePaymentMessages.RefundMethodNotAllowed },
            { (int)StorePaymentRefusal.AmountMismatch, ErrorCodes.UnprocessableEntity, StorePaymentMessages.AmountMismatch },
            { (int)StorePaymentRefusal.ProviderUnavailable, StatusCodes.Status503ServiceUnavailable, StorePaymentMessages.ProviderUnavailable },
            { (int)StoreSaleStatus.KeyConflict, ErrorCodes.Conflict, ParishMessages.StoreKeyConflict },
            { (int)StoreSaleStatus.ReferenceInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.StoreReferenceLooksLikeCard }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in test user.</param>
        /// <param name="passphrase">The merchant key passphrase of the settings.</param>
        /// <returns>The service.</returns>
        private StorePaymentOfficeService Service(UserContextData? user = null, string passphrase = "")
        {
            return new StorePaymentOfficeService(_repository, _reports, _access, _refunds, _gateway, _storeGateway, Options.Create(new MattMoneyGatewaySetting { OrgKeyEncryptionKey = passphrase }), user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Each read answers Success with the repository data; a missing payment is 404 with the payment message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reads_ReturnTheRepositoryDataOrNotFound()
        {
            var settings = await Service().GetPaymentSettingsAsync();
            var queue = await Service().GetPaymentsAsync(new StorePaymentQueryDTO { PageNumber = 2, PageSize = 25, SortBy = "amount" });
            var payment = await Service().GetPaymentAsync(new StorePaymentIdDTO { AttemptId = 41 });
            var report = await Service().GetPaymentReportAsync(new StorePaymentReportQueryDTO());
            _repository.Payment = null;
            var missing = await Service().GetPaymentAsync(new StorePaymentIdDTO { AttemptId = 99 });

            Assert.All([settings, queue, payment, report], result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.Settings, settings.ResultData);
            Assert.Same(_repository.Queue, queue.ResultData);
            Assert.Same(_repository.Report, report.ResultData);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(StorePaymentMessages.PaymentNotFound, missing.StatusMessage);
        }

        /// <summary>The queue query is passed on as given: the service does not clamp, truncate or whitelist it.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetPayments_PassesTheQueryOn()
        {
            var query = new StorePaymentQueryDTO { PageNumber = 3, PageSize = 25, Search = "PA-0", SortBy = "status", AttemptStatus = 4 };

            await Service().GetPaymentsAsync(query);

            Assert.Same(query, _repository.ReceivedArgument);
        }

        /// <summary>The export reads the first rows with the letterhead and answers an Excel file, ignoring the paging of the request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportPaymentsAsync_ReturnsAWorkbook()
        {
            var query = new StorePaymentQueryDTO { PageNumber = 4, PageSize = 25, Search = "PA-0", DateFrom = new DateTime(2026, 11, 1) };

            var result = await Service().ExportPaymentsAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.NotEmpty(file.Content);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.Equal(Constant.Paging.DefaultPageNumber, query.PageNumber);
            Assert.Equal(ReportLimits.ExportRowsMax, query.PageSize);
            Assert.Equal(1, _reports.Calls);
        }

        /// <summary>An export with more rows than the limit is refused with 422 and no letterhead is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportPaymentsAsync_TooManyRows_Returns422()
        {
            _repository.Queue.Page.TotalCount = ReportLimits.ExportRowsMax + 1;

            var result = await Service().ExportPaymentsAsync(new StorePaymentQueryDTO());

            Assert.Equal(ErrorCodes.UnprocessableEntity, result.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, result.StatusMessage);
            Assert.Equal(0, _reports.Calls);
        }

        /// <summary>An export of a parish that is gone answers not found.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportPaymentsAsync_ParishGone_AnswersNotFound()
        {
            _reports.Header = null;

            var result = await Service().ExportPaymentsAsync(new StorePaymentQueryDTO());

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, result.StatusMessage);
        }

        /// <summary>The settings save answers "Updated successfully."; a refusal (no ready account, -47) is mapped.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SavePaymentSettings_SavesOrRefuses()
        {
            var saved = await Service().SavePaymentSettingsAsync(new StorePaymentSettingDTO { OnlinePaymentEnabled = true, AllowPayAtPickup = true, PaymentHoldMinutes = 30 });
            _repository.SettingsOutcome = new StoreOutcomeResult { Result = (int)StorePaymentRefusal.NotEnabled };
            var refused = await Service().SavePaymentSettingsAsync(new StorePaymentSettingDTO());

            Assert.Equal(ErrorCodes.Success, saved.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, saved.StatusMessage);
            Assert.Equal(ErrorCodes.UnprocessableEntity, refused.StatusCode);
            Assert.Equal(StorePaymentMessages.NotEnabled, refused.StatusMessage);
        }

        /// <summary>The account save checks a new Organization Key with MattMoney, passes the passphrase of the server (never one of the request), trims the keys and answers only booleans about them.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SavePaymentAccount_ChecksTheKeyUsesTheServerPassphraseAndAnswersNoKey()
        {
            string passphrase = new('p', 32);

            var result = await Service(passphrase: passphrase).SavePaymentAccountAsync(new StorePaymentAccountDTO { ProviderOrganizationId = 5, OrgKey = "  the-merchant-key  ", AppKey = " the-app-key ", IsCardEnabled = true, IsAchEnabled = true });

            var saved = Assert.IsType<StorePaymentAccountSaveDTO>(_repository.ReceivedArgument);
            Assert.Equal((passphrase, "the-merchant-key", "the-app-key", true, true), (saved.EncryptionKey, saved.OrgKey, saved.AppKey, saved.IsCardEnabled, saved.IsAchEnabled));
            Assert.Equal("the-merchant-key", _storeGateway.KeyChecked);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (result.StatusCode, result.StatusMessage));
            var outcome = Assert.IsType<StorePaymentAccountOutcomeResult>(result.ResultData);
            Assert.True(outcome.HasOrgKey && outcome.HasAppKey && outcome.CanPay);
            string json = System.Text.Json.JsonSerializer.Serialize(result);
            Assert.DoesNotContain("the-merchant-key", json, StringComparison.Ordinal);
            Assert.DoesNotContain("the-app-key", json, StringComparison.Ordinal);
        }

        /// <summary>A key MattMoney refuses answers 422 and saves nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SavePaymentAccount_KeyMattMoneyRefuses_Answers422AndSavesNothing()
        {
            _storeGateway.KeyAccepted = false;

            var result = await Service(passphrase: new string('p', 32)).SavePaymentAccountAsync(new StorePaymentAccountDTO { ProviderOrganizationId = 5, OrgKey = "bad", IsCardEnabled = true });

            Assert.Equal((ErrorCodes.UnprocessableEntity, StorePaymentMessages.OrgKeyNotAccepted), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>A MattMoney id of another parish answers 409; an empty Organization Key keeps the stored one and asks MattMoney nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SavePaymentAccount_IdOfAnotherParishIsAConflict_EmptyKeysKeepTheStoredOnes()
        {
            _repository.AccountOutcome = new StorePaymentAccountOutcomeResult { Result = StorePaymentAccountOutcomeResult.ProviderIdTakenResult };

            var taken = await Service(passphrase: new string('p', 32)).SavePaymentAccountAsync(new StorePaymentAccountDTO { ProviderOrganizationId = 5, OrgKey = null, AppKey = "   " });

            Assert.Equal((ErrorCodes.Conflict, StorePaymentMessages.ProviderIdTaken), (taken.StatusCode, taken.StatusMessage));
            Assert.Null(taken.ResultData);
            Assert.Null(_storeGateway.KeyChecked);
            var saved = Assert.IsType<StorePaymentAccountSaveDTO>(_repository.ReceivedArgument);
            Assert.Equal((null, null), (saved.OrgKey, saved.AppKey));
        }

        /// <summary>The MattMoney settings are read without a key; an unknown parish is 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetPaymentAccount_ReturnsTheSettingsWithoutAKeyOrNotFound()
        {
            var found = await Service().GetPaymentAccountAsync();
            _repository.Account = null;
            var missing = await Service().GetPaymentAccountAsync();

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (found.StatusCode, found.StatusMessage));
            Assert.IsType<StorePaymentAccountResult>(found.ResultData);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (missing.StatusCode, missing.StatusMessage));
        }

        /// <summary>A key sent to a server without a usable passphrase answers 503 and saves nothing; no key at all keeps the saved one without a passphrase.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SavePaymentAccount_PassphraseTooShort_Answers503OnlyWhenAKeyIsSent()
        {
            var withKey = await Service(passphrase: "too-short").SavePaymentAccountAsync(new StorePaymentAccountDTO { ProviderOrganizationId = 5, OrgKey = "k" });
            Assert.Equal(StatusCodes.Status503ServiceUnavailable, withKey.StatusCode);
            Assert.Equal(StorePaymentMessages.NotConfigured, withKey.StatusMessage);
            Assert.Empty(_repository.Calls);

            var noKey = await Service(passphrase: "too-short").SavePaymentAccountAsync(new StorePaymentAccountDTO { ProviderOrganizationId = 5, OrgKey = null, IsCardEnabled = true });
            Assert.Equal(ErrorCodes.Success, noKey.StatusCode);
            Assert.Null(((StorePaymentAccountSaveDTO)_repository.ReceivedArgument!).OrgKey);
        }

        /// <summary>A refund request checks the returns right, creates the refund and sends it once; the key reuse and the replay never send again.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RequestRefund_ChecksTheReturnsRightCreatesAndSends()
        {
            var result = await Service().RequestRefundAsync(new StorePaymentRefundRequestDTO { OrderId = 7, Reason = "Cancelled", IdempotencyKey = "RF-7" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal(StorePaymentMessages.RefundRequested, result.StatusMessage);
            Assert.Equal((ParishFeature.StoreReturns, true), Assert.Single(_access.Checks));
            var create = Assert.IsType<StorePaymentRefundCreateDTO>(_repository.ReceivedArgument);
            Assert.False(create.ManualOnly);
            var sent = Assert.Single(_refunds.Sent);
            Assert.Equal(5L, sent.RefundId);
            Assert.Equal(10m, sent.Amount);
            Assert.Equal("RF-7", sent.IdempotencyKey);

            _repository.RefundOutcome.Replayed = true;
            await Service().RequestRefundAsync(new StorePaymentRefundRequestDTO { OrderId = 7, Reason = "Cancelled", IdempotencyKey = "RF-7" });
            Assert.Single(_refunds.Sent);
        }

        /// <summary>A gateway without a refund call creates the refund Manual Pending, and a refund created Manual Pending is not sent.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RequestRefund_GatewayWithoutRefund_IsManual()
        {
            _gateway.CanRefund = false;
            _repository.RefundOutcome.Status = StorePaymentLimits.RefundStatusManualPending;

            var result = await Service().RequestRefundAsync(new StorePaymentRefundRequestDTO { ReturnId = 3, Reason = "Return", IdempotencyKey = "RET-3" });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.True(((StorePaymentRefundCreateDTO)_repository.ReceivedArgument!).ManualOnly);
            Assert.Empty(_refunds.Sent);
        }

        /// <summary>A user without the returns right gets 403 with the refund message for every refund action, and nothing is called.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Refunds_WithoutTheReturnsRight_AreForbidden()
        {
            _access.AccessStatus = ErrorCodes.Forbidden;
            var service = Service();

            ResultArgs[] results = [await service.RequestRefundAsync(new StorePaymentRefundRequestDTO()), await service.RetryRefundAsync(new StorePaymentRefundIdDTO()), await service.MarkRefundDoneAsync(new StorePaymentRefundDoneDTO())];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
                Assert.Equal(StorePaymentMessages.RefundNotAllowed, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
            Assert.Empty(_refunds.Sent);
        }

        /// <summary>Every refused outcome of a refund request answers its status and message and sends nothing.</summary>
        /// <param name="code">The procedure result.</param>
        /// <param name="status">The status code.</param>
        /// <param name="message">The message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task RequestRefund_Refusals_MapToTheirStatusAndMessage(int code, int status, string message)
        {
            _repository.RefundOutcome = new StorePaymentRefundOutcomeResult { Result = code };

            var result = await Service().RequestRefundAsync(new StorePaymentRefundRequestDTO { OrderId = 7, Reason = "x", IdempotencyKey = "K" });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Empty(_refunds.Sent);
        }

        /// <summary>A retry of a manual pending or failed refund sends it again with the payment's reference; another status is a conflict; an unknown refund is 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RetryRefund_SendsOnlyAFailedOrManualRefund()
        {
            var sent = await Service().RetryRefundAsync(new StorePaymentRefundIdDTO { RefundId = 5, AttemptId = 41 });
            var due = Assert.Single(_refunds.Sent);

            Assert.Equal(ErrorCodes.Success, sent.StatusCode);
            Assert.Equal(StorePaymentMessages.RefundSent, sent.StatusMessage);
            Assert.Equal("FAKE-41", due.GatewayReference);
            Assert.Equal(41, due.AttemptId);
            Assert.Equal(12, due.ParishId);
            Assert.Equal("RF-000005", due.IdempotencyKey);

            _repository.Payment!.Refunds[0].Status = StorePaymentLimits.RefundStatusDone;
            var conflict = await Service().RetryRefundAsync(new StorePaymentRefundIdDTO { RefundId = 5, AttemptId = 41 });
            var unknown = await Service().RetryRefundAsync(new StorePaymentRefundIdDTO { RefundId = 99, AttemptId = 41 });

            Assert.Equal(ErrorCodes.Conflict, conflict.StatusCode);
            Assert.Equal(StorePaymentMessages.RefundNotRetryable, conflict.StatusMessage);
            Assert.Equal(ErrorCodes.NotFound, unknown.StatusCode);
            Assert.Single(_refunds.Sent);
        }

        /// <summary>A retry the gateway cannot make answers what the send answered (422 or 503).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task RetryRefund_ReturnsTheSendAnswer()
        {
            _refunds.SendAnswer = new ResultArgs { StatusCode = StatusCodes.Status503ServiceUnavailable, StatusMessage = StorePaymentMessages.ProviderUnavailable };

            var result = await Service().RetryRefundAsync(new StorePaymentRefundIdDTO { RefundId = 5, AttemptId = 41 });

            Assert.Equal(StatusCodes.Status503ServiceUnavailable, result.StatusCode);
            Assert.Equal(StorePaymentMessages.ProviderUnavailable, result.StatusMessage);
        }

        /// <summary>Marking a refund done answers the standard message; a refusal (not failed, card-like reference) is mapped.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MarkRefundDone_ClosesOrRefuses()
        {
            var done = await Service().MarkRefundDoneAsync(new StorePaymentRefundDoneDTO { RefundId = 5, GatewayRefundReference = "ADMIN-77" });
            _repository.DoneOutcome = new StorePaymentRefundRecordResult { Result = (int)StoreSaleStatus.ReferenceInvalid };
            var card = await Service().MarkRefundDoneAsync(new StorePaymentRefundDoneDTO { RefundId = 5, GatewayRefundReference = "4111111111111111" });
            _repository.DoneOutcome = new StorePaymentRefundRecordResult { Result = (int)StoreOrderRefusal.StatusMoveInvalid };
            var wrongState = await Service().MarkRefundDoneAsync(new StorePaymentRefundDoneDTO { RefundId = 5, GatewayRefundReference = "ADMIN-77" });

            Assert.Equal(ErrorCodes.Success, done.StatusCode);
            Assert.Equal(StorePaymentMessages.RefundMarkedDone, done.StatusMessage);
            Assert.Equal(ErrorCodes.UnprocessableEntity, card.StatusCode);
            Assert.Equal(ParishMessages.StoreReferenceLooksLikeCard, card.StatusMessage);
            Assert.Equal(ErrorCodes.Conflict, wrongState.StatusCode);
        }

        /// <summary>A request without a user is refused with UnAuthorized and no call, for every action.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_NoUser_AreUnauthorizedWithoutACall()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetPaymentSettingsAsync(), await service.GetPaymentAccountAsync(), await service.GetPaymentsAsync(new StorePaymentQueryDTO()), await service.GetPaymentAsync(new StorePaymentIdDTO()), await service.GetPaymentReportAsync(new StorePaymentReportQueryDTO()), await service.ExportPaymentsAsync(new StorePaymentQueryDTO()),
                await service.SavePaymentSettingsAsync(new StorePaymentSettingDTO()), await service.SavePaymentAccountAsync(new StorePaymentAccountDTO()), await service.RequestRefundAsync(new StorePaymentRefundRequestDTO()),
                await service.RetryRefundAsync(new StorePaymentRefundIdDTO()), await service.MarkRefundDoneAsync(new StorePaymentRefundDoneDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
                Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            });
            Assert.Empty(_repository.Calls);
            Assert.Empty(_access.Checks);
        }

        /// <summary>A failing repository answers 500 with the standard text and logs the failure, for every action.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Actions_RepositoryThrows_Answer500AndLog()
        {
            _repository.Throws = true;
            var service = Service(passphrase: new string('p', 32));

            ResultArgs[] results =
            [
                await service.GetPaymentSettingsAsync(), await service.GetPaymentsAsync(new StorePaymentQueryDTO()), await service.GetPaymentAsync(new StorePaymentIdDTO()), await service.GetPaymentReportAsync(new StorePaymentReportQueryDTO()), await service.ExportPaymentsAsync(new StorePaymentQueryDTO()),
                await service.SavePaymentSettingsAsync(new StorePaymentSettingDTO()), await service.SavePaymentAccountAsync(new StorePaymentAccountDTO { OrgKey = "k" }), await service.RequestRefundAsync(new StorePaymentRefundRequestDTO()),
                await service.RetryRefundAsync(new StorePaymentRefundIdDTO()), await service.MarkRefundDoneAsync(new StorePaymentRefundDoneDTO())
            ];

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.Equal(results.Length, _logger.Entries.Count(entry => entry.Level == LogLevel.Error));
        }
    }
}
