namespace CatholicConnect.Parish.API.Tests.Validators.DocumentForm
{
    /// <summary>
    /// Tests for the phase DC3 validators: the field editor (label, type, options of a choice field, help text, order, counts, duplicates), the submissions
    /// query and the review; the Documents Center form submission and My Submissions query; the document audience, the personalised flag, the Online Form
    /// access mode, the family picker and the field map.
    /// </summary>
    public class DocumentFormValidatorTests
    {
        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        /// <summary>Gets the accepted sort keys of the submissions list.</summary>
        public static TheoryData<string> SubmissionSorts { get; } =
            [DocumentFormLimits.SortBySubmittedAt, DocumentFormLimits.SortByUserName, DocumentFormLimits.SortByFamilyName, DocumentFormLimits.SortByStatus];

        /// <summary>Gets every field type that is not a choice.</summary>
        public static TheoryData<byte> PlainTypes { get; } =
        [
            DocumentFormLimits.FieldText, DocumentFormLimits.FieldLongText, DocumentFormLimits.FieldNumber, DocumentFormLimits.FieldDate, DocumentFormLimits.FieldEmail,
            DocumentFormLimits.FieldPhone, DocumentFormLimits.FieldYesNo
        ];

        /// <summary>The messages of a validation.</summary>
        /// <typeparam name="T">The request type.</typeparam>
        /// <param name="validator">The validator.</param>
        /// <param name="input">The request.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages<T>(FluentValidation.IValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A valid text field.</summary>
        /// <returns>The field.</returns>
        private static DocumentFormFieldDTO Text()
        {
            return new DocumentFormFieldDTO { Label = "Full Name", FieldType = DocumentFormLimits.FieldText, IsRequired = true, SortOrder = 1 };
        }

        /// <summary>A valid Single Choice field.</summary>
        /// <returns>The field.</returns>
        private static DocumentFormFieldDTO Choice()
        {
            return new DocumentFormFieldDTO { Id = 3, Label = "Mass Time", FieldType = DocumentFormLimits.FieldSingleChoice, Options = ["8 AM", "10 AM"], SortOrder = 2 };
        }

        /// <summary>A valid View And Download document form.</summary>
        /// <returns>The form.</returns>
        private static DocumentDTO Document()
        {
            return new DocumentDTO { CategoryId = 1, Title = "Registration", AccessMode = DocumentLimits.AccessModeViewAndDownload, LanguageId = 1, File = new FormFile(new MemoryStream(_pdf), 0, _pdf.Length, "file", "form.pdf") };
        }

        /// <summary>A field map of document 4, file 9 with the given rows.</summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The map.</returns>
        private static DocumentFieldMapDTO FieldMap(params DocumentFieldMapRowDTO[] rows)
        {
            return new DocumentFieldMapDTO { DocumentId = 4, FileId = 9, Fields = [.. rows] };
        }

        /// <summary>A valid field passes; a valid choice field passes.</summary>
        [Fact]
        public void Field_Valid_Passes()
        {
            Assert.Empty(Messages(new DocumentFormFieldDTOValidator(), Text()));
            Assert.Empty(Messages(new DocumentFormFieldDTOValidator(), Choice()));
        }

        /// <summary>The label is required and at most 150 characters; the type is 1 to 9; the help text at most 300; the order 0 to 999; a given id positive.</summary>
        [Fact]
        public void Field_Rules_GiveTheirMessages()
        {
            var validator = new DocumentFormFieldDTOValidator();
            var blank = Text();
            blank.Label = "   ";
            var longLabel = Text();
            longLabel.Label = new string('a', DocumentFormLimits.LabelMaxLength + 1);
            var badType = Text();
            badType.FieldType = 10;
            var longHelp = Text();
            longHelp.HelpText = new string('a', DocumentFormLimits.HelpTextMaxLength + 1);
            var badOrder = Text();
            badOrder.SortOrder = DocumentFormLimits.SortOrderMax + 1;
            var badId = Text();
            badId.Id = 0;

            Assert.Equal([ParishMessages.DocumentFormLabelRequired], Messages(validator, blank));
            Assert.Equal([ParishMessages.DocumentFormLabelTooLong], Messages(validator, longLabel));
            Assert.Equal([ParishMessages.DocumentFormFieldTypeInvalid], Messages(validator, badType));
            Assert.Equal([ParishMessages.DocumentFormHelpTextTooLong], Messages(validator, longHelp));
            Assert.Equal([ParishMessages.DocumentFormSortOrderInvalid], Messages(validator, badOrder));
            Assert.Equal([ParishMessages.DocumentFormFieldInvalid], Messages(validator, badId));
        }

