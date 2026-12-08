namespace CatholicConnect.Institution.Application.Tests.Services.ComplianceRenewal
{
    /// <summary>
    /// Tests for <see cref="ComplianceReminderService"/> (the daily reminder mails, IN5): each recipient gets one mail with only the kinds they may see, a threshold is
    /// recorded only after a mail was sent, nothing is recorded when every mail failed, and a database failure answers InternalServerError.
    /// </summary>
    public class ComplianceReminderServiceTests
    {
        private readonly FakeComplianceReminderRepository _reminders = new();
        private readonly FakeSmtpMailService _mail = new();

        /// <summary>
        /// Builds the service under test on the fake repository and mail service.
        /// </summary>
        /// <returns>The service.</returns>
        private ComplianceReminderService Service()
        {
            return new ComplianceReminderService(_reminders, _mail, Options.Create(new InstitutionPortalSetting { SignInUrl = "https://portal.example.org/sign-in" }), NullLogger<ComplianceReminderService>.Instance);
        }

        /// <summary>
        /// Builds a due item of institution 14, 26 days ahead at threshold 30.
        /// </summary>
        /// <param name="logKind">1 safe environment, 2 credential.</param>
        /// <param name="itemId">The record.</param>
        /// <param name="itemName">The name shown in the mail.</param>
        /// <returns>The item.</returns>
        private static ComplianceReminderItemResult Item(byte logKind, int itemId, string itemName)
        {
            return new ComplianceReminderItemResult { InstitutionId = 14, InstitutionName = "St Mary School", LogKind = logKind, ItemKind = logKind, ItemId = itemId, FirstName = "Ada", LastName = "Lee", ItemName = itemName, DueOn = new DateTime(2026, 12, 30), DaysLeft = 26, Threshold = 30 };
        }

        [Fact]
        public async Task SendRemindersAsync_SeveralRecipients_EachSeesOnlyTheirKinds()
        {
            _reminders.Items.AddRange([Item((byte)ComplianceLogKind.SafeEnvironment, 4, "Safe Environment"), Item((byte)ComplianceLogKind.Credential, 7, "State Teaching Licence")]);
            _reminders.Recipients.AddRange([
                new ComplianceReminderRecipientResult { InstitutionId = 14, UserId = 52, Email = "admin@example.org", FirstName = "Ada", SeesSafeEnvironment = true, SeesCredentials = true },
                new ComplianceReminderRecipientResult { InstitutionId = 14, UserId = 53, Email = "nurse@example.org", FirstName = "Bo", SeesSafeEnvironment = false, SeesCredentials = true },
                new ComplianceReminderRecipientResult { InstitutionId = 14, UserId = 54, Email = "none@example.org", FirstName = "Cy" }]);

            var result = await Service().SendRemindersAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(2, result.ResultData);
            Assert.Equal(["admin@example.org", "nurse@example.org"], _mail.Sent.Select(mail => mail.To));
            Assert.Contains("Safe Environment", _mail.Sent[0].Body, StringComparison.Ordinal);
            Assert.DoesNotContain("Safe Environment", _mail.Sent[1].Body, StringComparison.Ordinal);
            Assert.Equal([14], _reminders.AskedInstitutions);
            Assert.Equal(2, _reminders.Recorded.Count);
        }

        [Fact]
        public async Task SendRemindersAsync_MailFails_RecordsNothing()
        {
            _reminders.Items.Add(Item((byte)ComplianceLogKind.Credential, 7, "CPR / First Aid"));
            _reminders.Recipients.Add(new ComplianceReminderRecipientResult { InstitutionId = 14, Email = "admin@example.org", SeesCredentials = true });
            _mail.Result = false;

            var result = await Service().SendRemindersAsync();

            Assert.Equal(0, result.ResultData);
            Assert.Empty(_reminders.Recorded);
        }

        [Fact]
        public async Task SendRemindersAsync_NothingDue_SendsNothing()
        {
            var result = await Service().SendRemindersAsync();

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_mail.Sent);
            Assert.Empty(_reminders.AskedInstitutions);
        }

        [Fact]
        public async Task SendRemindersAsync_DatabaseFails_AnswersInternalServerError()
        {
            _reminders.Throws = true;

            var result = await Service().SendRemindersAsync();

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
        }
    }
}
