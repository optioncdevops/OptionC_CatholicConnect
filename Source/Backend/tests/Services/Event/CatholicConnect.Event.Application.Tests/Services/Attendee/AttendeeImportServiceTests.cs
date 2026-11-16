namespace CatholicConnect.Event.Application.Tests.Services.Attendee
{
    /// <summary>
    /// Tests for <see cref="AttendeeImportService"/> with the real shared Excel helper (decision D11): the template has the fixed columns, one column per question and
    /// the instructions sheet; a workbook made from it is read back and every row rule is checked (ticket, names, e-mail, required answers, options, dates), the header,
    /// the empty file, the row limit, a file that is not a workbook, blank rows and the JSON of the valid rows.
    /// </summary>
    public class AttendeeImportServiceTests
    {
        private readonly ExcelWorkbookService _excel = new();

        private static AttendeeImportTemplateResult Template()
        {
            return new AttendeeImportTemplateResult
            {
                EventName = "Parish Feast",
                Tickets = [new ImportTicketResult { Id = 7, Name = "General", IsPaid = true }, new ImportTicketResult { Id = 8, Name = "Child" }],
                Questions =
                [
                    new RegistrationQuestionResult { Id = 31, Label = "Shirt Size", InputType = RegistrationLimits.InputDropdown, Options = "S, M, L", IsRequired = true },
                    new RegistrationQuestionResult { Id = 32, Label = "Birth Date", InputType = RegistrationLimits.InputDate },
                    new RegistrationQuestionResult { Id = 33, Label = "Parish", InputType = 1 }
                ]
            };
        }

        private AttendeeImportPlan Parse(params string?[][] rows)
        {
            List<IReadOnlyList<string?>> sheetRows = [["Ticket", "First Name", "Last Name", "Email", "Shirt Size", "Birth Date", "Parish"]];
            sheetRows.AddRange(rows);
            return ParseSheet(sheetRows);
        }

        private AttendeeImportPlan ParseSheet(List<IReadOnlyList<string?>> rows)
        {
            byte[] bytes = _excel.CreateWorkbook([new ExcelSheetData { Name = "Attendees", Rows = rows }]);
            using var stream = new MemoryStream(bytes);
            return new AttendeeImportService(_excel).ParseImport(stream, Template());
        }

        [Fact]
        public void BuildTemplate_Workbook_HasTheHeaderOfTheEvent()
        {
            byte[] bytes = new AttendeeImportService(_excel).BuildTemplate(Template());

            using var stream = new MemoryStream(bytes);
            var sheet = _excel.ReadFirstSheet(stream, 5, 10);
            Assert.Equal(AttendeeLimits.ImportSheetName, sheet.Name);
            Assert.Equal(["Ticket", "First Name", "Last Name", "Email", "Shirt Size", "Birth Date", "Parish"], sheet.Rows[0]);
        }

        [Fact]
        public void ParseImport_TheEmptyTemplate_AnswersNoRows()
        {
            byte[] bytes = new AttendeeImportService(_excel).BuildTemplate(Template());
            using var stream = new MemoryStream(bytes);

            var plan = new AttendeeImportService(_excel).ParseImport(stream, Template());

            Assert.Equal(EventMessages.ImportNoRows, plan.FailureMessage);
            Assert.Null(plan.RowsJson);
        }

        [Fact]
        public void ParseImport_ValidRows_AnswersTheRowsAsJson()
        {
            var plan = Parse(["general", " Mary ", "Jones", "mary@example.org", "m", "2010-05-01", "St Paul"], ["Child", "Tom", "Jones", null, "L", null, null]);

            Assert.Null(plan.FailureMessage);
            Assert.Empty(plan.Errors);
            Assert.Equal(2, plan.RowCount);
            string json = Assert.IsType<string>(plan.RowsJson);
            Assert.Contains("\"TicketId\":7", json, StringComparison.Ordinal);
            Assert.Contains("\"FirstName\":\"Mary\"", json, StringComparison.Ordinal);
            Assert.Contains("\"Answer\":\"M\"", json, StringComparison.Ordinal);
            Assert.Contains("\"Answer\":\"2010-05-01\"", json, StringComparison.Ordinal);
            Assert.Contains("\"Row\":3", json, StringComparison.Ordinal);
        }

        [Fact]
        public void ParseImport_BlankRows_AreSkipped()
        {
            var plan = Parse([null, null, null, null, null, null, null], ["General", "Mary", "Jones", null, "S", null, null]);

            Assert.Equal(1, plan.RowCount);
            Assert.NotNull(plan.RowsJson);
        }

        [Fact]
        public void ParseImport_WrongRows_ListsEveryProblemWithItsRowAndWritesNoJson()
        {
            var plan = Parse(
                ["VIP", "Mary", "Jones", null, "S", null, null],
                ["General", " ", "Jones", "not-an-email", "S", null, null],
                ["General", "Tom", "Jones", null, null, "01/05/2010", null],
                ["General", "Ann", "Lee", null, "XL", null, null]);

            Assert.Null(plan.RowsJson);
            Assert.Equal([2, 3, 4, 5], plan.Errors.Select(error => error.Row));
            Assert.Equal(EventMessages.ImportTicketUnknown, plan.Errors[0].Message);
            Assert.Contains(EventMessages.ImportNameInvalid, plan.Errors[1].Message, StringComparison.Ordinal);
            Assert.Contains(EventMessages.ImportEmailInvalid, plan.Errors[1].Message, StringComparison.Ordinal);
            Assert.Contains($"Shirt Size: {EventMessages.ImportAnswerMissing}", plan.Errors[2].Message, StringComparison.Ordinal);
            Assert.Contains($"Birth Date: {EventMessages.ImportAnswerInvalid}", plan.Errors[2].Message, StringComparison.Ordinal);
            Assert.Equal($"Shirt Size: {EventMessages.ImportAnswerInvalid}", plan.Errors[3].Message);
        }

        [Fact]
        public void ParseImport_NameOver50OrAnswerOver1000_IsAnError()
        {
            var plan = Parse(["General", new string('x', 51), "Jones", null, "S", null, null], ["General", "Mary", "Jones", null, "S", null, new string('p', 1001)]);

            Assert.Equal(EventMessages.ImportNameInvalid, plan.Errors[0].Message);
            Assert.Equal($"Parish: {EventMessages.ImportAnswerTooLong}", plan.Errors[1].Message);
        }

        [Fact]
        public void ParseImport_HeaderDifferent_AnswersColumnsMismatch()
        {
            var wrongOrder = ParseSheet([["First Name", "Ticket", "Last Name", "Email", "Shirt Size", "Birth Date", "Parish"], ["Mary", "General", "Jones", null, "S", null, null]]);
            var extraColumn = ParseSheet([["Ticket", "First Name", "Last Name", "Email", "Shirt Size", "Birth Date", "Parish", "Gender"], ["General", "Mary", "Jones", null, "S", null, null, "F"]]);
            var missingColumn = ParseSheet([["Ticket", "First Name", "Last Name", "Email", "Shirt Size", "Birth Date"], ["General", "Mary", "Jones", null, "S", null]]);

            Assert.Equal(EventMessages.ImportColumnsMismatch, wrongOrder.FailureMessage);
            Assert.Equal(EventMessages.ImportColumnsMismatch, extraColumn.FailureMessage);
            Assert.Equal(EventMessages.ImportColumnsMismatch, missingColumn.FailureMessage);
        }

        [Fact]
        public void ParseImport_HeaderInAnotherCaseWithSpaces_IsAccepted()
        {
            var plan = ParseSheet([[" ticket ", "FIRST NAME", "last name", "email", "shirt size", "birth date", "PARISH"], ["General", "Mary", "Jones", null, "S", null, null]]);

            Assert.Null(plan.FailureMessage);
            Assert.NotNull(plan.RowsJson);
        }

        [Fact]
        public void ParseImport_Over500Rows_AnswersTooManyRows()
        {
            string?[][] rows = Enumerable.Range(0, AttendeeLimits.ImportMaxRows + 1).Select(index => new string?[] { "General", $"Name{index}", "Jones", null, "S", null, null }).ToArray();

            var plan = Parse(rows);

            Assert.Equal(EventMessages.ImportTooManyRows, plan.FailureMessage);
            Assert.Empty(plan.Errors);
            Assert.Null(plan.RowsJson);
        }

        [Fact]
        public void ParseImport_Exactly500Rows_IsAccepted()
        {
            string?[][] rows = Enumerable.Range(0, AttendeeLimits.ImportMaxRows).Select(index => new string?[] { "General", $"Name{index}", "Jones", null, "S", null, null }).ToArray();

            var plan = Parse(rows);

            Assert.Null(plan.FailureMessage);
            Assert.Equal(AttendeeLimits.ImportMaxRows, plan.RowCount);
        }

        [Fact]
        public void ParseImport_MoreThan100WrongRows_ListsAtMost100()
        {
            string?[][] rows = Enumerable.Range(0, 150).Select(index => new string?[] { "VIP", $"Name{index}", "Jones", null, "S", null, null }).ToArray();

            var plan = Parse(rows);

            Assert.Equal(AttendeeLimits.ImportMaxErrors, plan.Errors.Count);
        }

        [Fact]
        public void ParseImport_NotAWorkbook_AnswersNotWorkbook()
        {
            using var stream = new MemoryStream("Ticket,First Name\nGeneral,Mary"u8.ToArray());

            var plan = new AttendeeImportService(_excel).ParseImport(stream, Template());

            Assert.Equal(EventMessages.ImportNotWorkbook, plan.FailureMessage);
        }
    }
}
