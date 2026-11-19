namespace CatholicConnect.Event.Application.Services.Attendee
{
    /// <summary>
    /// Implementation of IAttendeeImportService: builds the per-event import template and reads and validates an uploaded workbook through the shared Excel helper
    /// (IExcelWorkbookService, decision D11). Pure: it reads no database and writes no file; the event's tickets and questions come in as a parameter.
    /// </summary>
    public partial class AttendeeImportService(IExcelWorkbookService excel): IAttendeeImportService
    {
        /// <summary>
        /// Gets the compiled e-mail format check (the same pattern as the invitation and attendee validators).
        /// </summary>
        [System.Text.RegularExpressions.GeneratedRegex(InvitationLimits.EmailPattern)]
        private static partial System.Text.RegularExpressions.Regex EmailFormat { get; }

        /// <summary>
        /// Builds the import template of an event: a sheet with the headers and a sheet of instructions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Download Template step.
        /// Request Flow: AttendeeService.GetImportTemplateAsync() -> AttendeeImportService.BuildTemplate() -> IExcelWorkbookService.CreateWorkbook().
        /// Validation Details: None.
        /// Business Logic: The header is Ticket, First Name, Last Name, Email and one column per question; date questions get the date format on the first 500 rows; the instruction sheet lists the tickets and the questions with their allowed values.
        /// Response Details: The bytes of the workbook.
        /// </remarks>
        /// <param name="template">The event's tickets and questions.</param>
        /// <returns>The bytes of the .xlsx workbook.</returns>
        public byte[] BuildTemplate(AttendeeImportTemplateResult template)
        {
            ArgumentNullException.ThrowIfNull(template);
            List<string?> header = [AttendeeLimits.ImportTicketHeader, AttendeeLimits.ImportFirstNameHeader, AttendeeLimits.ImportLastNameHeader, AttendeeLimits.ImportEmailHeader];
            header.AddRange(template.Questions.Select(question => (string?)question.Label));
            var dateColumns = new List<int>();
            for (int index = 0; index < template.Questions.Count; index++)
            {
                if (template.Questions[index].InputType == RegistrationLimits.InputDate)
                {
                    dateColumns.Add(AttendeeLimits.ImportFixedColumns + index + 1);
                }
            }

            List<IReadOnlyList<string?>> instructions =
            [
                [AttendeeImportText.Title],
                [AttendeeImportText.TicketLine],
                [AttendeeImportText.NameLine],
                [AttendeeImportText.EmailLine],
                [AttendeeImportText.QuestionLine],
                [AttendeeImportText.LimitLine],
                [AttendeeImportText.AllOrNoneLine],
                [null],
                [AttendeeImportText.TicketsHeading]
            ];
            instructions.AddRange(template.Tickets.Select(ticket => (IReadOnlyList<string?>)[$"{ticket.Name} ({(ticket.IsPaid ? AttendeeImportText.Paid : AttendeeImportText.Free)})"]));
            instructions.Add([null]);
            instructions.Add([AttendeeImportText.QuestionsHeading]);
            foreach (var question in template.Questions)
            {
                string note = question.InputType == RegistrationLimits.InputDate ? AttendeeImportText.DateFormatNote
                    : question.InputType is RegistrationLimits.InputRadio or RegistrationLimits.InputDropdown ? AttendeeImportText.AllowedValues + string.Join(", ", (question.Options ?? string.Empty).Split(RegistrationLimits.OptionSeparator).Select(option => option.Trim()))
                    : question.InputType == RegistrationLimits.InputEmail ? AttendeeImportText.EmailNote
                    : question.InputType == RegistrationLimits.InputPhone ? AttendeeImportText.PhoneNote
                    : question.InputType == RegistrationLimits.InputNumber ? AttendeeImportText.NumberNote
                    : AttendeeImportText.TextNote;
                instructions.Add([$"{question.Label} ({(question.IsRequired ? AttendeeImportText.Required : AttendeeImportText.Optional)}): {note}"]);
            }

            var sheets = new List<ExcelSheetData>
            {
                new()
                {
                    Name = AttendeeLimits.ImportSheetName,
                    Rows = [header],
                    BoldFirstRow = true,
                    DateColumns = dateColumns,
                    DateRows = AttendeeLimits.ImportMaxRows,
                    ColumnWidths = [.. header.Select(_ => AttendeeLimits.ImportColumnWidth)]
                },
                new()
                {
                    Name = AttendeeLimits.ImportInstructionSheetName,
                    Rows = instructions,
                    BoldFirstRow = true,
                    ColumnWidths = [AttendeeImportText.InstructionColumnWidth]
                }
            };
            return excel.CreateWorkbook(sheets);
        }

        /// <summary>
        /// Reads an uploaded workbook and validates every row against the event's tickets and questions.
        /// </summary>
        /// <remarks>
        /// Purpose: The Import step.
        /// Request Flow: AttendeeService.ImportAttendeesAsync() -> AttendeeImportService.ParseImport() -> IExcelWorkbookService.ReadFirstSheet().
        /// Validation Details: The header row must be the template header; at most 500 data rows; names 1 to 50, e-mail format, ticket name, required answers, options and dates.
        /// Business Logic: Blank rows are skipped; every problem of a row is joined in one message; at most 100 rows are listed; the valid rows become the JSON array of the procedure.
        /// Response Details: The plan: a file failure, the error rows, or the rows as JSON.
        /// </remarks>
        /// <param name="stream">A seekable stream holding the workbook.</param>
        /// <param name="template">The event's tickets and questions.</param>
        /// <returns>The plan.</returns>
        public AttendeeImportPlan ParseImport(Stream stream, AttendeeImportTemplateResult template)
        {
            ArgumentNullException.ThrowIfNull(stream);
            ArgumentNullException.ThrowIfNull(template);
            var plan = new AttendeeImportPlan();
            int columns = AttendeeLimits.ImportFixedColumns + template.Questions.Count;
            ExcelSheetContent sheet;
            try
            {
                sheet = excel.ReadFirstSheet(stream, AttendeeLimits.ImportMaxRows + AttendeeLimits.ImportFirstDataRow, columns + 1);
            }
            catch (InvalidDataException)
            {
                plan.FailureMessage = EventMessages.ImportNotWorkbook;
                return plan;
            }

            List<string> expected = [AttendeeLimits.ImportTicketHeader, AttendeeLimits.ImportFirstNameHeader, AttendeeLimits.ImportLastNameHeader, AttendeeLimits.ImportEmailHeader];
            expected.AddRange(template.Questions.Select(question => question.Label));
            var headerRow = sheet.Rows.Count > 0 ? sheet.Rows[0] : [];
            bool headerMatches = headerRow.Count >= expected.Count
                && (headerRow.Count <= columns || string.IsNullOrWhiteSpace(headerRow[columns]))
                && expected.Select((label, index) => string.Equals(headerRow[index]?.Trim(), label.Trim(), StringComparison.OrdinalIgnoreCase)).All(same => same);
            if (!headerMatches)
            {
                plan.FailureMessage = EventMessages.ImportColumnsMismatch;
                return plan;
            }

            var rows = new List<object>();
            for (int index = 1; index < sheet.Rows.Count; index++)
            {
                var cells = sheet.Rows[index];
                if (cells.All(string.IsNullOrWhiteSpace))
                {
                    continue;
                }

                plan.RowCount++;
                int rowNumber = index + 1;
                var problems = new List<string>();
                var ticket = template.Tickets.FirstOrDefault(candidate => string.Equals(candidate.Name.Trim(), cells[0]?.Trim(), StringComparison.OrdinalIgnoreCase));
                if (ticket is null)
                {
                    problems.Add(EventMessages.ImportTicketUnknown);
                }

                string firstName = cells[1]?.Trim() ?? string.Empty;
                string lastName = cells[2]?.Trim() ?? string.Empty;
                if (firstName.Length is 0 or > BookingLimits.NameMaxLength || lastName.Length is 0 or > BookingLimits.NameMaxLength)
                {
                    problems.Add(EventMessages.ImportNameInvalid);
                }

                string? email = string.IsNullOrWhiteSpace(cells[3]) ? null : cells[3]!.Trim();
                if (email is not null && (email.Length > BookingLimits.EmailMaxLength || !EmailFormat.IsMatch(email)))
                {
                    problems.Add(EventMessages.ImportEmailInvalid);
                }

                var answers = new List<AttendeeAnswerDTO>();
                for (int position = 0; position < template.Questions.Count; position++)
                {
                    var question = template.Questions[position];
                    string? answer = string.IsNullOrWhiteSpace(cells[AttendeeLimits.ImportFixedColumns + position]) ? null : cells[AttendeeLimits.ImportFixedColumns + position]!.Trim();
                    if (answer is null)
                    {
                        if (question.IsRequired)
                        {
                            problems.Add($"{question.Label}: {EventMessages.ImportAnswerMissing}");
                        }
                    }
                    else if (answer.Length > BookingLimits.AnswerMaxLength)
                    {
                        problems.Add($"{question.Label}: {EventMessages.ImportAnswerTooLong}");
                    }
                    else if (question.InputType is RegistrationLimits.InputRadio or RegistrationLimits.InputDropdown)
                    {
                        string? option = (question.Options ?? string.Empty).Split(RegistrationLimits.OptionSeparator).Select(candidate => candidate.Trim()).FirstOrDefault(candidate => string.Equals(candidate, answer, StringComparison.OrdinalIgnoreCase));
                        if (option is null)
                        {
                            problems.Add($"{question.Label}: {EventMessages.ImportAnswerInvalid}");
                        }
                        else
                        {
                            answers.Add(new AttendeeAnswerDTO { QuestionId = question.Id, Answer = option });
                        }
                    }
                    else if (question.InputType == RegistrationLimits.InputDate)
                    {
                        if (DateOnly.TryParseExact(answer, EventLimits.DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                        {
                            answers.Add(new AttendeeAnswerDTO { QuestionId = question.Id, Answer = answer });
                        }
                        else
                        {
                            problems.Add($"{question.Label}: {EventMessages.ImportAnswerInvalid}");
                        }
                    }
                    else
                    {
                        answers.Add(new AttendeeAnswerDTO { QuestionId = question.Id, Answer = answer });
                    }
                }

                if (problems.Count > 0)
                {
                    if (plan.Errors.Count < AttendeeLimits.ImportMaxErrors)
                    {
                        plan.Errors.Add(new AttendeeImportRowResult { Row = rowNumber, Message = string.Join(' ', problems) });
                    }
                }
                else
                {
                    rows.Add(new { Row = rowNumber, TicketId = ticket!.Id, FirstName = firstName, LastName = lastName, Email = email, Answers = answers });
                }
            }

            if (plan.RowCount == 0)
            {
                plan.FailureMessage = EventMessages.ImportNoRows;
            }
            else if (plan.RowCount > AttendeeLimits.ImportMaxRows || sheet.HasMoreRows)
            {
                plan.FailureMessage = EventMessages.ImportTooManyRows;
                plan.Errors = [];
            }
            else if (plan.Errors.Count == 0)
            {
                plan.RowsJson = CommonMethods.SerializeObject(rows);
            }

            return plan;
        }
    }
}