        /// <summary>A choice field needs 2 to 20 distinct options of 1 to 100 characters.</summary>
        [Fact]
        public void ChoiceField_Options_AreChecked()
        {
            var validator = new DocumentFormFieldDTOValidator();
            var one = Choice();
            one.Options = ["8 AM"];
            var many = Choice();
            many.Options = [.. Enumerable.Range(1, DocumentFormLimits.MaxOptions + 1).Select(number => $"f{number}")];
            var blank = Choice();
            blank.Options = ["8 AM", " "];
            var longOption = Choice();
            longOption.Options = ["8 AM", new string('a', DocumentFormLimits.OptionMaxLength + 1)];
            var duplicate = Choice();
            duplicate.Options = ["8 AM", "8 am"];

            Assert.Equal([ParishMessages.DocumentFormOptionsRequired], Messages(validator, one));
            Assert.Equal([ParishMessages.DocumentFormOptionsRequired], Messages(validator, many));
            Assert.Equal([ParishMessages.DocumentFormOptionInvalid], Messages(validator, blank));
            Assert.Equal([ParishMessages.DocumentFormOptionInvalid], Messages(validator, longOption));
            Assert.Equal([ParishMessages.DocumentFormOptionsDuplicate], Messages(validator, duplicate));
        }

        /// <summary>A field that is not a choice cannot have options.</summary>
        /// <param name="fieldType">The field type.</param>
        [Theory]
        [MemberData(nameof(PlainTypes))]
        public void PlainField_WithOptions_Fails(byte fieldType)
        {
            var field = Text();
            field.FieldType = fieldType;
            Assert.Empty(Messages(new DocumentFormFieldDTOValidator(), field));
            field.Options = ["A", "B"];

            Assert.Equal([ParishMessages.DocumentFormOptionsNotAllowed], Messages(new DocumentFormFieldDTOValidator(), field));
        }

        /// <summary>The field save needs a document, at most 80 rows and 40 active fields, each existing field once, and valid rows.</summary>
        [Fact]
        public void Form_Rules_GiveTheirMessages()
        {
            var validator = new DocumentFormDTOValidator();
            var tooManyRows = new DocumentFormDTO { DocumentId = 4, Fields = [.. Enumerable.Range(0, DocumentFormLimits.MaxFieldRows + 1).Select(_ => Text())] };
            var tooManyActive = new DocumentFormDTO { DocumentId = 4, Fields = [.. Enumerable.Range(0, DocumentFormLimits.MaxFields + 1).Select(_ => Text())] };
            var inactive = new DocumentFormDTO { DocumentId = 4, Fields = [.. Enumerable.Range(0, DocumentFormLimits.MaxFields + 1).Select(_ => Text())] };
            inactive.Fields[0].IsActive = false;
            var duplicate = new DocumentFormDTO { DocumentId = 4, Fields = [Choice(), Choice()] };
            var badRow = new DocumentFormDTO { DocumentId = 4, Fields = [new DocumentFormFieldDTO { Label = string.Empty, FieldType = DocumentFormLimits.FieldText }] };

            Assert.Empty(Messages(validator, new DocumentFormDTO { DocumentId = 4, Fields = [Text(), Choice()] }));
            Assert.Empty(Messages(validator, new DocumentFormDTO { DocumentId = 4 }));
            Assert.Empty(Messages(validator, inactive));
            Assert.Equal([ParishMessages.DocumentInvalid], Messages(validator, new DocumentFormDTO()));
            Assert.Equal([ParishMessages.DocumentFormFieldRowsTooMany], Messages(validator, tooManyRows));
            Assert.Equal([ParishMessages.DocumentFormFieldsTooMany], Messages(validator, tooManyActive));
            Assert.Equal([ParishMessages.DocumentFormFieldDuplicate], Messages(validator, duplicate));
            Assert.Equal([ParishMessages.DocumentFormLabelRequired], Messages(validator, badRow));
        }

