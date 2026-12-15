namespace CatholicConnect.Parish.Application.Tests.Services.DocumentForm
{
    /// <summary>
    /// Tests for <see cref="DocumentFormService"/> and <see cref="DocumentFormRepository"/> (phase DC3): 401 without a user and 403 for any role but the Parish
    /// Admin and the Pastor on every method without a repository call; the form with its options; the submissions list, one submission, the review; the
    /// Excel export (one column per field, a Multiple Choice answer listed, too many rows 422); the field save outcomes; 500 logged on failure; the repository
    /// sending ActionIds 1 to 6 with the token scope and the fields as a table.
    /// </summary>
    public class DocumentFormServiceTests
    {
        /// <summary>The fake repository.</summary>
        private readonly FakeDocumentFormRepository _repository = new();

        /// <summary>The fake letterhead.</summary>
        private readonly FakeReportRepository _reports = new();

        /// <summary>The recording logger.</summary>
        private readonly MessageLogger<DocumentFormService> _logger = new();

        /// <summary>Gets roles that may not use the Online Forms.</summary>
        public static TheoryData<int> OtherRoles { get; } = [2, 7, 10, 11, 12];

        /// <summary>Gets every outcome of the field save with its status and message.</summary>
        public static TheoryData<DocumentFormStatus, int, string> SaveOutcomes { get; } = new()
        {
            { DocumentFormStatus.Done, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { DocumentFormStatus.NotFound, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { DocumentFormStatus.FieldInvalid, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormFieldInvalid },
            { DocumentFormStatus.TypeLocked, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormTypeLocked },
            { DocumentFormStatus.TooManyFields, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormFieldsTooMany },
            { DocumentFormStatus.NoActiveField, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentOnlineFormNoField }
        };

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="user">The signed-in user, or null for the Parish Admin of parish 12.</param>
        /// <returns>The service.</returns>
        private DocumentFormService Service(UserContextData? user = null)
        {
            return new DocumentFormService(_repository, _reports, user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>Every method of the service.</summary>
        /// <param name="service">The service.</param>
        /// <returns>The results.</returns>
        private static async Task<ResultArgs[]> Every(DocumentFormService service)
        {
            var query = new DocumentFormSubmissionQueryDTO { DocumentId = 6 };
            return
            [
                await service.GetFormAsync(6), await service.GetSubmissionsAsync(query), await service.GetSubmissionAsync(3), await service.ExportSubmissionsAsync(query),
                await service.SaveFormAsync(new DocumentFormDTO { DocumentId = 6 }), await service.ReviewSubmissionAsync(new DocumentFormReviewDTO { Id = 3 })
            ];
        }

        /// <summary>No user gives 401 on every method without a repository call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_Every_Returns401()
        {
            var results = await Every(Service(TestUsers.Anonymous()));

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>Any role but the Parish Admin and the Pastor gets 403 on every method without a repository call (decision D1).</summary>
        /// <param name="roleId">The role.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(OtherRoles))]
        public async Task OtherRole_Every_Returns403(int roleId)
        {
            var results = await Every(Service(new UserContextData { UserId = 7, ParishId = 12, RoleId = roleId }));

            Assert.All(results, result => Assert.Equal((ErrorCodes.Forbidden, ParishMessages.DocumentFormRoleForbidden), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The Pastor may use every method.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Pastor_Every_IsServed()
        {
            var results = await Every(Service(new UserContextData { UserId = 7, ParishId = 12, RoleId = 6 }));

            Assert.All(results, result => Assert.Equal(ErrorCodes.Success, result.StatusCode));
        }

        /// <summary>The form is answered with its options read from the JSON; an unknown form is 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetForm_ReturnsTheOptions()
        {
            var service = Service();

            var result = await service.GetFormAsync(6);
            _repository.Form = null;
            var unknown = await service.GetFormAsync(6);

            Assert.Equal(["Choir", "Ushers"], Assert.IsType<DocumentFormResult>(result.ResultData).Fields[0].Options);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (unknown.StatusCode, unknown.StatusMessage));
        }

        /// <summary>The list, one submission and the review answer 200; an unknown form, submission or review target is 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Submissions_FoundAndNotFound()
        {
            var service = Service();
            var query = new DocumentFormSubmissionQueryDTO { DocumentId = 6 };

            var list = await service.GetSubmissionsAsync(query);
            var one = await service.GetSubmissionAsync(3);
            var reviewed = await service.ReviewSubmissionAsync(new DocumentFormReviewDTO { Id = 3 });
            _repository.Page = null;
            _repository.Submission = null;
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)DocumentFormStatus.NotFound };
            ResultArgs[] missing = [await service.GetSubmissionsAsync(query), await service.GetSubmissionAsync(3), await service.ReviewSubmissionAsync(new DocumentFormReviewDTO { Id = 3 })];

            Assert.Equal(ErrorCodes.Success, list.StatusCode);
            Assert.Equal(ErrorCodes.Success, one.StatusCode);
            Assert.Equal((ErrorCodes.Success, ParishMessages.DocumentFormReviewed), (reviewed.StatusCode, reviewed.StatusMessage));
            Assert.All(missing, result => Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (result.StatusCode, result.StatusMessage)));
        }

        /// <summary>The export is a workbook with one column per field after the fixed columns; the paging is the export cap.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Export_ReturnsTheWorkbook()
        {
            var query = new DocumentFormSubmissionQueryDTO { DocumentId = 6, PageNumber = 3, PageSize = 5 };

            var result = await Service().ExportSubmissionsAsync(query);

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal(ExcelWorkbookHelper.ContentType, file.ContentType);
            Assert.NotEmpty(file.Content);
            Assert.Equal(1, query.PageNumber);
            Assert.Equal(ReportLimits.ExportRowsMax, query.PageSize);
            Assert.Equal(1, _reports.Calls);
        }

        /// <summary>Too many rows give 422 without the letterhead; no form or no parish gives 404.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Export_Refusals()
        {
            var service = Service();
            _repository.Export!.TotalCount = ReportLimits.ExportRowsMax + 1;
            var tooMany = await service.ExportSubmissionsAsync(new DocumentFormSubmissionQueryDTO { DocumentId = 6 });
            Assert.Equal(0, _reports.Calls);
            _repository.Export.TotalCount = 1;
            _reports.Header = null;
            var noParish = await service.ExportSubmissionsAsync(new DocumentFormSubmissionQueryDTO { DocumentId = 6 });
            _repository.Export = null;
            var noForm = await service.ExportSubmissionsAsync(new DocumentFormSubmissionQueryDTO { DocumentId = 6 });

            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.ReportTooManyRowsToExport), (tooMany.StatusCode, tooMany.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (noParish.StatusCode, noParish.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (noForm.StatusCode, noForm.StatusMessage));
        }

        /// <summary>One submission sends a Multiple Choice answer as the joined text of its options (the export's join) and any other answer as stored.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetSubmissionAsync_MultipleChoice_SendsTheJoinedText()
        {
            _repository.Submission!.Answers =
            [
                new DocumentFormAnswerResult { FieldId = 1, Label = "Ministries", FieldType = DocumentFormLimits.FieldMultipleChoice, Value = "[\"Choir\",\"Ushers\"]" },
                new DocumentFormAnswerResult { FieldId = 2, Label = "Full Name", FieldType = DocumentFormLimits.FieldText, Value = "[\"Anna\"]" },
                new DocumentFormAnswerResult { FieldId = 3, Label = "Notes", FieldType = DocumentFormLimits.FieldMultipleChoice, Value = null }
            ];

            var result = await Service().GetSubmissionAsync(3);

            var answers = Assert.IsType<DocumentFormSubmissionResult>(result.ResultData).Answers;
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(["Choir; Ushers", "[\"Anna\"]", null], answers.Select(answer => answer.Value));
        }

        /// <summary>A Multiple Choice answer is listed with the separator; any other answer is shown as stored.</summary>
        [Fact]
        public void AnswerText_ListsTheChoices()
        {
            Assert.Equal("Choir; Ushers", DocumentFormService.AnswerText(DocumentFormLimits.FieldMultipleChoice, "[\"Choir\",\"Ushers\"]"));
            Assert.Equal("[x", DocumentFormService.AnswerText(DocumentFormLimits.FieldMultipleChoice, "[x"));
            Assert.Equal("Yes", DocumentFormService.AnswerText(DocumentFormLimits.FieldYesNo, "Yes"));
            Assert.Null(DocumentFormService.AnswerText(DocumentFormLimits.FieldText, null));
        }

        /// <summary>Each field save outcome maps to its status and message.</summary>
        /// <param name="outcome">The procedure outcome.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [MemberData(nameof(SaveOutcomes))]
        public async Task SaveForm_Outcomes(DocumentFormStatus outcome, int code, string message)
        {
            _repository.Outcome = new DocumentOutcomeResult { Result = (int)outcome };
            var input = new DocumentFormDTO { DocumentId = 6, Fields = [new DocumentFormFieldDTO { Label = "Full Name", FieldType = DocumentFormLimits.FieldText }] };

            var result = await Service().SaveFormAsync(input);

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Same(input, _repository.ReceivedArgument);
        }

        /// <summary>A failure gives 500 on every method and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Failure_Every_Returns500AndLogs()
        {
            _repository.Throws = true;

            var results = await Every(Service());

            Assert.All(results, result => Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage)));
            Assert.Equal(
                [
                    ParishLogMessages.GetDocumentFormFailed, ParishLogMessages.GetDocumentFormFailed, ParishLogMessages.GetDocumentFormFailed,
                    ParishLogMessages.GetDocumentFormFailed, ParishLogMessages.SaveDocumentFormFailed, ParishLogMessages.SaveDocumentFormFailed
                ],
                _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
        }

        /// <summary>The repository sends ActionIds 1 to 6 with the token scope, the document or submission, the filters and the fields as a table.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_SendsTheActionsAndValues()
        {
            var handler = new RecordingDapperHandler();
            var repository = new DocumentFormRepository(handler, new UserContextData { UserId = 44, ParishId = 33, RoleId = 1 });
            var query = new DocumentFormSubmissionQueryDTO { DocumentId = 6, Status = DocumentFormLimits.StatusNew, Search = "anna" };

            await repository.SaveFieldsAsync(new DocumentFormDTO { DocumentId = 6, Fields = [new DocumentFormFieldDTO { Label = "Full Name", FieldType = DocumentFormLimits.FieldText }] });
            await repository.ReviewAsync(3);
            await repository.GetFormAsync(6);
            await repository.GetSubmissionAsync(3);
            await repository.GetSubmissionListAsync(query);
            await repository.GetExportAsync(query);

            DefaultNumber[] actions = [DefaultNumber.One, DefaultNumber.Two, DefaultNumber.Three, DefaultNumber.Four, DefaultNumber.Five, DefaultNumber.Six];
            Assert.Equal(6, handler.Calls.Count);
            for (int index = 0; index < actions.Length; index++)
            {
                var call = handler.Calls[index];
                Assert.Equal(StoredProcedure.DocumentFormManage, call.Sql);
                Assert.Equal(CommandType.StoredProcedure, call.CommandType);
                Assert.Equal((int)actions[index], call.Parameters.Get<int>(Params.Common.ActionId));
                Assert.Equal(33, call.Parameters.Get<int>(Params.Common.ParishId));
                Assert.Equal(44, call.Parameters.Get<int>(Params.Authentication.UserId));
            }

            Assert.Contains(Params.DocumentForm.Fields.TrimStart('@'), handler.Calls[0].Parameters.ParameterNames);
            Assert.Equal(6, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal(3, handler.Calls[1].Parameters.Get<int>(Params.Common.Id));
            Assert.Equal(DocumentFormLimits.StatusNew, handler.Calls[4].Parameters.Get<byte?>(Params.Common.Status));
            Assert.Equal("anna", handler.Calls[5].Parameters.Get<string>(Params.Common.Search));
        }

        /// <summary>The field table numbers the rows, keeps a positive id, stores trimmed options as a JSON array for a choice field only and blank help as null.</summary>
        [Fact]
        public void FieldTable_MapsTheRows()
        {
            var table = DocumentFormRepository.ToFieldTable(
            [
                new DocumentFormFieldDTO { Id = 4, Label = " Mass Time ", FieldType = DocumentFormLimits.FieldSingleChoice, Options = [" 8 AM", "10 AM "], HelpText = " ", SortOrder = 2 },
                new DocumentFormFieldDTO { Label = "Name", FieldType = DocumentFormLimits.FieldText, Options = ["ignored"], HelpText = "Your name", IsActive = false }
            ]);

            Assert.Equal(2, table.Rows.Count);
            Assert.Equal([1, 2], table.Rows.Cast<System.Data.DataRow>().Select(row => (int)row["RowNo"]));
            Assert.Equal(4, table.Rows[0][nameof(DocumentFormFieldDTO.Id)]);
            Assert.Equal(DBNull.Value, table.Rows[1][nameof(DocumentFormFieldDTO.Id)]);
            Assert.Equal("Mass Time", table.Rows[0][nameof(DocumentFormFieldDTO.Label)]);
            Assert.Equal("[\"8 AM\",\"10 AM\"]", table.Rows[0][nameof(DocumentFormFieldDTO.Options)]);
            Assert.Equal(DBNull.Value, table.Rows[1][nameof(DocumentFormFieldDTO.Options)]);
            Assert.Equal(DBNull.Value, table.Rows[0][nameof(DocumentFormFieldDTO.HelpText)]);
            Assert.Equal("Your name", table.Rows[1][nameof(DocumentFormFieldDTO.HelpText)]);
            Assert.Equal(false, table.Rows[1][nameof(DocumentFormFieldDTO.IsActive)]);
        }
    }
}
