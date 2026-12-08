namespace CatholicConnect.JobPortal.Application.Tests.Services.BackgroundJob
{
    /// <summary>
    /// Hand-written fake of IBackgroundJobRepository: answers the lease, the alert batches, the mail batch and the clean-up batches a test sets, in order, and
    /// records every call.
    /// </summary>
    public sealed class FakeBackgroundJobRepository: IBackgroundJobRepository
    {
        /// <summary>Gets or sets the answer of TakeLeaseAsync.</summary>
        public AlertResult Lease { get; set; } = new() { Result = (int)AlertStatus.Done };

        /// <summary>Gets the alert batches to answer, in order (an empty batch once they are used up).</summary>
        public Queue<AlertBatchResult> Batches { get; } = new();

        /// <summary>Gets or sets the answer of ClaimMailBatchAsync.</summary>
        public MailBatchResult Mail { get; set; } = new() { Result = (int)AlertStatus.Done };

        /// <summary>Gets the clean-up batches to answer, in order (an empty batch once they are used up).</summary>
        public Queue<CleanupBatchResult> Cleanups { get; } = new();

        /// <summary>Gets or sets a value indicating whether RunAlertBatchAsync throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the names of the methods called, in order.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets the lease of the first call.</summary>
        public JobLeaseDTO? FirstLease { get; private set; }

        /// <summary>Gets the last mail batch asked for.</summary>
        public MailBatchDTO? MailInput { get; private set; }

        /// <summary>Records the lease and answers the configured one.</summary>
        /// <param name="lease">The lease.</param>
        /// <returns>The configured answer.</returns>
        public Task<AlertResult> TakeLeaseAsync(JobLeaseDTO lease)
        {
            Calls.Add(nameof(TakeLeaseAsync));
            FirstLease = lease;
            return Task.FromResult(Lease);
        }

        /// <summary>Records the release.</summary>
        /// <param name="lease">The lease.</param>
        /// <returns>1.</returns>
        public Task<AlertResult> ReleaseLeaseAsync(JobLeaseDTO lease)
        {
            Calls.Add(nameof(ReleaseLeaseAsync));
            return Task.FromResult(new AlertResult { Result = (int)AlertStatus.Done });
        }

        /// <summary>Answers the next configured alert batch.</summary>
        /// <param name="batch">The batch.</param>
        /// <returns>The next batch, or an empty one.</returns>
        public Task<AlertBatchResult> RunAlertBatchAsync(JobBatchDTO batch)
        {
            Calls.Add(nameof(RunAlertBatchAsync));
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Batches.Count > 0 ? Batches.Dequeue() : new AlertBatchResult { Result = (int)AlertStatus.Done });
        }

        /// <summary>Answers the configured mail batch.</summary>
        /// <param name="batch">The batch.</param>
        /// <returns>The configured answer.</returns>
        public Task<MailBatchResult> ClaimMailBatchAsync(MailBatchDTO batch)
        {
            Calls.Add(nameof(ClaimMailBatchAsync));
            MailInput = batch;
            return Task.FromResult(Mail);
        }

        /// <summary>Answers the next configured clean-up batch.</summary>
        /// <param name="batch">The batch.</param>
        /// <returns>The next batch, or an empty one.</returns>
        public Task<CleanupBatchResult> CleanupAsync(CleanupBatchDTO batch)
        {
            Calls.Add(nameof(CleanupAsync));
            return Task.FromResult(Cleanups.Count > 0 ? Cleanups.Dequeue() : new CleanupBatchResult { Result = (int)AlertStatus.Done });
        }
    }

    /// <summary>
    /// Tests for <see cref="BackgroundJobService"/> (PHASE.md D6-8 to D6-16): the lease refused, the alert batches until none is due or the limit, a failing
    /// account logged with ids only and the round going on, a lost lease stopping the round, the mail step off by either switch and without an address, the
    /// digest of an adult account, a failed send, no personal data in any log line, the clean-up batches and an exception that never escapes.
    /// </summary>
    public class BackgroundJobServiceTests
    {
        private const string Email = "dora@example.invalid";

        private const string FirstName = "Dora";

        private const string AlertName = "Organ <b>";

        private readonly FakeBackgroundJobRepository _repository = new();

        private readonly FakeSmtpMailService _mail = new();

        private readonly RecordingLogger<BackgroundJobService> _logger = new();

        private readonly BackgroundJobSetting _setting = new() { Enabled = true, AlertBatchSize = 200, MaxAlertBatchesPerRound = 50, CleanupBatchSize = 1000, MaxCleanupBatchesPerRound = 20 };

        private readonly NoticeMailSetting _mailSetting = new() { Enabled = false, AppUrl = "https://jobs.example.invalid" };

        private readonly SmtpMailConfig _smtp = new() { SendMailFlag = "0" };

        /// <summary>Builds the service.</summary>
        /// <returns>The service.</returns>
        private BackgroundJobService Service()
        {
            return new BackgroundJobService(_repository, _mail, Options.Create(_setting), Options.Create(_mailSetting), Options.Create(_smtp), _logger);
        }

        /// <summary>Switches mail on and answers one adult recipient with a kind-9 and a kind-1 notice.</summary>
        private void MailOn()
        {
            _mailSetting.Enabled = true;
            _smtp.SendMailFlag = "1";
            _repository.Mail = new MailBatchResult
            {
                Result = (int)AlertStatus.Done,
                Recipients = [new MailRecipientResult { AccountId = 11, Email = Email, FirstName = FirstName }],
                Notices =
                [
                    new MailNoticeResult { AccountId = 11, Kind = (int)NoticeKind.NewAlertJobs, Count = 1, AlertName = AlertName },
                    new MailNoticeResult { AccountId = 11, Kind = (int)NoticeKind.NewApplication, Count = 1, JobTitle = "Organist" }
                ]
            };
        }

        [Fact]
        public async Task RunRoundAsync_LeaseHeldByAnother_DoesNothingAndLogsInformation()
        {
            _repository.Lease = new AlertResult { Result = (int)AlertStatus.LeaseHeld };

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.False(round.LeaseTaken);
            Assert.Equal([nameof(IBackgroundJobRepository.TakeLeaseAsync)], _repository.Calls);
            var entry = Assert.Single(_logger.Entries);
            Assert.Equal((LogLevel.Information, JobPortalLogMessages.BackgroundRoundSkipped), (entry.Level, entry.Message));
        }

        [Fact]
        public async Task RunRoundAsync_RunsBatchesUntilOneIsNotFull_CleansAndReleases()
        {
            _repository.Batches.Enqueue(new AlertBatchResult { Result = 1, AlertsClaimed = 200, AlertsRun = 200, JobsSent = 900, NoticesWritten = 150, NoticesRaised = 10 });
            _repository.Batches.Enqueue(new AlertBatchResult { Result = 1, AlertsClaimed = 20, AlertsRun = 19, AlertsFailed = 1, JobsSent = 30, NoticesWritten = 5 });
            _repository.Cleanups.Enqueue(new CleanupBatchResult { Result = 1, NoticesDeleted = 1000 });
            _repository.Cleanups.Enqueue(new CleanupBatchResult { Result = 1, NoticesDeleted = 7, SentDeleted = 3 });

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.Equal((true, false, false, 2, 219, 1, 930, 155, 10, 1007, 3), (round.LeaseTaken, round.LeaseLost, round.Failed, round.AlertBatches, round.AlertsRun, round.AlertsFailed, round.JobsSent, round.NoticesWritten, round.NoticesRaised, round.NoticesDeleted, round.SentDeleted));
            Assert.Equal(["TakeLeaseAsync", "RunAlertBatchAsync", "RunAlertBatchAsync", "CleanupAsync", "CleanupAsync", "ReleaseLeaseAsync"], _repository.Calls);
            Assert.Equal((JobAlertLimits.LeaseName, "h1", 10), (_repository.FirstLease!.Name, _repository.FirstLease.Holder, _repository.FirstLease.LeaseMinutes));
            Assert.Equal(2, _logger.Entries.Count(entry => entry.Level == LogLevel.Information));
        }

        [Fact]
        public async Task RunRoundAsync_StopsAtTheBatchLimitOfTheRound()
        {
            _setting.MaxAlertBatchesPerRound = 2;
            _setting.MaxCleanupBatchesPerRound = 1;
            for (int i = 0; i < 5; i++)
            {
                _repository.Batches.Enqueue(new AlertBatchResult { Result = 1, AlertsClaimed = 200 });
                _repository.Cleanups.Enqueue(new CleanupBatchResult { Result = 1, NoticesDeleted = 1000 });
            }

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.Equal(2, round.AlertBatches);
            Assert.Equal(1, _repository.Calls.Count(call => call == nameof(IBackgroundJobRepository.CleanupAsync)));
        }

        [Fact]
        public async Task RunRoundAsync_AFailingAccount_IsLoggedWithIdsOnlyAndTheRoundGoesOn()
        {
            _repository.Batches.Enqueue(new AlertBatchResult { Result = 1, AlertsClaimed = 200, AlertsFailed = 3, FailedAccountId = 4711, FailedErrorNumber = 8115 });
            _repository.Batches.Enqueue(new AlertBatchResult { Result = 1, AlertsClaimed = 1, AlertsRun = 1 });

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.Equal((2, 3, false), (round.AlertBatches, round.AlertsFailed, round.Failed));
            var error = Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Error);
            Assert.Contains("4711", error.Message, StringComparison.Ordinal);
            Assert.Contains("8115", error.Message, StringComparison.Ordinal);
            Assert.Null(error.Exception);
        }

        [Fact]
        public async Task RunRoundAsync_LeaseLostInABatch_StopsWithoutCleanupOrRelease()
        {
            _repository.Batches.Enqueue(new AlertBatchResult { Result = 1, AlertsClaimed = 200 });
            _repository.Batches.Enqueue(new AlertBatchResult { Result = (int)AlertStatus.LeaseHeld });
            MailOn();

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.Equal((true, 1, false), (round.LeaseLost, round.AlertBatches, round.MailStepRan));
            Assert.DoesNotContain(nameof(IBackgroundJobRepository.CleanupAsync), _repository.Calls);
            Assert.DoesNotContain(nameof(IBackgroundJobRepository.ReleaseLeaseAsync), _repository.Calls);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Warning);
        }

        [Theory]
        [InlineData(false, "1")]
        [InlineData(true, "0")]
        [InlineData(false, "0")]
        public async Task RunRoundAsync_MailOffByEitherSwitch_ClaimsAndSendsNothing(bool enabled, string flag)
        {
            MailOn();
            _mailSetting.Enabled = enabled;
            _smtp.SendMailFlag = flag;

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.False(round.MailStepRan);
            Assert.DoesNotContain(nameof(IBackgroundJobRepository.ClaimMailBatchAsync), _repository.Calls);
            Assert.Equal(0, _mail.Mails);
        }

        [Theory]
        [InlineData("  ")]
        [InlineData("<set-at-deployment>")]
        [InlineData("javascript:alert(1)")]
        [InlineData("/job-portal")]
        [InlineData("ftp://jobs.example.invalid")]
        public async Task RunRoundAsync_MailOnWithoutAnAbsoluteHttpAddress_SendsNothingAndWarns(string appUrl)
        {
            MailOn();
            _mailSetting.AppUrl = appUrl;

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.False(round.MailStepRan);
            Assert.Equal(0, _mail.Mails);
            Assert.DoesNotContain(nameof(IBackgroundJobRepository.ClaimMailBatchAsync), _repository.Calls);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Warning && entry.Message == JobPortalLogMessages.NoticeMailNoAppUrl);
        }

        [Theory]
        [InlineData("https://jobs.example.invalid/portal")]
        [InlineData("http://localhost:5190")]
        public async Task RunRoundAsync_MailOnWithAnAbsoluteHttpAddress_Sends(string appUrl)
        {
            MailOn();
            _mailSetting.AppUrl = appUrl;

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.Equal((true, 1), (round.MailStepRan, round.MailsSent));
            Assert.Contains($"href=\"{appUrl}\"", _mail.Body, StringComparison.Ordinal);
            Assert.DoesNotContain(_logger.Entries, entry => entry.Message == JobPortalLogMessages.NoticeMailNoAppUrl);
        }

        [Fact]
        public async Task RunRoundAsync_MailOn_SendsOneDigestPerRecipientWithTheEncodedSentences()
        {
            MailOn();
            _mailSetting.MaxAgeHours = 12;
            _mailSetting.BatchSize = 30;

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.Equal((true, 1, 0), (round.MailStepRan, round.MailsSent, round.MailsFailed));
            Assert.Equal((Email, "You have 2 new notices in Job Portal."), (_mail.To, _mail.Subject));
            Assert.Contains("Dear Dora,", _mail.Body, StringComparison.Ordinal);
            Assert.Contains("<li>1 new job matches your alert &quot;Organ &lt;b&gt;&quot;.</li>", _mail.Body, StringComparison.Ordinal);
            Assert.Contains("<li>A new application for Organist.</li>", _mail.Body, StringComparison.Ordinal);
            Assert.Contains("href=\"https://jobs.example.invalid\"", _mail.Body, StringComparison.Ordinal);
            Assert.Equal((30, 12), (_repository.MailInput!.BatchSize, _repository.MailInput.MaxAgeHours));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task RunRoundAsync_ASendFails_IsCountedAndLoggedWithoutPersonalData(bool throws)
        {
            MailOn();
            _mail.Sent = false;
            _mail.Throws = throws;

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.Equal((0, 1, false), (round.MailsSent, round.MailsFailed, round.Failed));
            var warning = Assert.Single(_logger.Entries, entry => entry.Level == LogLevel.Warning);
            Assert.Contains("11", warning.Message, StringComparison.Ordinal);
            Assert.Null(warning.Exception);
            Assert.All(_logger.Entries, entry => Assert.False(entry.Message.Contains(Email, StringComparison.OrdinalIgnoreCase) || entry.Message.Contains(FirstName, StringComparison.Ordinal) || entry.Message.Contains("Organ", StringComparison.Ordinal)));
        }

        [Fact]
        public async Task RunRoundAsync_RepositoryThrows_NeverThrowsAndLogsTheError()
        {
            _repository.Throws = true;

            var round = await Service().RunRoundAsync("h1", CancellationToken.None);

            Assert.True(round.Failed);
            var error = Assert.Single(_logger.Entries);
            Assert.Equal((LogLevel.Error, typeof(InvalidOperationException)), (error.Level, error.Exception?.GetType()));
        }
    }
}
