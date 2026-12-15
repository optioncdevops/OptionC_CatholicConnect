namespace CatholicConnect.Parish.Application.Tests.Services.DocumentCenter
{
    /// <summary>
    /// Tests for the phase DC3 behaviour of <see cref="DocumentCenterService"/> and <see cref="DocumentCenterRepository"/>: the Online Form read (options from
    /// the stored JSON), the submission (every field type checked on the server with a message naming the label, blank optional answers left out, a Multiple
    /// Choice answer stored as a JSON array, the staff notification title, 201 with the submission id, the procedure refusals), My Submissions; the
    /// personalised PDF filled in memory with the user's data (a blank form without a member or when filling fails); an Online Form has no file to preview or
    /// download; and the repository sending ActionIds 8 to 11.
    /// </summary>
    public class DocumentCenterDc3ServiceTests
    {
        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        /// <summary>The fake repository.</summary>
        private readonly FakeDocumentCenterRepository _repository = new();

        /// <summary>The fake file store.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>The fake PDF filler.</summary>
        private readonly FakePdfFormFiller _pdfFiller = new();

        /// <summary>The recording logger.</summary>
        private readonly MessageLogger<DocumentCenterService> _logger = new();

        /// <summary>Gets one answer per field type with the expected refusal template (null when it fits).</summary>
        public static TheoryData<byte, string, string?> TypedAnswers { get; } = new()
        {
            { DocumentFormLimits.FieldText, "Anna", null },
            { DocumentFormLimits.FieldText, new string('a', DocumentFormLimits.TextAnswerMaxLength + 1), "{0} Must Be {1} Characters Or Fewer." },
            { DocumentFormLimits.FieldLongText, new string('a', DocumentFormLimits.TextAnswerMaxLength + 1), null },
            { DocumentFormLimits.FieldNumber, "12.5", null },
            { DocumentFormLimits.FieldNumber, "twelve", "{0} Must Be A Number." },
            { DocumentFormLimits.FieldDate, "2026-12-14", null },
            { DocumentFormLimits.FieldDate, "14/12/2026", "{0} Must Be A Valid Date." },
            { DocumentFormLimits.FieldEmail, "anna@example.org", null },
            { DocumentFormLimits.FieldEmail, "anna@", "{0} Must Be A Valid Email Address." },
            { DocumentFormLimits.FieldPhone, "+1 (555) 010-2030", null },
            { DocumentFormLimits.FieldPhone, "555-0102", "{0} Must Be A Valid Phone Number." },
            { DocumentFormLimits.FieldPhone, "call me 5550102030", "{0} Must Be A Valid Phone Number." },
            { DocumentFormLimits.FieldSingleChoice, "Choir", null },
            { DocumentFormLimits.FieldSingleChoice, "choir", "{0} Must Be One Of The Listed Options." },
            { DocumentFormLimits.FieldYesNo, DocumentFormLimits.YesValue, null },
            { DocumentFormLimits.FieldYesNo, "Maybe", "{0} Must Be Yes Or No." }
        };

        /// <summary>Creates the service over the fakes for a parishioner (role 10) of parish 12.</summary>
        /// <param name="user">The signed-in user, or null for the parishioner.</param>
        /// <returns>The service.</returns>
        private DocumentCenterService Service(UserContextData? user = null)
        {
            return new DocumentCenterService(_repository, _files, _pdfFiller, new FakePdfWatermarker(), Options.Create(new DocumentWatermarkSetting()), user ?? new UserContextData { UserId = 7, ParishId = 12, RoleId = 10 }, _logger);
        }

        /// <summary>Stores the PDF of the fake repository's file under the parish folder.</summary>
        private void StoreFile()
        {
            _files.Files[$"{Path.Combine(ParishFilePaths.DocumentFolder, "12")}/stored.pdf"] = _pdf;
        }

        /// <summary>A form with one field of a type.</summary>
        /// <param name="fieldType">The field type.</param>
        /// <param name="isRequired">Whether the field is required.</param>
        /// <returns>The form.</returns>
        private static CenterFormResult FormOf(byte fieldType, bool isRequired = false)
        {
            return new CenterFormResult { Id = 6, Title = "Sign-Up", Fields = [new DocumentFormFieldBaseResult { Id = 1, Label = "Answer", FieldType = fieldType, IsRequired = isRequired, Options = ["Choir", "Ushers"] }] };
        }

        /// <summary>A personalisation with a map of every data key.</summary>
        /// <returns>The personalisation.</returns>
        private static DocumentPersonalisationResult Personalisation()
        {
            return new DocumentPersonalisationResult
            {
                FieldMap = [.. DocumentPersonalisationKeys.All.Select(entry => new DocumentFieldMapResult { DocumentFileId = 9, FieldName = $"f_{entry.Key}", DataKey = entry.Key })],
                Data = new DocumentPersonalDataResult
                {
                    FirstName = "Anna",
                    LastName = "Smith",
                    DateOfBirth = new DateTime(1990, 3, 4),
                    Gender = 1,
                    Email = "anna@example.org",
                    Mobile = " ",
                    FamilyName = "Smith",
                    FamilyCode = "F005",
                    AddressLine = "1 Main Street",
                    City = "Springfield",
                    StateName = "Illinois",
                    ZipCode = "12345",
                    ParishName = "Saint Mary"
                }
            };
        }

        /// <summary>The templates logged at a level.</summary>
        /// <param name="level">The level.</param>
        /// <returns>The templates.</returns>
        private string[] Logged(LogLevel level)
        {
            return [.. _logger.Entries.Where(entry => entry.Level == level).Select(entry => entry.Template ?? string.Empty)];
        }

        /// <summary>No user gives 401 on every new method without a repository call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task NoUser_New_Returns401()
        {
            var service = Service(TestUsers.Anonymous());

            ResultArgs[] results = [await service.GetFormAsync(6), await service.GetMyFormSubmissionsAsync(new MyFormSubmissionQueryDTO()), await service.SubmitFormAsync(new CenterFormSubmitDTO { DocumentId = 6 })];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnAuthorized, ErrorMessages.UnAuthorized), (result.StatusCode, result.StatusMessage)));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>The form is answered with the options read from their JSON; an unknown form is 404; a bad id is 404 without a call.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task GetForm_ReturnsTheFieldsWithTheirOptions()
        {
            var service = Service();

            var result = await service.GetFormAsync(6);
            var form = Assert.IsType<CenterFormResult>(result.ResultData);
            _repository.Form = null;
            var unknown = await service.GetFormAsync(6);
            _repository.Calls.Clear();
            var bad = await service.GetFormAsync(0);

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(["Choir", "Ushers"], form.Fields[1].Options);
            Assert.Empty(form.Fields[0].Options);
            Assert.Equal(6, _repository.ReceivedDocumentId);
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (unknown.StatusCode, unknown.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (bad.StatusCode, bad.StatusMessage));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>My Submissions answers the page; an empty page says so (still 200).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task MySubmissions_ReturnsThePage()
        {
            var service = Service();

            var result = await service.GetMyFormSubmissionsAsync(new MyFormSubmissionQueryDTO());
            _repository.MySubmissions = new PagedResult<MyFormSubmissionResult> { TotalCount = 0, PageNumber = 1, PageSize = 10 };
            var empty = await service.GetMyFormSubmissionsAsync(new MyFormSubmissionQueryDTO());

            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal((ErrorCodes.Success, ParishMessages.DocumentCenterNoFormSubmissions), (empty.StatusCode, empty.StatusMessage));
        }

        /// <summary>A valid submission is stored with trimmed answers, the Multiple Choice as a JSON array, the staff title, and answers 201 with the id.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Submit_Valid_Returns201AndTheId()
        {
            var input = new CenterFormSubmitDTO { DocumentId = 6, Answers = [new CenterFormAnswerDTO { FieldId = 1, Value = "  Anna Smith " }, new CenterFormAnswerDTO { FieldId = 2, Values = ["Choir", " Ushers", "Choir"] }] };

            var result = await Service().SubmitFormAsync(input);

            Assert.Equal((ErrorCodes.Created, ParishMessages.DocumentFormSubmitted), (result.StatusCode, result.StatusMessage));
            Assert.Equal(31, result.ResultData);
            Assert.Equal(6, _repository.ReceivedDocumentId);
            Assert.Equal(ParishNotificationContents.DocumentFormSubmittedTitle, _repository.ReceivedTitle);
            Assert.Equal("New Form Submission", ParishNotificationContents.DocumentFormSubmittedTitle);
            Assert.Equal([(1, "Anna Smith"), (2, "[\"Choir\",\"Ushers\"]")], _repository.ReceivedAnswers.Select(answer => (answer.FieldId, answer.Value)));
        }

        /// <summary>A blank optional answer is left out; a missing required answer is refused naming the label without a submission.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Submit_RequiredAndOptional()
        {
            var service = Service();

            var optional = await service.SubmitFormAsync(new CenterFormSubmitDTO { DocumentId = 6, Answers = [new CenterFormAnswerDTO { FieldId = 1, Value = "Anna" }, new CenterFormAnswerDTO { FieldId = 2 }] });
            Assert.Equal(ErrorCodes.Created, optional.StatusCode);
            Assert.Single(_repository.ReceivedAnswers);
            _repository.Calls.Clear();
            var missing = await service.SubmitFormAsync(new CenterFormSubmitDTO { DocumentId = 6, Answers = [new CenterFormAnswerDTO { FieldId = 1, Value = "   " }] });

            Assert.Equal((ErrorCodes.UnprocessableEntity, "Full Name Is Required."), (missing.StatusCode, missing.StatusMessage));
            Assert.Equal([nameof(IDocumentCenterRepository.GetFormAsync)], _repository.Calls);
        }

        /// <summary>An answer to a field that is not on the form gives 422 "The Form Has Changed." without a submission.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Submit_UnknownField_Returns422()
        {
            var result = await Service().SubmitFormAsync(new CenterFormSubmitDTO { DocumentId = 6, Answers = [new CenterFormAnswerDTO { FieldId = 1, Value = "Anna" }, new CenterFormAnswerDTO { FieldId = 99, Value = "x" }] });

            Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormChanged), (result.StatusCode, result.StatusMessage));
            Assert.DoesNotContain(nameof(IDocumentCenterRepository.SubmitFormAsync), _repository.Calls);
        }

        /// <summary>The procedure refusals: the form is gone (404), a field changed or a required answer is missing on the server (422).</summary>
        /// <param name="outcome">The procedure Result.</param>
        /// <param name="code">The expected status.</param>
        /// <param name="message">The expected message.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(0, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-2, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormChanged)]
        [InlineData(-5, ErrorCodes.UnprocessableEntity, ParishMessages.DocumentFormChanged)]
        public async Task Submit_ProcedureRefusals(int outcome, int code, string message)
        {
            _repository.SubmitOutcome = new CenterFormSubmitResult { Result = outcome };

            var result = await Service().SubmitFormAsync(new CenterFormSubmitDTO { DocumentId = 6, Answers = [new CenterFormAnswerDTO { FieldId = 1, Value = "Anna" }] });

            Assert.Equal((code, message), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        /// <summary>A form that is not live or not visible is 404 without a submission; a failure gives 500 and is logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Submit_NoFormOrFailure()
        {
            _repository.Form = null;
            var gone = await Service().SubmitFormAsync(new CenterFormSubmitDTO { DocumentId = 6 });
            _repository.Throws = true;
            var failed = await Service().SubmitFormAsync(new CenterFormSubmitDTO { DocumentId = 6 });

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (gone.StatusCode, gone.StatusMessage));
            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (failed.StatusCode, failed.StatusMessage));
            Assert.Equal([ParishLogMessages.SubmitDocumentFormFailed], Logged(LogLevel.Error));
        }

        /// <summary>Each field type checks its answer and the message names the field label.</summary>
        /// <param name="fieldType">The field type.</param>
        /// <param name="value">The answer.</param>
        /// <param name="template">The expected refusal template, or null.</param>
        [Theory]
        [MemberData(nameof(TypedAnswers))]
        public void ValidateAnswers_EachType(byte fieldType, string value, string? template)
        {
            var rows = new List<DocumentFormAnswerRowDTO>();

            string? message = DocumentCenterService.ValidateAnswers(FormOf(fieldType), new CenterFormSubmitDTO { DocumentId = 6, Answers = [new CenterFormAnswerDTO { FieldId = 1, Value = value }] }, rows);

            Assert.Equal(template is null ? null : string.Format(CultureInfo.InvariantCulture, template, "Answer", DocumentFormLimits.TextAnswerMaxLength), message);
            Assert.Equal(template is null ? 1 : 0, rows.Count);
        }

        /// <summary>A Multiple Choice answer accepts only listed options; a long answer is at most 4000 characters.</summary>
        [Fact]
        public void ValidateAnswers_MultipleChoiceAndLongText()
        {
            var rows = new List<DocumentFormAnswerRowDTO>();
            string? wrong = DocumentCenterService.ValidateAnswers(FormOf(DocumentFormLimits.FieldMultipleChoice), new CenterFormSubmitDTO { Answers = [new CenterFormAnswerDTO { FieldId = 1, Values = ["Choir", "Lectors"] }] }, rows);
            string? tooLong = DocumentCenterService.ValidateAnswers(FormOf(DocumentFormLimits.FieldLongText), new CenterFormSubmitDTO { Answers = [new CenterFormAnswerDTO { FieldId = 1, Value = new string('a', DocumentFormLimits.AnswerMaxLength + 1) }] }, rows);
            string? required = DocumentCenterService.ValidateAnswers(FormOf(DocumentFormLimits.FieldMultipleChoice, isRequired: true), new CenterFormSubmitDTO { Answers = [new CenterFormAnswerDTO { FieldId = 1, Values = [" "] }] }, rows);

            Assert.Equal("Answer Must Be One Of The Listed Options.", wrong);
            Assert.Equal("Answer Must Be 4000 Characters Or Fewer.", tooLong);
            Assert.Equal("Answer Is Required.", required);
            Assert.Empty(rows);
        }

        /// <summary>A personalised PDF is filled with the user's data for the preview and the download; the activity is recorded.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewAndDownload_Personalised_ServeTheFilledPdf()
        {
            StoreFile();
            _repository.File!.IsPersonalised = true;
            _repository.Personalisation = Personalisation();
            var service = Service();

            var preview = await service.PreviewDocumentAsync(4, null);
            var download = await service.DownloadDocumentAsync(4, null);

            Assert.Equal(FakePdfFormFiller.Filled, Assert.IsType<FileDownloadResult>(preview.ResultData).Content);
            Assert.Equal(FakePdfFormFiller.Filled, Assert.IsType<FileDownloadResult>(download.ResultData).Content);
            Assert.Equal(2, _repository.Calls.Count(call => call == nameof(IDocumentCenterRepository.RecordActivityAsync)));
            var values = _pdfFiller.ReceivedValues!;
            Assert.Equal("Anna Smith", values[$"f_{DocumentPersonalisationKeys.MemberFullName}"]);
            Assert.Equal("04/03/1990", values[$"f_{DocumentPersonalisationKeys.MemberDateOfBirth}"]);
            Assert.Equal(ReportTexts.GenderText(1), values[$"f_{DocumentPersonalisationKeys.MemberGender}"]);
            Assert.Equal("Illinois", values[$"f_{DocumentPersonalisationKeys.State}"]);
            Assert.False(values.ContainsKey($"f_{DocumentPersonalisationKeys.MemberMobile}"));
            Assert.Equal(ConversionHelper.FormatDate(DateTime.UtcNow), values[$"f_{DocumentPersonalisationKeys.TodayDate}"]);
        }

        /// <summary>The blank form is served when the user has no member, the file has no map, the file is not personalised, or filling fails (logged).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Preview_Personalised_FallsBackToTheBlankForm()
        {
            StoreFile();
            var service = Service();
            var plain = await service.PreviewDocumentAsync(4, null);
            _repository.File!.IsPersonalised = true;
            _repository.Personalisation = new DocumentPersonalisationResult { FieldMap = Personalisation().FieldMap };
            var noMember = await service.PreviewDocumentAsync(4, null);
            _repository.Personalisation = new DocumentPersonalisationResult { Data = Personalisation().Data };
            var noMap = await service.PreviewDocumentAsync(4, null);
            _repository.Personalisation = Personalisation();
            _pdfFiller.Throws = true;
            var failed = await service.PreviewDocumentAsync(4, null);

            Assert.All([plain, noMember, noMap, failed], result => Assert.Equal(_pdf, Assert.IsType<FileDownloadResult>(result.ResultData).Content));
            Assert.Equal([ParishLogMessages.DocumentPdfUnreadable], Logged(LogLevel.Warning));
        }

        /// <summary>An Online Form has no file: the preview and the download answer 422.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task OnlineForm_PreviewAndDownload_Return422()
        {
            _repository.File = new CenterDocumentFileResult { Result = (int)DocumentFileAccess.OnlineForm };
            var service = Service();

            ResultArgs[] results = [await service.PreviewDocumentAsync(4, null), await service.DownloadDocumentAsync(4, null)];

            Assert.All(results, result => Assert.Equal((ErrorCodes.UnprocessableEntity, ParishMessages.DocumentOnlineFormHasNoFile), (result.StatusCode, result.StatusMessage)));
        }

        /// <summary>The repository sends ActionIds 8 to 11 with the token scope and the values.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Repository_SendsTheDc3ActionsAndValues()
        {
            var handler = new RecordingDapperHandler();
            var repository = new DocumentCenterRepository(handler, new UserContextData { UserId = 44, ParishId = 33, RoleId = 10 });

            await repository.GetFormAsync(6);
            await repository.SubmitFormAsync(6, [new DocumentFormAnswerRowDTO { FieldId = 1, Value = "Anna" }], ParishNotificationContents.DocumentFormSubmittedTitle);
            await repository.GetMyFormSubmissionsAsync(new MyFormSubmissionQueryDTO());
            await repository.GetPersonalisationAsync(6, 9);

            DefaultNumber[] actions = [DefaultNumber.Eight, DefaultNumber.Nine, DefaultNumber.Ten, DefaultNumber.Eleven];
            Assert.Equal(4, handler.Calls.Count);
            for (int index = 0; index < actions.Length; index++)
            {
                var call = handler.Calls[index];
                Assert.Equal(StoredProcedure.DocumentCenterManage, call.Sql);
                Assert.Equal(CommandType.StoredProcedure, call.CommandType);
                Assert.Equal((int)actions[index], call.Parameters.Get<int>(Params.Common.ActionId));
                Assert.Equal(33, call.Parameters.Get<int>(Params.Common.ParishId));
                Assert.Equal(44, call.Parameters.Get<int>(Params.Authentication.UserId));
            }

            Assert.Equal(6, handler.Calls[0].Parameters.Get<int>(Params.Common.Id));
            Assert.Contains(Params.DocumentCenter.Answers.TrimStart('@'), handler.Calls[1].Parameters.ParameterNames);
            Assert.Equal(ParishNotificationContents.DocumentFormSubmittedTitle, handler.Calls[1].Parameters.Get<string>(Params.DocumentLibrary.NotifyTitle));
            Assert.Equal(9, handler.Calls[3].Parameters.Get<int>(Params.Common.FileId));
        }
    }
}