        /// <summary>The submissions query passes with each whitelisted sort and fails without a document, with another sort or status.</summary>
        /// <param name="sortBy">The sort key.</param>
        [Theory]
        [MemberData(nameof(SubmissionSorts))]
        public void SubmissionQuery_Whitelisted_Passes(string sortBy)
        {
            var validator = new DocumentFormSubmissionQueryDTOValidator();

            Assert.Empty(Messages(validator, new DocumentFormSubmissionQueryDTO { DocumentId = 4, SortBy = sortBy, Status = DocumentFormLimits.StatusReviewed }));
            Assert.Equal([ParishMessages.DocumentInvalid], Messages(validator, new DocumentFormSubmissionQueryDTO { SortBy = sortBy }));
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator, new DocumentFormSubmissionQueryDTO { DocumentId = 4, SortBy = "parishId" }));
            Assert.Equal([ParishMessages.DocumentFormStatusInvalid], Messages(validator, new DocumentFormSubmissionQueryDTO { DocumentId = 4, Status = 3 }));
        }

        /// <summary>The review needs a positive submission.</summary>
        [Fact]
        public void Review_NeedsASubmission()
        {
            Assert.Empty(Messages(new DocumentFormReviewDTOValidator(), new DocumentFormReviewDTO { Id = 8 }));
            Assert.Equal([ParishMessages.DocumentFormSubmissionInvalid], Messages(new DocumentFormReviewDTOValidator(), new DocumentFormReviewDTO()));
        }

        /// <summary>The submission needs a document, at most 80 answers, each for a positive field and each field once.</summary>
        [Fact]
        public void Submit_Rules_GiveTheirMessages()
        {
            var validator = new CenterFormSubmitDTOValidator();
            var tooMany = new CenterFormSubmitDTO { DocumentId = 4, Answers = [.. Enumerable.Range(1, DocumentFormLimits.MaxAnswers + 1).Select(id => new CenterFormAnswerDTO { FieldId = id })] };

            Assert.Empty(Messages(validator, new CenterFormSubmitDTO { DocumentId = 4, Answers = [new CenterFormAnswerDTO { FieldId = 2, Value = "Anna" }, new CenterFormAnswerDTO { FieldId = 3, Values = ["A"] }] }));
            Assert.Equal([ParishMessages.DocumentInvalid], Messages(validator, new CenterFormSubmitDTO()));
            Assert.Equal([ParishMessages.DocumentFormAnswersTooMany], Messages(validator, tooMany));
            Assert.Equal([ParishMessages.DocumentFormAnswerFieldRequired], Messages(validator, new CenterFormSubmitDTO { DocumentId = 4, Answers = [new CenterFormAnswerDTO()] }));
            Assert.Equal([ParishMessages.DocumentFormAnswerDuplicate], Messages(validator, new CenterFormSubmitDTO { DocumentId = 4, Answers = [new CenterFormAnswerDTO { FieldId = 2 }, new CenterFormAnswerDTO { FieldId = 2 }] }));
        }

        /// <summary>My Submissions sorts by newest or title only.</summary>
        [Fact]
        public void MySubmissions_SortWhitelist()
        {
            var validator = new MyFormSubmissionQueryDTOValidator();

            Assert.Empty(Messages(validator, new MyFormSubmissionQueryDTO { SortBy = DocumentFormLimits.MySortByNewest }));
            Assert.Empty(Messages(validator, new MyFormSubmissionQueryDTO { SortBy = DocumentFormLimits.MySortByTitle }));
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(validator, new MyFormSubmissionQueryDTO { SortBy = "userId" }));
        }

        /// <summary>The audience is 1 or 2; Selected Families needs 1 to 500 distinct positive families; All Parishioners ignores the list.</summary>
        [Fact]
        public void Audience_Rules_GiveTheirMessages()
        {
            var validator = new DocumentDTOValidator();
            var all = Document();
            all.FamilyIds = [0, 0];
            var selected = Document();
            selected.Audience = DocumentLimits.AudienceSelectedFamilies;
            selected.FamilyIds = [5, 6];
            var none = Document();
            none.Audience = DocumentLimits.AudienceSelectedFamilies;
            var tooMany = Document();
            tooMany.Audience = DocumentLimits.AudienceSelectedFamilies;
            tooMany.FamilyIds = [.. Enumerable.Range(1, DocumentLimits.MaxAudienceFamilies + 1)];
            var repeated = Document();
            repeated.Audience = DocumentLimits.AudienceSelectedFamilies;
            repeated.FamilyIds = [5, 5];
            var badAudience = Document();
            badAudience.Audience = 3;

            Assert.Empty(Messages(validator, all));
            Assert.Empty(Messages(validator, selected));
            Assert.Equal([ParishMessages.DocumentAudienceFamiliesRequired], Messages(validator, none));
            Assert.Equal([ParishMessages.DocumentAudienceFamiliesTooMany], Messages(validator, tooMany));
            Assert.Equal([ParishMessages.DocumentAudienceFamilyInvalid], Messages(validator, repeated));
            Assert.Equal([ParishMessages.DocumentAudienceInvalid], Messages(validator, badAudience));
        }

        /// <summary>A personalised document is View Only or View And Download with a PDF file.</summary>
        [Fact]
        public void Personalised_Rules_GiveTheirMessages()
        {
            var validator = new DocumentDTOValidator();
            var pdf = Document();
            pdf.IsPersonalised = true;
            var link = new DocumentDTO { CategoryId = 1, Title = "Events", AccessMode = DocumentLimits.AccessModeLink, LinkUrl = "/events", IsPersonalised = true };
            var word = Document();
            word.IsPersonalised = true;
            word.File = new FormFile(new MemoryStream(_pdf), 0, _pdf.Length, "file", "form.docx");

            Assert.Empty(Messages(validator, pdf));
            Assert.Equal([ParishMessages.DocumentPersonalisedModeInvalid], Messages(validator, link));
            Assert.Equal([ParishMessages.DocumentPersonalisedNeedsPdf], Messages(validator, word));
        }

        /// <summary>An Online Form is accepted without a file or language and refuses a file.</summary>
        [Fact]
        public void OnlineForm_HasNoFile()
        {
            var validator = new DocumentDTOValidator();
            var form = new DocumentDTO { CategoryId = 1, Title = "Volunteer Sign-Up", AccessMode = DocumentLimits.AccessModeOnlineForm };
            var withFile = Document();
            withFile.AccessMode = DocumentLimits.AccessModeOnlineForm;

            Assert.Empty(Messages(validator, form));
            Assert.Equal([ParishMessages.DocumentFileNotAllowedForOnlineForm], Messages(validator, withFile));
            Assert.Empty(Messages(new DocumentQueryDTOValidator(), new DocumentQueryDTO { AccessMode = DocumentLimits.AccessModeOnlineForm }));
        }

        /// <summary>The family picker query uses the shared paging rules.</summary>
        [Fact]
        public void FamilyQuery_UsesThePagingRules()
        {
            Assert.Empty(Messages(new DocumentFamilyQueryDTOValidator(), new DocumentFamilyQueryDTO { Search = "smith" }));
            Assert.NotEmpty(Messages(new DocumentFamilyQueryDTOValidator(), new DocumentFamilyQueryDTO { PageNumber = 0 }));
        }

        /// <summary>The field map needs a document and a file, at most 200 rows, names of 1 to 200 characters, catalog keys and each name once.</summary>
        [Fact]
        public void FieldMap_Rules_GiveTheirMessages()
        {
            var validator = new DocumentFieldMapDTOValidator();
            var row = new DocumentFieldMapRowDTO { FieldName = "first_name", DataKey = DocumentPersonalisationKeys.MemberFirstName };

            Assert.Empty(Messages(validator, FieldMap(row, new DocumentFieldMapRowDTO { FieldName = "today", DataKey = DocumentPersonalisationKeys.TodayDate })));
            Assert.Empty(Messages(validator, FieldMap()));
            Assert.Equal([ParishMessages.DocumentInvalid], Messages(validator, new DocumentFieldMapDTO { FileId = 9 }));
            Assert.Equal([ParishMessages.DocumentFileChoiceInvalid], Messages(validator, new DocumentFieldMapDTO { DocumentId = 4 }));
            Assert.Equal([ParishMessages.DocumentFieldMapDuplicate], Messages(validator, FieldMap(row, row)));
            Assert.Equal([ParishMessages.DocumentFieldNameRequired], Messages(validator, FieldMap(new DocumentFieldMapRowDTO { DataKey = DocumentPersonalisationKeys.City })));
            Assert.Equal([ParishMessages.DocumentFieldNameTooLong], Messages(validator, FieldMap(new DocumentFieldMapRowDTO { FieldName = new string('a', DocumentLimits.FieldNameMaxLength + 1), DataKey = DocumentPersonalisationKeys.City })));
            Assert.Equal([ParishMessages.DocumentDataKeyInvalid], Messages(validator, FieldMap(new DocumentFieldMapRowDTO { FieldName = "x", DataKey = "Password" })));
            Assert.Equal([ParishMessages.DocumentFieldMapTooMany], Messages(validator, FieldMap([.. Enumerable.Range(0, DocumentLimits.MaxMappedFields + 1).Select(number => new DocumentFieldMapRowDTO { FieldName = $"f{number}", DataKey = DocumentPersonalisationKeys.City })])));
        }
    }
}
