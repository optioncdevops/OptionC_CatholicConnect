namespace CatholicConnect.Parish.Application.Tests.Services.DocumentLibrary
{
    /// <summary>
    /// Tests for the phase DC2 behaviour of <see cref="DocumentLibraryService"/> and <see cref="DocumentLibraryRepository"/>: the publish notification count in
    /// the add and status messages, the who-viewed list (200 or 404), the portal pages, the activity report and the expiring report, the due-date reminder
    /// round (no user, logged counts, 500 logged on failure), and the repository sending ActionIds 10 to 13 and the reminder procedure with their values.
    /// </summary>
    public class DocumentLibraryDc2ServiceTests
    {
        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 1, 2];

        /// <summary>The fake repository.</summary>
        private readonly FakeDocumentLibraryRepository _repository = new();

        /// <summary>The fake file store.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>The recording logger.</summary>
        private readonly MessageLogger<DocumentLibraryService> _logger = new();

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The signed-in user, or null for the Parish Admin of parish 12.</param>
        /// <returns>The service.</returns>
        private DocumentLibraryService Service(UserContextData? user = null)
        {
            return new DocumentLibraryService(_repository, _files, new FakePdfFormFiller(), user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>The templates logged at a level.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates.</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>No user gives 401 on the new reads without a repository call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_NewReads_Return401()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results =
            [
                await service.GetDocumentActivityAsync(new DocumentActivityQueryDTO { DocumentId = 4 }), await service.GetPortalPagesAsync(),
                await service.GetActivityReportAsync(new DocumentActivityReportQueryDTO()), await service.GetExpiringDocumentsAsync(new ExpiringDocumentQueryDTO())
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>An add that notified parishioners says how many, with 201 and the new id; the notification title is the catalog's.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddDocument_Notified_ReturnsTheCount()
        {
            _repository.Outcome = new DocumentOutcomeResult { Result = 41 };
            _repository.NotifiedCount = 25;

            var result = await Service().AddDocumentAsync(new DocumentDTO { CategoryId = 2, Title = "Lent Schedule", AccessMode = DocumentLimits.AccessModeViewOnly, LanguageId = 1, Status = DocumentLimits.StatusPublished, NotifyParishioners = true, File = new FormFile(new MemoryStream(_pdf), 0, _pdf.Length, "file", "lent.pdf") });

            Assert.Equal(ErrorCodes.Created, result.StatusCode);
            Assert.Equal("Saved successfully. Parishioners notified: 25.", result.StatusMessage);
            Assert.Equal(41, result.ResultData);
            Assert.Equal(ParishNotificationContents.DocumentPublishedTitle, _repository.ReceivedTitle);
        }

        /// <summary>An add that notified nobody keeps the shared message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddDocument_NotNotified_KeepsTheSharedMessage()
        {
            _repository.Outcome = new DocumentOutcomeResult { Result = 41 };

            var result = await Service().AddDocumentAsync(new DocumentDTO { CategoryId = 2, Title = "Events", AccessMode = DocumentLimits.AccessModeLink, LinkUrl = "/events" });

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>A portal link that is not a parishioner page is refused with 422 and the catalog message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task AddDocument_LinkPageInvalid_Returns422()
        {
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentSaveStatus.LinkPageInvalid };

            var result = await Service().AddDocumentAsync(new DocumentDTO { CategoryId = 2, Title = "Settings", AccessMode = DocumentLimits.AccessModeLink, LinkUrl = "/settings" });

            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentLinkPageInvalid), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        /// <summary>A publish that notified parishioners says how many; one that notified nobody keeps the shared message.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SetStatus_Notified_ReturnsTheCount()
        {
            _repository.NotifiedCount = 3;
            var notified = await Service().SetDocumentStatusAsync(new DocumentStatusDTO { Id = 4, Status = DocumentLimits.StatusPublished, NotifyParishioners = true });
            _repository.NotifiedCount = 0;
            var silent = await Service().SetDocumentStatusAsync(new DocumentStatusDTO { Id = 4, Status = DocumentLimits.StatusPublished });

            Assert.Equal((ErrorCodes.Success, "Updated successfully. Parishioners notified: 3."), (notified.StatusCode, notified.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (silent.StatusCode, silent.StatusMessage));
            Assert.Equal(ParishNotificationContents.DocumentPublishedTitle, _repository.ReceivedTitle);
        }

        /// <summary>A role other than the Admin and the Pastor cannot publish with a notification (403 without a repository call).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SetStatus_Member_Returns403()
        {
            var result = await Service(new UserContextData { UserId = 7, ParishId = 12, RoleId = 10 }).SetDocumentStatusAsync(new DocumentStatusDTO { Id = 4, Status = DocumentLimits.StatusPublished, NotifyParishioners = true });

            Assert.Equal((ErrorCodes.Forbidden, ParishMessages.DocumentLibraryRoleForbidden), (result.StatusCode, result.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The who-viewed list and the two reports name parishioners, so a role other than the Admin or the Pastor gets 403 without a repository call (D1).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ActivityAndReports_Member_Return403()
        {
            var service = Service(new UserContextData { UserId = 7, ParishId = 12, RoleId = 10 });

            ResultArgs[] results = [await service.GetDocumentActivityAsync(new DocumentActivityQueryDTO { DocumentId = 4 }), await service.GetActivityReportAsync(new DocumentActivityReportQueryDTO()), await service.GetExpiringDocumentsAsync(new ExpiringDocumentQueryDTO())];

            Assert.All(results, result => Assert.Equal((ErrorCodes.Forbidden, ParishMessages.DocumentLibraryRoleForbidden), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The new reads answer 200 with the repository data.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NewReads_Return200WithTheData()
        {
            var service = Service();

            var activity = await service.GetDocumentActivityAsync(new DocumentActivityQueryDTO { DocumentId = 4 });
            var pages = await service.GetPortalPagesAsync();
            var report = await service.GetActivityReportAsync(new DocumentActivityReportQueryDTO { StartDate = new DateTime(2026, 11, 1), EndDate = new DateTime(2026, 11, 30) });
            var expiring = await service.GetExpiringDocumentsAsync(new ExpiringDocumentQueryDTO());

            Assert.Same(_repository.ActivityPage, activity.ResultData);
            Assert.Same(_repository.PortalPages, pages.ResultData);
            Assert.Same(_repository.ReportPage, report.ResultData);
            Assert.Same(_repository.ExpiringPage, expiring.ResultData);
            Assert.All([activity, pages, report, expiring], result => Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage)));
        }

        /// <summary>The who-viewed list of a document that is not of the parish gives 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Activity_NotOfTheParish_Returns404()
        {
            _repository.ActivityPage = null;

            var result = await Service().GetDocumentActivityAsync(new DocumentActivityQueryDTO { DocumentId = 99 });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (result.StatusCode, result.StatusMessage));
        }

        /// <summary>A failure of a new read gives 500 and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NewReads_Throw_Return500()
        {
            _repository.Throws = true;
            var service = Service();

            ResultArgs[] results =
            [
                await service.GetDocumentActivityAsync(new DocumentActivityQueryDTO { DocumentId = 4 }), await service.GetPortalPagesAsync(),
                await service.GetActivityReportAsync(new DocumentActivityReportQueryDTO()), await service.GetExpiringDocumentsAsync(new ExpiringDocumentQueryDTO())
            ];

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal([ParishLogMessages.GetDocumentReportFailed, ParishLogMessages.GetDocumentCategoriesFailed, ParishLogMessages.GetDocumentReportFailed, ParishLogMessages.GetDocumentReportFailed], Logged(LogLevel.Error));
        }

        /// <summary>A reminder round needs no user, passes the settings and the catalog title, and logs the counts.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SendDueReminders_ReturnsTheCountsAndLogs()
        {
            var result = await Service(TestUsers.Anonymous()).SendDueRemindersAsync(new DocumentReminderSetting { DaysBefore = 2, BatchSize = 50 });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Same(_repository.Reminders, result.ResultData);
            Assert.Equal(50, _repository.ReceivedArgument);
            Assert.Equal(ParishNotificationContents.DocumentDueTitle, _repository.ReceivedTitle);
            Assert.Equal([ParishLogMessages.DocumentRemindersSent], Logged(LogLevel.Information));
        }

        /// <summary>A round that reminded nothing logs nothing.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SendDueReminders_Nothing_LogsNothing()
        {
            _repository.Reminders = new DocumentReminderResult();

            var result = await Service().SendDueRemindersAsync(new DocumentReminderSetting());

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Empty(_logger.Entries);
        }

        /// <summary>A failing round gives 500 and is logged (the worker never sees an exception).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SendDueReminders_Throws_Returns500()
        {
            _repository.Throws = true;

            var result = await Service().SendDueRemindersAsync(new DocumentReminderSetting());

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.Equal([ParishLogMessages.DocumentRemindersFailed], Logged(LogLevel.Error));
        }

        /// <summary>The repository sends ActionIds 10 to 13 with the token scope and the request values, the notify values on add and status, and the reminder
        /// procedure without an ActionId.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_SendsTheNewActionsAndValues()
        {
            var handler = new RecordingDapperHandler();
            var repository = new DocumentLibraryRepository(handler, new UserContextData { UserId = 44, ParishId = 33, RoleId = 1 });

            await repository.GetActivityListAsync(new DocumentActivityQueryDTO { DocumentId = 4, ActivityType = DocumentLimits.ActivityDownload });
            await repository.GetPortalPagesAsync();
            await repository.GetActivityReportAsync(new DocumentActivityReportQueryDTO { StartDate = new DateTime(2026, 11, 1), EndDate = new DateTime(2026, 11, 30), CategoryId = 2 });
            await repository.GetExpiringAsync(new ExpiringDocumentQueryDTO { CategoryId = 2 });
            await repository.AddDocumentAsync(new DocumentDTO { Title = "A", Status = 2, RemindDue = true, NotifyParishioners = true }, null, ParishNotificationContents.DocumentPublishedTitle);
            await repository.SetStatusAsync(new DocumentStatusDTO { Id = 4, Status = 2, NotifyParishioners = true }, ParishNotificationContents.DocumentPublishedTitle);
            await repository.SendDueRemindersAsync(3, 100, ParishNotificationContents.DocumentDueTitle);

            DefaultNumber[] actions = [DefaultNumber.Ten, DefaultNumber.Eleven, DefaultNumber.Twelve, DefaultNumber.Thirteen, DefaultNumber.One, DefaultNumber.Eight];
            Assert.Equal(7, handler.Calls.Count);
            for (int index = 0; index < actions.Length; index++)
            {
                var call = handler.Calls[index];
                Assert.Equal(StoredProcedure.DocumentManage, call.Sql);
                Assert.Equal(CommandType.StoredProcedure, call.CommandType);
                Assert.Equal((int)actions[index], call.Parameters.Get<int>(Params.Common.ActionId));
                Assert.Equal(33, call.Parameters.Get<int>(Params.Common.ParishId));
                Assert.Equal(44, call.Parameters.Get<int>(Params.Authentication.UserId));
            }

            Assert.Equal(4, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal(DocumentLimits.ActivityDownload, handler.Calls[0].Parameters.Get<byte?>(Params.Common.ActivityType));
            Assert.Equal(new DateTime(2026, 11, 30), handler.Calls[2].Parameters.Get<DateTime?>(Params.Common.EndDate));
            Assert.Equal(2, handler.Calls[3].Parameters.Get<int?>(Params.Common.CategoryId));
            Assert.True(handler.Calls[4].Parameters.Get<bool>(Params.DocumentLibrary.RemindDue));
            Assert.True(handler.Calls[4].Parameters.Get<bool>(Params.DocumentLibrary.NotifyParishioners));
            Assert.Equal(ParishNotificationContents.DocumentPublishedTitle, handler.Calls[5].Parameters.Get<string>(Params.DocumentLibrary.NotifyTitle));
            var reminder = handler.Calls[6];
            Assert.Equal(StoredProcedure.DocumentReminderSend, reminder.Sql);
            Assert.DoesNotContain(Params.Common.ActionId.TrimStart('@'), reminder.Parameters.ParameterNames);
            Assert.Equal(3, reminder.Parameters.Get<int>(Params.DocumentReminder.DaysBefore));
            Assert.Equal(100, reminder.Parameters.Get<int>(Params.DocumentReminder.BatchSize));
            Assert.Equal(ParishNotificationContents.DocumentDueTitle, reminder.Parameters.Get<string>(Params.Common.Title));
        }
    }
}
