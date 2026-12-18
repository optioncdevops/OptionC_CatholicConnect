namespace CatholicConnect.Parish.Application.Tests.Services.MassRequest
{
    /// <summary>
    /// Tests for <see cref="MassRequestService"/>: every method answers UnAuthorized without a user and InternalServerError (logged) when the repository throws;
    /// the reads pass through and the get by id answers NotFound; the options set the member view for role 10 only; the member lookup and the two decisions are
    /// refused to a parishioner of role 10 before any data is read; every procedure refusal maps to its status and catalog message; an approval or rejection
    /// sends one HTML-encoded mail to the request's e-mail and a mail that is not sent is logged by id only; the report reads, prints (with the letterhead, at most
    /// ReportLimits.PrintRowsMax rows) and exports (an .xlsx, at most ReportLimits.ExportRowsMax rows, with the church line and the Amount column).
    /// </summary>
    public class MassRequestServiceTests
    {
        private readonly FakeMassRequestRepository _repository = new();
        private readonly FakeReportRepository _reports = new();
        private readonly FakeFileHandlerService _files = new();
        private readonly FakeParishMailService _mail = new();
        private readonly RecordingLogger<MassRequestService> _logger = new();

        /// <summary>Every method of the service, called with a valid argument.</summary>
        public static TheoryData<string> Methods { get; } =
        [
            "GetMassRequests", "GetMassRequest", "GetOptions", "SearchMembers", "GetReport", "PrintReport", "ExportReport", "Add", "Update", "Approve", "Reject", "Delete"
        ];

        /// <summary>Every refusal of the procedure with its expected status and message.</summary>
        public static TheoryData<int, int, string> Refusals { get; } = new()
        {
            { (int)MassRequestSaveStatus.Duplicate, ErrorCodes.Conflict, ParishMessages.MassRequestDuplicate },
            { (int)MassRequestSaveStatus.AlreadyDecided, ErrorCodes.Conflict, ParishMessages.MassRequestAlreadyDecided },
            { (int)MassRequestSaveStatus.ContactMissing, ErrorCodes.UnprocessableEntity, ParishMessages.MassRequestContactRequired },
            { (int)MassRequestSaveStatus.NotAMember, ErrorCodes.Forbidden, ParishMessages.MassRequestNotAMember },
            { (int)MassRequestSaveStatus.RequesterInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MassRequestRequesterInvalid },
            { (int)MassRequestSaveStatus.DecisionForbidden, ErrorCodes.Forbidden, ErrorMessages.Forbidden },
            { (int)MassRequestSaveStatus.SecondDateInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.MassRequestSecondChoiceDateInvalid },
            { (int)MassRequestSaveStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { -1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The user, or null for the signed-in staff test user (role 1).</param>
        /// <returns>The service.</returns>
        private MassRequestService Service(UserContextData? user = null)
        {
            return new MassRequestService(_repository, _reports, _files, _mail, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>A signed-in parishioner of role 10.</summary>
        /// <returns>The user context.</returns>
        private static UserContextData Parishioner()
        {
            return new UserContextData { UserId = 9, DioceseId = 1, ParishId = 12, RoleId = ParishRoleIds.Member };
        }

        /// <summary>Calls one method of the service by name.</summary>
        /// <param name="service">The service.</param>
        /// <param name="method">The method name of <see cref="Methods"/>.</param>
        /// <returns>The answer.</returns>
        private static Task<ResultArgs> Call(MassRequestService service, string method)
        {
            return method switch
            {
                "GetMassRequests" => service.GetMassRequestsAsync(new MassRequestQueryDTO()),
                "GetMassRequest" => service.GetMassRequestAsync(3),
                "GetOptions" => service.GetOptionsAsync(),
                "SearchMembers" => service.SearchMembersAsync(new MassRequestMemberQueryDTO()),
                "GetReport" => service.GetReportAsync(new MassRequestQueryDTO()),
                "PrintReport" => service.PrintReportAsync(new MassRequestQueryDTO()),
                "ExportReport" => service.ExportReportAsync(new MassRequestQueryDTO()),
                "Add" => service.AddMassRequestAsync(new MassRequestDTO { MemberId = 5, Intention = "X", FirstChoiceDate = new DateTime(2027, 1, 1) }),
                "Update" => service.UpdateMassRequestAsync(new MassRequestUpdateDTO { Id = 3, MemberId = 5, Intention = "X", FirstChoiceDate = DateTime.UtcNow.Date.AddDays(30) }),
                "Approve" => service.ApproveMassRequestAsync(new MassRequestApproveDTO { Id = 3, PaymentAmount = 25.5m }),
                "Reject" => service.RejectMassRequestAsync(new MassRequestRejectDTO { Id = 3, Reason = "No slot." }),
                _ => service.DeleteMassRequestAsync(3)
            };
        }

        /// <summary>An edit keeps a first choice date of the past only when it is the stored one; a new past date is refused and nothing is saved.</summary>
        /// <param name="daysFromStored">The days between the stored and the new date.</param>
        /// <param name="status">The expected status.</param>
        /// <param name="calls">The expected repository calls.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0, ErrorCodes.Success, 2)]
        [InlineData(-1, ErrorCodes.UnprocessableEntity, 1)]
        public async Task UpdateMassRequestAsync_PastFirstChoiceDate_IsKeptButNotSetAnew(int daysFromStored, int status, int calls)
        {
            var stored = DateTime.UtcNow.Date.AddDays(-30);
            _repository.Row = new MassRequestResult { Id = 3, FirstChoiceDate = stored };

            var result = await Service().UpdateMassRequestAsync(new MassRequestUpdateDTO { Id = 3, MemberId = 5, Intention = "X", FirstChoiceDate = stored.AddDays(daysFromStored) });

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(calls, _repository.Calls.Count);
        }

        /// <summary>Every method answers UnAuthorized without a user and reads nothing.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task Any_NoUser_ReturnsUnAuthorized(string method)
        {
            var result = await Call(Service(TestUsers.Anonymous()), method);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every method answers InternalServerError and logs the exception when the repository throws.</summary>
        /// <param name="method">The method.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Methods))]
        public async Task Any_RepositoryThrows_ReturnsInternalServerErrorAndLogs(string method)
        {
            _repository.Throws = true;

            var result = await Call(Service(), method);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            Assert.Contains(_logger.Entries, entry => entry.Level == LogLevel.Error && entry.Exception is InvalidOperationException);
        }

        /// <summary>The list and the report pass the query and answer the page.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMassRequestsAndReport_PassTheQueryAndAnswerThePage()
        {
            var query = new MassRequestQueryDTO { Status = MassRequestStatus.Requested, PageSize = 25 };

            var list = await Service().GetMassRequestsAsync(query);
            var report = await Service().GetReportAsync(query);

            Assert.All([list, report], result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
            Assert.All([list, report], result => Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage));
            Assert.Same(_repository.Page, list.ResultData);
            Assert.Same(query, _repository.LastArgument);
            Assert.Equal(25, _repository.LastPageSize);
        }

        /// <summary>The get by id answers the row, or NotFound when there is none or the id is not positive.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetMassRequest_FoundOrNotFound()
        {
            var found = await Service().GetMassRequestAsync(3);
            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.Same(_repository.Row, found.ResultData);

            _repository.Row = null;
            var missing = await Service().GetMassRequestAsync(3);
            Assert.Equal(ErrorCodes.NotFound, missing.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, missing.StatusMessage);

            int calls = _repository.Calls.Count;
            var zero = await Service().GetMassRequestAsync(0);
            Assert.Equal(ErrorCodes.NotFound, zero.StatusCode);
            Assert.Equal(calls, _repository.Calls.Count);
        }

        /// <summary>The options set the member view for a parishioner of role 10 only.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetOptions_SetsTheMemberViewForRole10Only()
        {
            var staff = await Service().GetOptionsAsync();
            Assert.False(Assert.IsType<MassRequestOptionsResult>(staff.ResultData).IsMemberView);

            var member = await Service(Parishioner()).GetOptionsAsync();
            Assert.Equal(ErrorCodes.Success, member.StatusCode);
            Assert.True(Assert.IsType<MassRequestOptionsResult>(member.ResultData).IsMemberView);
        }

        /// <summary>The member lookup answers the page to staff and is refused to role 10 before any data is read.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task SearchMembers_StaffGetsThePage_Role10IsForbidden()
        {
            var refused = await Service(Parishioner()).SearchMembersAsync(new MassRequestMemberQueryDTO());
            Assert.Equal(ErrorCodes.Forbidden, refused.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, refused.StatusMessage);
            Assert.Empty(_repository.Calls);

            var page = await Service().SearchMembersAsync(new MassRequestMemberQueryDTO());
            Assert.Equal(ErrorCodes.Success, page.StatusCode);
            Assert.Same(_repository.Members, page.ResultData);
        }

        /// <summary>The add answers Created with the new id; the role 10 caller reaches the repository too (the procedure applies the own member).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Add_Saved_ReturnsCreatedWithTheId()
        {
            _repository.SaveResult = 41;

            var staff = await Call(Service(), "Add");
            var member = await Call(Service(Parishioner()), "Add");

            Assert.All([staff, member], result => Assert.Equal(ErrorCodes.Created, result.StatusCode));
            Assert.All([staff, member], result => Assert.Equal(ErrorMessages.SavedSuccessfully, result.StatusMessage));
            Assert.Equal(41, staff.ResultData);
            Assert.Equal(2, _repository.Calls.Count(call => call == nameof(IMassRequestRepository.AddAsync)));
        }

        /// <summary>The update and the delete answer their standard success texts.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task UpdateAndDelete_Done_ReturnTheirSuccessTexts()
        {
            var update = await Call(Service(), "Update");
            var delete = await Call(Service(), "Delete");

            Assert.Equal(ErrorCodes.Success, update.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, update.StatusMessage);
            Assert.Equal(ErrorCodes.Success, delete.StatusCode);
            Assert.Equal(ErrorMessages.DeleteSuccess, delete.StatusMessage);
        }

        /// <summary>A delete of an id that is not positive is not found without a call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Delete_IdZero_ReturnsNotFoundWithoutACall()
        {
            var result = await Service().DeleteMassRequestAsync(0);

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Every refusal of the add, update and delete maps to its status and message.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task Saves_Refused_MapToTheirStatusAndMessage(int outcome, int code, string message)
        {
            _repository.SaveResult = outcome;

            ResultArgs[] results = [await Call(Service(), "Update"), await Call(Service(), "Delete")];
            var add = await Call(Service(), "Add");

            Assert.All(results, result => Assert.Equal(code, result.StatusCode));
            Assert.All(results, result => Assert.Equal(message, result.StatusMessage));
            if (outcome <= 0)
            {
                Assert.Equal(code, add.StatusCode);
                Assert.Equal(message, add.StatusMessage);
                Assert.Null(add.ResultData);
            }
        }

        /// <summary>Every refusal of a decision maps to its status and message and sends no mail.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(Refusals))]
        public async Task Decisions_Refused_MapToTheirStatusAndSendNoMail(int outcome, int code, string message)
        {
            _repository.Decision = new MassRequestDecisionResult { Result = outcome };

            ResultArgs[] results = [await Call(Service(), "Approve"), await Call(Service(), "Reject")];

            Assert.All(results, result => Assert.Equal(code, result.StatusCode));
            Assert.All(results, result => Assert.Equal(message, result.StatusMessage));
            Assert.Equal(0, _mail.Mails);
        }

        /// <summary>The two decisions are refused to a parishioner of role 10 before any data is read, whatever the menu right.</summary>
        /// <param name="method">The decision.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData("Approve")]
        [InlineData("Reject")]
        public async Task Decisions_Role10_ReturnForbiddenWithoutACall(string method)
        {
            var result = await Call(Service(Parishioner()), method);

            Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
            Assert.Equal(ErrorMessages.Forbidden, result.StatusMessage);
            Assert.Empty(_repository.Calls);
            Assert.Equal(0, _mail.Mails);
        }

        /// <summary>An approval passes the decision, answers the approval text and sends one mail with the encoded values and the amount.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Approve_Done_SendsTheEncodedMail()
        {
            var result = await Call(Service(), "Approve");

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.MassRequestApproved, result.StatusMessage);
            Assert.Equal(MassRequestStatus.Approved, _repository.LastDecision);
            Assert.Equal(1, _mail.Mails);
            Assert.Equal("max@example.org", _mail.To);
            Assert.Equal("Your Mass Request At Saint Mary Is Approved", _mail.Subject);
            Assert.Contains("Max &lt;Smith&gt;", _mail.Body, StringComparison.Ordinal);
            Assert.Contains("Thanks &amp; praise", _mail.Body, StringComparison.Ordinal);
            Assert.Contains("25.50", _mail.Body, StringComparison.Ordinal);
            Assert.DoesNotContain("<Smith>", _mail.Body, StringComparison.Ordinal);
        }

        /// <summary>A rejection passes the decision, answers the rejection text and sends one mail with the encoded reason.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Reject_Done_SendsTheEncodedMailWithTheReason()
        {
            var result = await Call(Service(), "Reject");

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ParishMessages.MassRequestRejected, result.StatusMessage);
            Assert.Equal(MassRequestStatus.Rejected, _repository.LastDecision);
            Assert.Equal("Your Mass Request At Saint Mary Is Rejected", _mail.Subject);
            Assert.Contains("No &lt;slot&gt;.", _mail.Body, StringComparison.Ordinal);
        }

        /// <summary>A mail that is not sent (mail off) or a request without an e-mail does not change the answer and is logged as a warning by id only.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Decision_MailNotSent_StillSucceedsAndLogsAWarning()
        {
            _mail.Sent = false;
            var off = await Call(Service(), "Approve");

            _repository.Decision = new MassRequestDecisionResult { Result = 1, ChurchName = "Saint Mary" };
            var noAddress = await Call(Service(), "Reject");

            Assert.Equal(ErrorCodes.Success, off.StatusCode);
            Assert.Equal(ErrorCodes.Success, noAddress.StatusCode);
            Assert.Equal(1, _mail.Mails);
            Assert.Equal(2, _logger.Entries.Count(entry => entry.Level == LogLevel.Warning && entry.Template == ParishLogMessages.MassRequestMailNotSent));
        }

        /// <summary>The print reads ReportLimits.PrintRowsMax rows from page one and answers the letterhead, the title, the filter lines and the rows.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintReport_AnswersTheLetterheadAndTheRows()
        {
            var query = new MassRequestQueryDTO { FromDate = new DateTime(2026, 6, 1), ToDate = new DateTime(2026, 11, 30), Status = MassRequestStatus.Approved, PageNumber = 3, PageSize = 25 };

            var result = await Service().PrintReportAsync(query);

            var print = Assert.IsType<ReportPrintResult<MassRequestListResult>>(result.ResultData);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ReportLimits.PrintRowsMax, _repository.LastPageSize);
            Assert.Equal(ReportTexts.MassRequestReportTitle, print.Title);
            Assert.Equal("Saint Mary", print.Header.ParishName);
            Assert.Contains("Status: Approved", print.FilterLines);
            Assert.Contains(print.FilterLines, line => line.StartsWith(ReportTexts.RequestDateHeader + " From ", StringComparison.Ordinal));
            Assert.Same(_repository.Page.Items, print.Rows);
        }

        /// <summary>The print and the export refuse more rows than their limits with 422, and answer NotFound without a letterhead.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PrintAndExport_TooManyRowsOrNoLetterhead_AreRefused()
        {
            _repository.Page = new PagedResult<MassRequestListResult> { TotalCount = ReportLimits.ExportRowsMax + 1 };
            var print = await Service().PrintReportAsync(new MassRequestQueryDTO());
            var export = await Service().ExportReportAsync(new MassRequestQueryDTO());
            Assert.Equal(ErrorCodes.UnprocessableEntity, print.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToPrint, print.StatusMessage);
            Assert.Equal(ErrorCodes.UnprocessableEntity, export.StatusCode);
            Assert.Equal(ParishMessages.ReportTooManyRowsToExport, export.StatusMessage);

            _repository.Page = new PagedResult<MassRequestListResult> { TotalCount = 0 };
            _reports.Header = null;
            var gone = await Service().ExportReportAsync(new MassRequestQueryDTO());
            Assert.Equal(ErrorCodes.NotFound, gone.StatusCode);
            Assert.Equal(ErrorMessages.NoRecordFound, gone.StatusMessage);
        }

        /// <summary>The export reads ReportLimits.ExportRowsMax rows and answers an .xlsx workbook.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportReport_AnswersTheWorkbook()
        {
            var result = await Service().ExportReportAsync(new MassRequestQueryDTO { Search = "Smi" });

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ReportLimits.ExportRowsMax, _repository.LastPageSize);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.True(file.Content.Length > 0);
            Assert.Equal((byte)'P', file.Content[0]);
        }

        /// <summary>The export carries the filter lines of the print (the chosen church named by its rows) and the Amount column as a number cell.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task ExportReport_HasTheChurchLineAndTheAmountColumn()
        {
            _repository.Page = new PagedResult<MassRequestListResult> { Items = [new MassRequestListResult { Id = 1, FirstName = "Max", LastName = "Smith", FamilyName = "Smith", ChurchName = "Saint Joseph Mission", Intention = "Thanksgiving", Email = "max@example.org", Mobile = "5550000000", Status = 2, PaymentAmount = 25.5m, FirstChoiceDate = new DateTime(2027, 1, 10), RequestedAt = new DateTime(2026, 11, 1) }], TotalCount = 1, PageNumber = 1, PageSize = 20 };

            var result = await Service().ExportReportAsync(new MassRequestQueryDTO { ChurchId = 7 });

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            using var stream = new MemoryStream(file.Content);
            using var document = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(stream, false);
            List<DocumentFormat.OpenXml.Spreadsheet.Cell> cells = [.. document.WorkbookPart!.WorksheetParts.Single().Worksheet!.Descendants<DocumentFormat.OpenXml.Spreadsheet.Cell>()];
            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Contains(cells, cell => cell.InnerText == ReportTexts.AmountHeader);
            Assert.Contains(cells, cell => cell.InnerText == ReportTexts.ChoiceLine(ReportTexts.ChurchLabel, "Saint Joseph Mission"));
            Assert.Contains(cells, cell => cell.InnerText == "25.5" && cell.DataType?.Value == DocumentFormat.OpenXml.Spreadsheet.CellValues.Number);
        }
    }
}
