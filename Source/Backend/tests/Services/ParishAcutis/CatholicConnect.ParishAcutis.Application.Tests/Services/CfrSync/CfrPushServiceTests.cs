namespace CatholicConnect.ParishAcutis.Application.Tests.Services.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrPushService"/>: the order of the pushes, the skip rules (a failed diocese skips its parishes and users, a failed main parish skips its missions and its administrator, the
    /// history of a parent), DIOCESE_NOT_ONBOARDED answered once by syncing the diocese, the dry run (no call, no audit), a failure that never throws, and the password that is never audited, logged or returned.
    /// </summary>
    public class CfrPushServiceTests
    {
        private readonly FakeCfrSyncRepository _repository = new();
        private readonly FakeCfrDataSyncClient _client = new();
        private readonly CapturingLogger<CfrPushService> _logger = new();
        private readonly Guid _run = Guid.NewGuid();

        private CfrPushService Service()
        {
            return new CfrPushService(_repository, _client, new CfrPayloadService(), _logger);
        }

        private CfrPushBatchDTO Batch(bool dryRun, params CfrSyncSourceResult[] rows)
        {
            return new CfrPushBatchDTO { Rows = [.. rows], RunId = _run, DryRun = dryRun };
        }

        [Fact]
        public async Task PushBatchAsync_FullTree_PushesInTheOrderGivenAndAuditsEveryRow()
        {
            var rows = new[] { CfrSyncRows.Diocese(5), CfrSyncRows.Parish(40, 5), CfrSyncRows.Mission(41, 40, 5), CfrSyncRows.DioceseUser(900, 5), CfrSyncRows.ParishUser(901, 40, 5) };

            var results = await Service().PushBatchAsync(Batch(false, rows));

            Assert.Equal(["Diocese", "Parish", "Parish", "User", "User"], _client.SentCalls.Select(call => call.Kind));
            Assert.Equal(5, results.Count);
            Assert.All(results, row => Assert.Equal(CfrSyncConstants.StatusSynced, row.Status));
            Assert.All(results, row => Assert.Equal("Created", row.Outcome));
            Assert.Equal(5, _repository.AuditRows.Count);
            Assert.All(_repository.AuditRows, audit => Assert.True(audit.Success));
            Assert.All(_repository.AuditRows, audit => Assert.Equal(_run, audit.RunId));
            Assert.Equal([CfrSyncEntityType.Diocese, CfrSyncEntityType.Parish, CfrSyncEntityType.Mission, CfrSyncEntityType.DioceseUser, CfrSyncEntityType.ParishUser], _repository.AuditRows.Select(audit => audit.EntityType));
        }

        [Fact]
        public async Task PushBatchAsync_NormalRun_PassesALinkedTokenToEveryCall()
        {
            using var source = new CancellationTokenSource();

            await Service().PushBatchAsync(Batch(false, CfrSyncRows.Diocese(5), CfrSyncRows.DioceseUser(900, 5)), source.Token);

            Assert.Equal(2, _client.Tokens.Count);
            Assert.All(_client.Tokens, token => Assert.True(token.CanBeCanceled));
            Assert.All(_client.Tokens, token => Assert.False(token.IsCancellationRequested));
        }

        [Fact]
        public async Task PushBatchAsync_CallerAlreadyGaveUp_ThrowsBeforeAnyCall()
        {
            using var source = new CancellationTokenSource();
            await source.CancelAsync();

            await Assert.ThrowsAsync<OperationCanceledException>(() => Service().PushBatchAsync(Batch(false, CfrSyncRows.Diocese(5)), source.Token));

            Assert.Empty(_client.SentCalls);
            Assert.Empty(_repository.AuditRows);
        }

        [Fact]
        public void BatchDeadline_IsLongerThanOneRequestAndShorterThanTheWholeBatchWorstCase()
        {
            Assert.True(CfrSyncLimits.BatchDeadlineSeconds > CfrSyncLimits.TimeoutSeconds);
            Assert.True(CfrSyncLimits.BatchDeadlineSeconds < CfrSyncLimits.TimeoutSeconds * CfrSyncLimits.RowsPerBatch);
        }

        [Fact]
        public async Task PushBatchAsync_MissionAfterItsMainParish_SendsTheMainParishIdAndTheDioceseId()
        {
            await Service().PushBatchAsync(Batch(false, CfrSyncRows.Parish(40, 5), CfrSyncRows.Mission(41, 40, 5)));

            var mission = Assert.IsType<CfrParishUpsertDTO>(_client.SentCalls[1].Payload);
            Assert.Equal(41, mission.ProductParishId);
            Assert.Equal(40, mission.ProductMainParishId);
            Assert.Equal(5, mission.ProductDioceseId);
        }

        [Fact]
        public async Task PushBatchAsync_AdministratorRow_SendsTheIdsAsTextAndTheCatholicConnectPassword()
        {
            await Service().PushBatchAsync(Batch(false, CfrSyncRows.ParishUser(901, 40, 5)));

            var user = Assert.IsType<CfrUserUpsertDTO>(Assert.Single(_client.SentCalls).Payload);
            Assert.Equal("901", user.ExternalUserId);
            Assert.Equal("3", user.EntityType);
            Assert.Equal(40, user.ProductOrgId);
            Assert.Equal(CfrSyncRows.Password, user.Password);
        }

        [Fact]
        public async Task PushBatchAsync_DioceseFails_SkipsItsUsersAndAuditsTheSkipButNotAnotherDiocese()
        {
            _client.Responder = (_, payload) => payload is CfrDioceseUpsertDTO { ProductDioceseId: 5 } ? FakeCfrDataSyncClient.Refused(400, "VALIDATION_FAILED", "{}") : FakeCfrDataSyncClient.Created();
            var rows = new[] { CfrSyncRows.Diocese(5), CfrSyncRows.DioceseUser(900, 5), CfrSyncRows.Diocese(6), CfrSyncRows.DioceseUser(901, 6) };

            var results = await Service().PushBatchAsync(Batch(false, rows));

            Assert.Equal(CfrSyncConstants.StatusFailed, results[0].Status);
            Assert.Equal(CfrSyncConstants.StatusSkipped, results[1].Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncDioceseNotEnabled, results[1].Message);
            Assert.Equal(CfrSyncConstants.StatusSynced, results[2].Status);
            Assert.Equal(CfrSyncConstants.StatusSynced, results[3].Status);
            Assert.Equal(["Diocese", "Diocese", "User"], _client.SentCalls.Select(call => call.Kind));
            var skipped = Assert.Single(_repository.AuditRows, audit => audit.Outcome == CfrSyncConstants.OutcomeSkipped);
            Assert.False(skipped.Success);
            Assert.Equal(ParishAcutisMessages.CfrSyncDioceseNotEnabled, skipped.ErrorMessage);
            Assert.Equal(CfrSyncEntityType.DioceseUser, skipped.EntityType);
        }

        [Fact]
        public async Task PushBatchAsync_MainParishFails_SkipsItsMissionAndItsAdministratorButNotAnotherParish()
        {
            _client.Responder = (kind, payload) => payload is CfrParishUpsertDTO { ProductParishId: 40 } ? FakeCfrDataSyncClient.Refused(500, null, "oops") : FakeCfrDataSyncClient.Created();
            var rows = new[] { CfrSyncRows.Parish(40, 5), CfrSyncRows.Parish(50, 5), CfrSyncRows.Mission(41, 40, 5), CfrSyncRows.ParishUser(901, 40, 5), CfrSyncRows.ParishUser(902, 50, 5) };

            var results = await Service().PushBatchAsync(Batch(false, rows));

            Assert.Equal(CfrSyncConstants.StatusFailed, results[0].Status);
            Assert.Equal(CfrSyncConstants.StatusSynced, results[1].Status);
            Assert.Equal(CfrSyncConstants.StatusSkipped, results[2].Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncMainParishNotSynced, results[2].Message);
            Assert.Equal(CfrSyncConstants.StatusSkipped, results[3].Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncParishNotEnabled, results[3].Message);
            Assert.Equal(CfrSyncConstants.StatusSynced, results[4].Status);
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData((byte)0, true)]
        [InlineData((byte)1, false)]
        public async Task PushBatchAsync_UserWhoseOrganizationIsNotEnabled_IsSkippedAndAnEnabledOneIsPushed(byte? parentState, bool skipped)
        {
            var user = CfrSyncRows.ParishUser(910, 40, 5);
            user.ParentState = parentState;

            var results = await Service().PushBatchAsync(Batch(false, user));

            Assert.Equal(skipped ? CfrSyncConstants.StatusSkipped : CfrSyncConstants.StatusSynced, results[0].Status);
            if (skipped)
            {
                Assert.Equal(ParishAcutisMessages.CfrSyncParishNotEnabled, results[0].Message);
            }
        }

        [Fact]
        public async Task PushBatchAsync_FailedMission_SkipsItsAdministrator()
        {
            _client.Responder = (kind, payload) => payload is CfrParishUpsertDTO { ProductParishId: 41 } ? FakeCfrDataSyncClient.Refused(422, "MAIN_PARISH_INVALID", "{}") : FakeCfrDataSyncClient.Created();

            var results = await Service().PushBatchAsync(Batch(false, CfrSyncRows.Mission(41, 40, 5), CfrSyncRows.ParishUser(903, 41, 5, 40)));

            Assert.Equal("MAIN_PARISH_INVALID", results[0].ErrorCode);
            Assert.Equal(CfrSyncConstants.StatusSkipped, results[1].Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncParishNotEnabled, results[1].Message);
        }

        [Fact]
        public async Task PushBatchAsync_ParentFailedInAnEarlierBatch_SkipsTheRowFromTheHistoryOfTheParent()
        {
            var parish = CfrSyncRows.Mission(41, 40, 5);
            parish.ParentState = 0;

            var results = await Service().PushBatchAsync(Batch(false, parish));

            Assert.Equal(CfrSyncConstants.StatusSkipped, Assert.Single(results).Status);
            Assert.Empty(_client.SentCalls);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(1)]
        public async Task PushBatchAsync_ParentNeverPushedOrSynced_IsPushed(int? parentState)
        {
            var parish = CfrSyncRows.Mission(41, 40, 5);
            parish.ParentState = parentState;

            var results = await Service().PushBatchAsync(Batch(false, parish));

            Assert.Equal(CfrSyncConstants.StatusSynced, Assert.Single(results).Status);
        }

        [Fact]
        public async Task PushBatchAsync_ParentSyncedEarlierInTheSameBatch_WinsOverTheHistory()
        {
            var parish = CfrSyncRows.Mission(41, 40, 5);
            parish.ParentState = 0;

            var results = await Service().PushBatchAsync(Batch(false, CfrSyncRows.Parish(40, 5), parish));

            Assert.All(results, row => Assert.Equal(CfrSyncConstants.StatusSynced, row.Status));
        }

        [Fact]
        public async Task PushRowAsync_DioceseNotOnboarded_SyncsTheDioceseAndSendsTheParishAgainOnce()
        {
            int parishCalls = 0;
            _client.Responder = (kind, _) => kind == "Parish" && ++parishCalls == 1 ? FakeCfrDataSyncClient.Refused(422, CfrSyncConstants.DioceseNotOnboarded, "{}") : FakeCfrDataSyncClient.Created();
            _repository.DioceseRows[5] = CfrSyncRows.Diocese(5);

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.Parish(40, 5), RunId = _run });

            Assert.Equal(["Parish", "Diocese", "Parish"], _client.SentCalls.Select(call => call.Kind));
            Assert.Equal(CfrSyncConstants.StatusSynced, result.Status);
            Assert.Equal(2, _repository.AuditRows.Count);
            Assert.Equal([CfrSyncEntityType.Diocese, CfrSyncEntityType.Parish], _repository.AuditRows.Select(audit => audit.EntityType));
            var query = Assert.Single(_repository.SourceQueries);
            Assert.Equal(CfrSyncScope.Row, query.Scope);
            Assert.Equal(CfrSyncEntityType.Diocese, query.EntityType);
            Assert.Equal(5, query.EntityId);
        }

        [Fact]
        public async Task PushRowAsync_DioceseNotOnboardedAgain_IsNotSentAThirdTime()
        {
            _client.Responder = (kind, _) => kind == "Parish" ? FakeCfrDataSyncClient.Refused(422, CfrSyncConstants.DioceseNotOnboarded, "{}") : FakeCfrDataSyncClient.Created();
            _repository.DioceseRows[5] = CfrSyncRows.Diocese(5);

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.Parish(40, 5), RunId = _run });

            Assert.Equal(["Parish", "Diocese", "Parish"], _client.SentCalls.Select(call => call.Kind));
            Assert.Equal(CfrSyncConstants.StatusFailed, result.Status);
            Assert.Equal(CfrSyncConstants.DioceseNotOnboarded, result.ErrorCode);
        }

        [Fact]
        public async Task PushRowAsync_DioceseNotOnboardedAndTheDioceseFails_StopsAndSaysSo()
        {
            _client.Responder = (kind, _) => kind == "Parish" ? FakeCfrDataSyncClient.Refused(422, CfrSyncConstants.DioceseNotOnboarded, "{}") : FakeCfrDataSyncClient.Refused(400, "VALIDATION_FAILED", "{}");
            _repository.DioceseRows[5] = CfrSyncRows.Diocese(5);

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.Parish(40, 5), RunId = _run });

            Assert.Equal(["Parish", "Diocese"], _client.SentCalls.Select(call => call.Kind));
            Assert.Equal(CfrSyncConstants.StatusFailed, result.Status);
            Assert.Contains(ParishAcutisMessages.CfrSyncDioceseFirstFailed, result.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task PushRowAsync_DioceseNotOnboardedAndTheDioceseIsGone_IsAFailureWithoutASecondCall()
        {
            _client.Responder = (kind, _) => FakeCfrDataSyncClient.Refused(422, CfrSyncConstants.DioceseNotOnboarded, "{}");

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.Parish(40, 5), RunId = _run });

            Assert.Equal(["Parish"], _client.SentCalls.Select(call => call.Kind));
            Assert.Equal(CfrSyncConstants.StatusFailed, result.Status);
        }

        [Fact]
        public async Task PushRowAsync_DioceseNotOnboardedAndNoDioceseIdentity_IsSkippedAsDioceseNotSyncedWithoutPushingTheDiocese()
        {
            _client.DioceseConfigured = false;
            _client.Responder = (kind, _) => FakeCfrDataSyncClient.Refused(422, CfrSyncConstants.DioceseNotOnboarded, "{}");
            _repository.DioceseRows[5] = CfrSyncRows.Diocese(5);

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.Parish(40, 5), RunId = _run });

            Assert.Equal(["Parish"], _client.SentCalls.Select(call => call.Kind));
            Assert.Equal(CfrSyncConstants.StatusSkipped, result.Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncDioceseNotSynced, result.Message);
            Assert.Empty(_repository.SourceQueries);
            var audit = Assert.Single(_repository.AuditRows);
            Assert.False(audit.Success);
            Assert.Equal(CfrSyncConstants.OutcomeSkipped, audit.Outcome);
        }

        [Fact]
        public async Task PushRowAsync_DioceseNotOnboarded_ReadsTheDioceseOfTheDioceseKindAndAuditsItAsADioceseRow()
        {
            int calls = 0;
            _client.Responder = (kind, _) => kind == "Parish" && ++calls == 1 ? FakeCfrDataSyncClient.Refused(422, CfrSyncConstants.DioceseNotOnboarded, "{}") : FakeCfrDataSyncClient.Created();
            _repository.DioceseRows[5] = CfrSyncRows.Diocese(5);

            await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.Parish(40, 5), RunId = _run });

            var query = Assert.Single(_repository.SourceQueries);
            Assert.Equal(CfrSyncKind.Diocese, query.Kind);
            Assert.Contains(_repository.AuditRows, audit => audit.EntityType == CfrSyncEntityType.Diocese && audit.EntityId == 5 && audit.Success);
        }

        [Fact]
        public async Task PushBatchAsync_Users_SignInWithTheIdentityOfTheirOwnKind()
        {
            await Service().PushBatchAsync(Batch(false, CfrSyncRows.DioceseUser(900, 5), CfrSyncRows.ParishUser(900, 40, 5), CfrSyncRows.ParishUser(901, 41, 5, 40)));

            Assert.Equal([CfrSyncKind.Diocese, CfrSyncKind.Parish, CfrSyncKind.Parish], _client.Kinds);
            var first = Assert.IsType<CfrUserUpsertDTO>(_client.SentCalls[0].Payload);
            var second = Assert.IsType<CfrUserUpsertDTO>(_client.SentCalls[1].Payload);
            Assert.Equal("900", first.ExternalUserId);
            Assert.Equal("900", second.ExternalUserId);
            Assert.Equal("2", first.EntityType);
            Assert.Equal("3", second.EntityType);
            Assert.Equal(5, first.ProductOrgId);
            Assert.Equal(40, second.ProductOrgId);
            Assert.Equal([CfrSyncEntityType.DioceseUser, CfrSyncEntityType.ParishUser, CfrSyncEntityType.ParishUser], _repository.AuditRows.Select(audit => audit.EntityType));
        }

        [Fact]
        public async Task PushBatchAsync_ParishKindBatch_DoesNotSkipAParishBecauseOfTheDioceseHistory()
        {
            var parish = CfrSyncRows.Parish(40, 5);
            parish.ParentState = 0;

            var results = await Service().PushBatchAsync(Batch(false, parish));

            Assert.Equal(CfrSyncConstants.StatusSynced, Assert.Single(results).Status);
        }

        [Fact]
        public async Task PushBatchAsync_DryRun_BuildsEveryPayloadCallsNothingAndWritesNoAudit()
        {
            var cut = CfrSyncRows.Diocese(5);
            cut.AddressLine1 = new string('a', 300);
            var noLastName = CfrSyncRows.DioceseUser(900, 5);
            noLastName.LastName = null;
            var badName = CfrSyncRows.Parish(40, 5);
            badName.Name = " ";
            var rows = new[] { cut, badName, CfrSyncRows.Mission(41, 40, 5), noLastName, CfrSyncRows.ParishUser(901, 41, 5, 40) };

            var results = await Service().PushBatchAsync(Batch(true, rows));

            Assert.Empty(_client.SentCalls);
            Assert.Empty(_repository.AuditRows);
            Assert.Equal(0, _repository.Calls);
            Assert.Equal(CfrSyncConstants.StatusWouldSend, results[0].Status);
            Assert.Equal("Address Cut To 255 Characters.", results[0].Message);
            Assert.Equal(CfrSyncConstants.StatusFailed, results[1].Status);
            Assert.Equal(CfrSyncConstants.ValidationFailed, results[1].ErrorCode);
            Assert.Equal(CfrSyncConstants.StatusSkipped, results[2].Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncMainParishNotSynced, results[2].Message);
            Assert.Equal(CfrSyncConstants.StatusSkipped, results[3].Status);
            Assert.Equal(ParishAcutisMessages.CfrSyncUserLastNameMissing, results[3].Message);
            Assert.Equal(CfrSyncConstants.StatusSkipped, results[4].Status);
            Assert.Null(results[0].HttpStatus);
        }

        [Fact]
        public async Task PushBatchAsync_DryRunOfAValidTree_WouldSendEveryRow()
        {
            var results = await Service().PushBatchAsync(Batch(true, CfrSyncRows.Diocese(5), CfrSyncRows.Parish(40, 5), CfrSyncRows.DioceseUser(900, 5)));

            Assert.All(results, row => Assert.Equal(CfrSyncConstants.StatusWouldSend, row.Status));
            Assert.Empty(_client.SentCalls);
        }

        [Fact]
        public async Task PushRowAsync_UserWithoutLastName_IsNotSentAndIsAuditedAsSkipped()
        {
            var row = CfrSyncRows.DioceseUser(900, 5);
            row.LastName = string.Empty;

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = row, RunId = _run });

            Assert.Empty(_client.SentCalls);
            Assert.Equal(CfrSyncConstants.StatusSkipped, result.Status);
            var audit = Assert.Single(_repository.AuditRows);
            Assert.False(audit.Success);
            Assert.Equal(CfrSyncConstants.OutcomeSkipped, audit.Outcome);
            Assert.Equal(ParishAcutisMessages.CfrSyncUserLastNameMissing, audit.ErrorMessage);
            Assert.Equal("900", audit.Identifier);
            Assert.Equal(CfrSyncEntityType.DioceseUser, audit.EntityType);
            Assert.Equal(900, audit.EntityId);
            Assert.Equal(5, audit.ParentDioceseId);
        }

        [Fact]
        public async Task PushRowAsync_ClientThrows_ReturnsAFailedRowLogsAndStillAudits()
        {
            _client.Throws = true;

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.DioceseUser(900, 5), RunId = _run });

            Assert.Equal(CfrSyncConstants.StatusFailed, result.Status);
            Assert.Equal(CfrSyncConstants.RequestFailed, result.ErrorCode);
            Assert.Equal(ParishAcutisMessages.CfrSyncRequestFailed, result.Message);
            Assert.NotEmpty(_logger.Entries);
            var audit = Assert.Single(_repository.AuditRows);
            Assert.False(audit.Success);
            Assert.Equal(CfrSyncConstants.RequestFailed, audit.ErrorCode);
        }

        [Fact]
        public async Task PushRowAsync_AuditWriteThrows_StillReturnsTheRowAndLogs()
        {
            _repository.AuditThrows = true;

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.Diocese(5), RunId = _run });

            Assert.Equal(CfrSyncConstants.StatusSynced, result.Status);
            Assert.NotEmpty(_logger.Entries);
        }

        [Fact]
        public async Task PushRowAsync_CfrRefusal_KeepsTheStatusTheCodeAndTheBody()
        {
            _client.Responder = (_, _) => FakeCfrDataSyncClient.Refused(422, "ORG_NOT_ONBOARDED", "{\"statusMessage\":\"No\"}");

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.DioceseUser(900, 5), RunId = _run });

            Assert.Equal(CfrSyncConstants.StatusFailed, result.Status);
            Assert.Equal("ORG_NOT_ONBOARDED", result.ErrorCode);
            Assert.Equal(422, result.HttpStatus);
            // The diocese user row carries a password, so the CFR body is never echoed (it could repeat the password): only the status stays in the message.
            Assert.Equal("CFR Answered With Status 422.", result.Message);
        }

        [Fact]
        public async Task PushRowAsync_RefusalWithoutACode_UsesTheGenericHttpCode()
        {
            _client.Responder = (_, _) => FakeCfrDataSyncClient.Refused(502, null, "<html>Bad Gateway</html>");

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.Diocese(5), RunId = _run });

            Assert.Equal(CfrSyncConstants.HttpFailed, result.ErrorCode);
        }

        [Theory]
        [InlineData("{\"echo\":\"p\u0040ss\"}")]
        [InlineData("{\"echo\":\"Secr\"}")]
        [InlineData("a\\\"b")]
        public async Task PushRowAsync_RefusalOfARowWithAPassword_NeverCarriesTheBodyOfCfr(string body)
        {
            _client.Responder = (_, _) => FakeCfrDataSyncClient.Refused(400, "VALIDATION_FAILED", body);

            var failed = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.DioceseUser(900, 5), RunId = _run });

            Assert.StartsWith("CFR Answered With Status 400.", failed.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(body, failed.Message, StringComparison.Ordinal);
            Assert.All(_repository.AuditRows, audit => Assert.DoesNotContain(body, audit.ErrorMessage ?? string.Empty, StringComparison.Ordinal));
        }

        [Fact]
        public async Task PushRowAsync_RefusalOfARowWithoutAPassword_ShowsTheBodyCutAfterTheCheck()
        {
            _client.Responder = (_, _) => FakeCfrDataSyncClient.Refused(400, "VALIDATION_FAILED", new string('x', CfrSyncLimits.ErrorBodyMaxLength + 50));

            var failed = await Service().PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.Diocese(5), RunId = _run });

            Assert.Contains(new string('x', CfrSyncLimits.ErrorBodyMaxLength), failed.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(new string('x', CfrSyncLimits.ErrorBodyMaxLength + 1), failed.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task PushRowAsync_PasswordNeverReachesTheAuditTheLogsOrTheResult()
        {
            _client.Responder = (_, _) => FakeCfrDataSyncClient.Refused(400, "VALIDATION_FAILED", "{\"errors\":[{\"field\":\"password\",\"message\":\"Bad " + CfrSyncRows.Password + " value\"}]}");
            var service = Service();

            var failed = await service.PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.DioceseUser(900, 5), RunId = _run });
            _client.Throws = true;
            var thrown = await service.PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.ParishUser(901, 40, 5), RunId = _run });
            _repository.AuditThrows = true;
            _client.Throws = false;
            var auditFailure = await service.PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.ParishUser(902, 40, 5), RunId = _run });
            var dry = await service.PushRowAsync(new CfrPushRowDTO { Row = CfrSyncRows.ParishUser(903, 40, 5), RunId = _run, DryRun = true });

            Assert.Contains("400", failed.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("value", failed.Message, StringComparison.Ordinal);
            string everything = string.Join("|", new[] { failed, thrown, auditFailure, dry }.Select(row => CommonMethods.SerializeObject(row)))
                + string.Join("|", _repository.AuditRows.Select(audit => CommonMethods.SerializeObject(audit)))
                + string.Join("|", _logger.Entries);
            Assert.DoesNotContain(CfrSyncRows.Password, everything, StringComparison.Ordinal);
        }

        [Fact]
        public async Task PushRowAsync_LongTextsAreCutToTheAuditColumns()
        {
            var row = CfrSyncRows.Diocese(5);
            row.DisplayName = new string('n', 400);
            _client.Responder = (_, _) => FakeCfrDataSyncClient.Refused(400, new string('c', 80), new string('b', 300));

            await Service().PushRowAsync(new CfrPushRowDTO { Row = row, RunId = _run });

            var audit = Assert.Single(_repository.AuditRows);
            Assert.Equal(CfrSyncLimits.DisplayNameMaxLength, audit.DisplayName!.Length);
            Assert.Equal(CfrSyncLimits.ErrorCodeMaxLength, audit.ErrorCode!.Length);
            Assert.True(audit.ErrorMessage!.Length <= CfrSyncLimits.ErrorMessageMaxLength);
        }

        [Fact]
        public async Task PushRowAsync_SyncedRow_HasNoErrorMessageInTheAudit()
        {
            var row = CfrSyncRows.Diocese(5);
            row.AddressLine1 = new string('a', 300);

            var result = await Service().PushRowAsync(new CfrPushRowDTO { Row = row, RunId = _run });

            Assert.Equal("Address Cut To 255 Characters.", result.Message);
            Assert.Null(Assert.Single(_repository.AuditRows).ErrorMessage);
        }

        [Fact]
        public async Task PushBatchAsync_NoRows_ReturnsNothing()
        {
            Assert.Empty(await Service().PushBatchAsync(Batch(false)));
            Assert.Empty(_client.SentCalls);
        }

        [Fact]
        public async Task Push_NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().PushBatchAsync(null!));
            await Assert.ThrowsAsync<ArgumentNullException>(() => Service().PushRowAsync(null!));
        }
    }
}
