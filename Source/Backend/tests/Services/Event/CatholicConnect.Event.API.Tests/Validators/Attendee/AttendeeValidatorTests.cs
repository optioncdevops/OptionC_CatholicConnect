namespace CatholicConnect.Event.API.Tests.Validators.Attendee
{
    /// <summary>
    /// Tests for the attendee validators: the list query (event, ticket filter), the import upload (required, size, name, .xlsx by extension and first bytes) and the
    /// staff add and edit forms (the phase 5 attendee rules reused by the Attendees page).
    /// </summary>
    public class AttendeeValidatorTests
    {
        private static readonly byte[] _xlsx = [0x50, 0x4B, 0x03, 0x04, 0x14, 0x00];

        private static FormFile File(string name, byte[] content, long? length = null)
        {
            return new FormFile(new MemoryStream(content), 0, length ?? content.Length, "file", name);
        }

        private static string[] ImportMessages(FormFile? file)
        {
            return [.. new AttendeeImportDTOValidator().Validate(new AttendeeImportDTO { File = file }).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] QueryMessages(AttendeeQueryDTO query)
        {
            return [.. new AttendeeQueryDTOValidator().Validate(query).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Query_EventAndFilters_IsValid()
        {
            Assert.Empty(QueryMessages(new AttendeeQueryDTO { EventId = 5, TicketId = 7, IsPaid = false, CheckedIn = true }));
            Assert.Empty(QueryMessages(new AttendeeQueryDTO { EventId = 5 }));
        }

        [Fact]
        public void Query_NoEvent_FailsWithEventRequired()
        {
            Assert.Equal([EventMessages.EventIdRequired], QueryMessages(new AttendeeQueryDTO()));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Query_TicketNotPositive_FailsWithTicketFilterInvalid(int ticketId)
        {
            Assert.Equal([EventMessages.AttendeeTicketFilterInvalid], QueryMessages(new AttendeeQueryDTO { EventId = 5, TicketId = ticketId }));
        }

        [Fact]
        public void Query_PageSizeAboveTheMaximum_Fails()
        {
            Assert.NotEmpty(QueryMessages(new AttendeeQueryDTO { EventId = 5, PageSize = Constant.Paging.MaxPageSize + 1 }));
        }

        [Fact]
        public void Import_Xlsx_IsValid()
        {
            Assert.Empty(ImportMessages(File("attendees.xlsx", _xlsx)));
            Assert.Empty(ImportMessages(File("ATTENDEES.XLSX", _xlsx)));
        }

        [Fact]
        public void Import_NoFileOrEmpty_FailsWithFileRequired()
        {
            Assert.Equal([EventMessages.ImportFileRequired], ImportMessages(null));
            Assert.Equal([EventMessages.ImportFileRequired], ImportMessages(File("a.xlsx", [])));
        }

        [Fact]
        public void Import_Over2Mb_FailsWithFileTooLarge()
        {
            Assert.Equal([EventMessages.ImportFileTooLarge], ImportMessages(File("a.xlsx", _xlsx, (2 * 1024 * 1024) + 1)));
            Assert.Empty(ImportMessages(File("a.xlsx", _xlsx, 2 * 1024 * 1024)));
        }

        [Fact]
        public void Import_NameOver100Characters_FailsWithNameTooLong()
        {
            Assert.Equal([EventMessages.ImportFileNameTooLong], ImportMessages(File(new string('n', 96) + ".xlsx", _xlsx)));
        }

        [Theory]
        [InlineData("a.xls")]
        [InlineData("a.csv")]
        [InlineData("a.zip")]
        [InlineData("a.xlsx.exe")]
        public void Import_WrongExtension_FailsWithInvalidType(string name)
        {
            Assert.Equal([EventMessages.ImportFileInvalidType], ImportMessages(File(name, _xlsx)));
        }

        [Fact]
        public void Import_NotAZipPackage_FailsWithInvalidType()
        {
            Assert.Equal([EventMessages.ImportFileInvalidType], ImportMessages(File("a.xlsx", "Ticket,First Name"u8.ToArray())));
            Assert.Equal([EventMessages.ImportFileInvalidType], ImportMessages(File("a.xlsx", [0x50, 0x4B])));
        }

        [Fact]
        public void SaveForm_TicketAndNames_IsValid()
        {
            var result = new AttendeeDTOValidator().Validate(new AttendeeDTO { TicketId = 7, FirstName = "Mary", LastName = "Jones", Email = "mary@example.org", Answers = [new AttendeeAnswerDTO { QuestionId = 31, Answer = "M" }] });

            Assert.True(result.IsValid);
        }

        [Fact]
        public void SaveForm_NoTicket_FailsWithReferenceInvalid()
        {
            var result = new AttendeeDTOValidator().Validate(new AttendeeDTO { FirstName = "Mary", LastName = "Jones" });

            Assert.Equal([EventMessages.AttendeeReferenceInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void EditForm_BlankNamesAndBadEmail_FailsWithEachMessage()
        {
            var result = new AttendeeBaseDTOValidator().Validate(new AttendeeBaseDTO { FirstName = " ", LastName = new string('x', 51), Email = "not-an-email" });

            Assert.Equal([EventMessages.AttendeeFirstNameInvalid, EventMessages.AttendeeLastNameInvalid, EventMessages.AttendeeEmailInvalid], result.Errors.Select(error => error.ErrorMessage));
        }
    }
}
