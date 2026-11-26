namespace CatholicConnect.Parish.API.Tests.Validators.Meeting
{
    /// <summary>
    /// Tests for the meeting validators: a valid meeting, update, query and attachment pass, and each failing rule gives its catalog message (the name, the venue,
    /// the attendees, the start and the end, the texts, the action items, the ministry, the identifier, the query and the PDF attachment rules).
    /// </summary>
    public class MeetingValidatorTests
    {
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 0x0A, 1, 2, 3];

        /// <summary>Gets attendee counts outside 0 to 9999.</summary>
        public static TheoryData<short> BadAttendees { get; } = [-1, MeetingLimits.AttendeesMax + 1];

        /// <summary>Gets attendee counts at the bounds.</summary>
        public static TheoryData<short> GoodAttendees { get; } = [0, MeetingLimits.AttendeesMax];

        /// <summary>A complete action item.</summary>
        /// <returns>The action item.</returns>
        private static MeetingActionItemDTO Item()
        {
            return new MeetingActionItemDTO { Item = "Print the notice", ResponsibleMinistryMemberId = 3, Deadline = new DateTime(2026, 12, 1) };
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static MeetingDTO Meeting()
        {
            return new MeetingDTO
            {
                Name = "Monthly Meeting",
                Venue = "Parish Hall",
                Attendees = 12,
                StartsAt = new DateTime(2026, 11, 10, 18, 0, 0),
                EndsAt = new DateTime(2026, 11, 10, 19, 30, 0),
                Agenda = "Budget",
                ActionItems = [Item()],
                MinistryId = 4
            };
        }

        /// <summary>A valid edit form.</summary>
        /// <returns>The form.</returns>
        private static MeetingUpdateDTO Update()
        {
            return new MeetingUpdateDTO
            {
                Id = 9,
                Name = "Monthly Meeting",
                Attendees = 12,
                StartsAt = new DateTime(2026, 11, 10, 18, 0, 0),
                EndsAt = new DateTime(2026, 11, 10, 19, 30, 0),
                ActionItems = [Item()]
            };
        }

        /// <summary>An uploaded file.</summary>
        /// <param name="content">The content.</param>
        /// <param name="name">The file name.</param>
        /// <returns>The file.</returns>
        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "file", name);
        }

        /// <summary>The messages of the add validator.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages in order.</returns>
        private static string[] Messages(MeetingDTO input)
        {
            return [.. new MeetingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of the update validator.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages in order.</returns>
        private static string[] Messages(MeetingUpdateDTO input)
        {
            return [.. new MeetingUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of the query validator.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages in order.</returns>
        private static string[] Messages(MeetingQueryDTO input)
        {
            return [.. new MeetingQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of the attachment validator for a file of meeting 5.</summary>
        /// <param name="file">The file, or null.</param>
        /// <returns>The messages in order.</returns>
        private static string[] AttachmentMessages(IFormFile? file)
        {
            return [.. new MeetingAttachmentDTOValidator().Validate(new MeetingAttachmentDTO { MeetingId = 5, File = file }).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A complete add form is valid.</summary>
        [Fact]
        public void Meeting_Valid_IsValid()
        {
            Assert.Empty(Messages(Meeting()));
        }

        /// <summary>Every column at its limit is valid, and an end equal to the start is valid.</summary>
        [Fact]
        public void Meeting_EveryColumnAtItsLimit_IsValid()
        {
            var input = Meeting();
            input.Name = new string('a', MeetingLimits.NameMaxLength);
            input.Venue = new string('a', MeetingLimits.VenueMaxLength);
            input.EndsAt = input.StartsAt;
            input.Agenda = new string('a', MeetingLimits.TextMaxLength);
            input.Proceedings = new string('a', MeetingLimits.TextMaxLength);
            input.Remarks = new string('a', MeetingLimits.TextMaxLength);
            input.ActionItems = [.. Enumerable.Range(1, MeetingLimits.ActionItemsMax).Select(index => new MeetingActionItemDTO { Item = new string('a', MeetingLimits.ActionItemMaxLength), ResponsibleMinistryMemberId = index, Deadline = new DateTime(2026, 12, 1) })];

            Assert.Empty(Messages(input));
        }

        /// <summary>A meeting without a venue, texts or action items is valid.</summary>
        [Fact]
        public void Meeting_OptionalColumnsEmpty_IsValid()
        {
            var input = Meeting();
            input.Venue = null;
            input.Agenda = null;
            input.Proceedings = null;
            input.Remarks = null;
            input.ActionItems = [];

            Assert.Empty(Messages(input));
        }

        /// <summary>A meeting without a name gives the name required message.</summary>
        /// <param name="name">The name.</param>
        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void Meeting_NoName_GivesTheNameRequiredMessage(string? name)
        {
            var input = Meeting();
            input.Name = name!;

            Assert.Equal([ParishMessages.MeetingNameRequired], Messages(input));
        }

        /// <summary>A name longer than its column gives the too long message.</summary>
        [Fact]
        public void Meeting_NameTooLong_GivesTheNameTooLongMessage()
        {
            var input = Meeting();
            input.Name = new string('a', MeetingLimits.NameMaxLength + 1);

            Assert.Equal([ParishMessages.MeetingNameTooLong], Messages(input));
        }

        /// <summary>A venue longer than its column gives the venue message.</summary>
        [Fact]
        public void Meeting_VenueTooLong_GivesTheVenueMessage()
        {
            var input = Meeting();
            input.Venue = new string('a', MeetingLimits.VenueMaxLength + 1);

            Assert.Equal([ParishMessages.MeetingVenueTooLong], Messages(input));
        }

        /// <summary>No attendees gives the attendees required message.</summary>
        [Fact]
        public void Meeting_NoAttendees_GivesTheAttendeesRequiredMessage()
        {
            var input = Meeting();
            input.Attendees = null;

            Assert.Equal([ParishMessages.MeetingAttendeesRequired], Messages(input));
        }

        /// <summary>Attendees outside 0 to 9999 give the attendees message.</summary>
        /// <param name="count">The count.</param>
        [Theory]
        [MemberData(nameof(BadAttendees))]
        public void Meeting_AttendeesOutOfRange_GiveTheAttendeesMessage(short count)
        {
            var input = Meeting();
            input.Attendees = count;

            Assert.Equal([ParishMessages.MeetingAttendeesInvalid], Messages(input));
        }

        /// <summary>Attendees at the bounds are valid.</summary>
        /// <param name="count">The count.</param>
        [Theory]
        [MemberData(nameof(GoodAttendees))]
        public void Meeting_AttendeesAtTheBounds_AreValid(short count)
        {
            var input = Meeting();
            input.Attendees = count;

            Assert.Empty(Messages(input));
        }

        /// <summary>No start gives the start required message.</summary>
        [Fact]
        public void Meeting_NoStart_GivesTheStartRequiredMessage()
        {
            var input = Meeting();
            input.StartsAt = null;

            Assert.Equal([ParishMessages.MeetingStartRequired], Messages(input));
        }

        /// <summary>No end gives the end required message.</summary>
        [Fact]
        public void Meeting_NoEnd_GivesTheEndRequiredMessage()
        {
            var input = Meeting();
            input.EndsAt = null;

            Assert.Equal([ParishMessages.MeetingEndRequired], Messages(input));
        }

        /// <summary>Neither a start nor an end is refused with the start required message.</summary>
        [Fact]
        public void Meeting_NoStartAndNoEnd_IsRefusedWithTheStartRequiredMessage()
        {
            var input = Meeting();
            input.StartsAt = null;
            input.EndsAt = null;

            Assert.Contains(ParishMessages.MeetingStartRequired, Messages(input));
        }

        /// <summary>An end before the start gives the end before start message.</summary>
        [Fact]
        public void Meeting_EndBeforeStart_GivesTheEndBeforeStartMessage()
        {
            var input = Meeting();
            input.EndsAt = input.StartsAt!.Value.AddMinutes(-1);

            Assert.Equal([ParishMessages.MeetingEndBeforeStart], Messages(input));
        }

        /// <summary>Each text over its bound gives its message.</summary>
        [Fact]
        public void Meeting_TooLongTexts_GiveTheirMessages()
        {
            var input = Meeting();
            input.Agenda = new string('a', MeetingLimits.TextMaxLength + 1);
            input.Proceedings = new string('a', MeetingLimits.TextMaxLength + 1);
            input.Remarks = new string('a', MeetingLimits.TextMaxLength + 1);

            Assert.Equal([ParishMessages.MeetingAgendaTooLong, ParishMessages.MeetingProceedingsTooLong, ParishMessages.MeetingRemarksTooLong], Messages(input));
        }

        /// <summary>More than fifty action items give the too many message.</summary>
        [Fact]
        public void Meeting_TooManyActionItems_GivesTheTooManyMessage()
        {
            var input = Meeting();
            input.ActionItems = [.. Enumerable.Range(0, MeetingLimits.ActionItemsMax + 1).Select(_ => Item())];

            Assert.Equal([ParishMessages.MeetingActionItemsTooMany], Messages(input));
        }

        /// <summary>A null list of action items gives the action items required message (not the "at most 50" one).</summary>
        [Fact]
        public void Meeting_NullActionItems_GivesTheActionItemsMessage()
        {
            var input = Meeting();
            input.ActionItems = null!;

            Assert.Equal([ParishMessages.MeetingActionItemsRequired], Messages(input));
        }

        /// <summary>An action item without its text gives the action item required message.</summary>
        /// <param name="item">The text.</param>
        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void Meeting_ActionItemEmpty_GivesTheActionItemRequiredMessage(string? item)
        {
            var input = Meeting();
            input.ActionItems[0].Item = item!;

            Assert.Equal([ParishMessages.MeetingActionItemRequired], Messages(input));
        }

        /// <summary>An action item longer than its column gives the too long message.</summary>
        [Fact]
        public void Meeting_ActionItemTooLong_GivesTheActionItemTooLongMessage()
        {
            var input = Meeting();
            input.ActionItems[0].Item = new string('a', MeetingLimits.ActionItemMaxLength + 1);

            Assert.Equal([ParishMessages.MeetingActionItemTooLong], Messages(input));
        }

        /// <summary>An action item without a responsible person gives the responsible message.</summary>
        /// <param name="responsible">The responsible member row.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Meeting_ActionItemWithoutResponsible_GivesTheResponsibleMessage(int responsible)
        {
            var input = Meeting();
            input.ActionItems[0].ResponsibleMinistryMemberId = responsible;

            Assert.Equal([ParishMessages.MeetingResponsibleRequired], Messages(input));
        }

        /// <summary>An action item without a deadline gives the deadline message.</summary>
        [Fact]
        public void Meeting_ActionItemWithoutDeadline_GivesTheDeadlineMessage()
        {
            var input = Meeting();
            input.ActionItems[0].Deadline = null;

            Assert.Equal([ParishMessages.MeetingDeadlineRequired], Messages(input));
        }

        /// <summary>An empty action item gives each of its messages.</summary>
        [Fact]
        public void Meeting_EmptyActionItem_GivesEveryActionItemMessage()
        {
            var input = Meeting();
            input.ActionItems = [new MeetingActionItemDTO()];

            Assert.Equal([ParishMessages.MeetingActionItemRequired, ParishMessages.MeetingResponsibleRequired, ParishMessages.MeetingDeadlineRequired], Messages(input));
        }

        /// <summary>A non-positive ministry gives the ministry message.</summary>
        /// <param name="ministryId">The ministry.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Meeting_ANonPositiveMinistry_GivesTheMinistryMessage(int ministryId)
        {
            var input = Meeting();
            input.MinistryId = ministryId;

            Assert.Equal([ParishMessages.MeetingMinistryInvalid], Messages(input));
        }

        /// <summary>A complete edit form is valid.</summary>
        [Fact]
        public void Update_Valid_IsValid()
        {
            Assert.Empty(Messages(Update()));
        }

        /// <summary>An update without an identifier gives the meeting message.</summary>
        [Fact]
        public void Update_NoId_GivesTheMeetingMessage()
        {
            var input = Update();
            input.Id = 0;

            Assert.Equal([ParishMessages.MeetingInvalid], Messages(input));
        }

        /// <summary>The shared rules run with the identifier rule.</summary>
        [Fact]
        public void Update_SharedRules_RunWithTheId()
        {
            var input = Update();
            input.Id = -1;
            input.Name = string.Empty;
            input.Attendees = -1;

            Assert.Equal([ParishMessages.MeetingNameRequired, ParishMessages.MeetingAttendeesInvalid, ParishMessages.MeetingInvalid], Messages(input));
        }

        /// <summary>A query of a ministry with the default paging is valid.</summary>
        [Fact]
        public void Query_AMinistryWithTheDefaults_IsValid()
        {
            Assert.Empty(Messages(new MeetingQueryDTO { MinistryId = 4 }));
            Assert.Empty(Messages(new MeetingQueryDTO { MinistryId = 4, Search = "Mon", SortBy = "name", PageNumber = 2, PageSize = 25 }));
        }

        /// <summary>A query without a ministry gives the ministry message.</summary>
        /// <param name="ministryId">The ministry.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void Query_ANonPositiveMinistry_GivesTheMinistryMessage(int ministryId)
        {
            Assert.Equal([ParishMessages.MeetingMinistryInvalid], Messages(new MeetingQueryDTO { MinistryId = ministryId }));
        }

        /// <summary>A page size above the maximum is refused with the shared message.</summary>
        [Fact]
        public void Query_PageSizeAboveTheMaximum_IsRefused()
        {
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new MeetingQueryDTO { MinistryId = 4, PageSize = Constant.Paging.MaxPageSize + 1 }));
        }

        /// <summary>A page number below the first is refused with the shared message.</summary>
        [Fact]
        public void Query_PageNumberZero_IsRefused()
        {
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new MeetingQueryDTO { MinistryId = 4, PageNumber = 0 }));
        }

        /// <summary>A sort column with other characters is refused with the shared message.</summary>
        [Fact]
        public void Query_SortByWithOtherCharacters_IsRefused()
        {
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new MeetingQueryDTO { MinistryId = 4, SortBy = "name;drop" }));
        }

        /// <summary>A PDF by its signature and its extension is valid.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [InlineData("minutes.pdf")]
        [InlineData("Minutes.PDF")]
        public void Attachment_PdfBySignatureAndExtension_IsValid(string name)
        {
            Assert.Empty(AttachmentMessages(File(_pdf, name)));
        }

        /// <summary>A PDF of exactly 3 MB with a name of 255 characters is valid.</summary>
        [Fact]
        public void Attachment_AtTheLimits_IsValid()
        {
            byte[] content = new byte[MeetingLimits.AttachmentMaxBytes];
            _pdf.CopyTo(content, 0);

            Assert.Empty(AttachmentMessages(File(content, new string('a', MeetingLimits.OriginalFileNameMaxLength - 4) + ".pdf")));
        }

        /// <summary>No file gives the file required message.</summary>
        [Fact]
        public void Attachment_Missing_FailsWithAttachmentRequired()
        {
            Assert.Equal([ParishMessages.MeetingAttachmentRequired], AttachmentMessages(null));
        }

        /// <summary>An empty file gives the file required message.</summary>
        [Fact]
        public void Attachment_Empty_FailsWithAttachmentRequired()
        {
            Assert.Equal([ParishMessages.MeetingAttachmentRequired], AttachmentMessages(File([], "minutes.pdf")));
        }

        /// <summary>A file over 3 MB gives the too large message.</summary>
        [Fact]
        public void Attachment_LargerThanThreeMegabytes_FailsWithAttachmentTooLarge()
        {
            byte[] content = new byte[MeetingLimits.AttachmentMaxBytes + 1];
            _pdf.CopyTo(content, 0);

            Assert.Equal([ParishMessages.MeetingAttachmentTooLarge], AttachmentMessages(File(content, "minutes.pdf")));
        }

        /// <summary>A file name longer than its column gives the name message.</summary>
        [Fact]
        public void Attachment_NameTooLong_FailsWithAttachmentNameTooLong()
        {
            Assert.Equal([ParishMessages.MeetingAttachmentNameTooLong], AttachmentMessages(File(_pdf, new string('a', MeetingLimits.OriginalFileNameMaxLength - 3) + ".pdf")));
        }

        /// <summary>PDF content with another extension gives the type message.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [InlineData("minutes.docx")]
        [InlineData("minutes.pdf.exe")]
        [InlineData("minutes")]
        public void Attachment_PdfContentWithAnotherExtension_FailsWithAttachmentInvalidType(string name)
        {
            Assert.Equal([ParishMessages.MeetingAttachmentInvalidType], AttachmentMessages(File(_pdf, name)));
        }

        /// <summary>Other content with a PDF extension gives the type message.</summary>
        [Fact]
        public void Attachment_OtherContentWithAPdfExtension_FailsWithAttachmentInvalidType()
        {
            Assert.Equal([ParishMessages.MeetingAttachmentInvalidType], AttachmentMessages(File([0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x06, 0x00], "minutes.pdf")));
        }

        /// <summary>Content shorter than the signature gives the type message.</summary>
        [Fact]
        public void Attachment_ContentShorterThanTheSignature_FailsWithAttachmentInvalidType()
        {
            Assert.Equal([ParishMessages.MeetingAttachmentInvalidType], AttachmentMessages(File([0x25, 0x50, 0x44], "minutes.pdf")));
        }

        /// <summary>An upload without a meeting gives the meeting message with the file message.</summary>
        [Fact]
        public void Attachment_NoMeeting_GivesTheMeetingMessage()
        {
            var errors = new MeetingAttachmentDTOValidator().Validate(new MeetingAttachmentDTO { MeetingId = 0, File = File(_pdf, "minutes.pdf") }).Errors.Select(error => error.ErrorMessage);
            var both = new MeetingAttachmentDTOValidator().Validate(new MeetingAttachmentDTO()).Errors.Select(error => error.ErrorMessage);

            Assert.Equal([ParishMessages.MeetingInvalid], errors);
            Assert.Equal([ParishMessages.MeetingInvalid, ParishMessages.MeetingAttachmentRequired], both);
        }
    }
}
