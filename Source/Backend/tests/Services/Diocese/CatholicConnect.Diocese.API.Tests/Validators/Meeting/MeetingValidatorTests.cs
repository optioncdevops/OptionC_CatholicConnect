namespace CatholicConnect.Diocese.API.Tests.Validators.Meeting
{
    /// <summary>
    /// Tests for the meeting validators: the name, venue, attendees, start and end (given, not in the future, the end after the start), the three texts, the action items, the
    /// ministry of an add, the identifier of an update, the list and form-lists queries, the attachment key and the PDF upload (extension AND signature, at most 3 MB, a name that fits).
    /// </summary>
    public class MeetingValidatorTests
    {
        private static MeetingDTO Valid()
        {
            return new MeetingDTO { OwnerId = 4, Name = "Board", Venue = "Hall", Attendees = 12, StartsAt = new DateTime(2024, 6, 1, 10, 0, 0), EndsAt = new DateTime(2024, 6, 1, 12, 0, 0), Agenda = "A", Proceedings = "P", Remarks = "R" };
        }

        private static string[] Messages(MeetingDTO input)
        {
            return [.. new MeetingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile Pdf(int length, string name, bool signature = true)
        {
            byte[] content = new byte[length];
            if (signature && length >= 5)
            {
                "%PDF-"u8.CopyTo(content);
            }

            return new FormFile(new MemoryStream(content), 0, length, "file", name);
        }

        private static string[] FileMessages(IFormFile? file, int meetingId = 5)
        {
            return [.. new MeetingAttachmentDTOValidator().Validate(new MeetingAttachmentDTO { MeetingId = meetingId, File = file }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Valid_PassesWithoutErrors()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Name_EmptyFails_AtTheLimitPasses_OneOverFails()
        {
            var input = Valid();
            input.Name = "";
            Assert.Equal([DioceseMessages.MeetingNameRequired], Messages(input));

            input.Name = new string('n', MeetingLimits.NameMaxLength);
            Assert.Empty(Messages(input));

            input.Name = new string('n', MeetingLimits.NameMaxLength + 1);
            Assert.Equal([DioceseMessages.MeetingNameTooLong], Messages(input));
        }

        [Fact]
        public void Venue_OverTheLimit_Fails()
        {
            var input = Valid();
            input.Venue = new string('v', MeetingLimits.VenueMaxLength + 1);

            Assert.Equal([DioceseMessages.MeetingVenueTooLong], Messages(input));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(10000)]
        public void Attendees_OutOfRange_Fails(int attendees)
        {
            var input = Valid();
            input.Attendees = attendees;

            Assert.Equal([DioceseMessages.MeetingAttendeesInvalid], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(9999)]
        public void Attendees_AtTheEdges_Pass(int attendees)
        {
            var input = Valid();
            input.Attendees = attendees;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Start_NotGiven_Fails_AndInTheFutureFails()
        {
            var input = Valid();
            input.StartsAt = default;
            Assert.Contains(DioceseMessages.MeetingStartRequired, Messages(input));

            input.StartsAt = DateTime.UtcNow.AddDays(3);
            input.EndsAt = DateTime.UtcNow.AddDays(4);
            string[] messages = Messages(input);
            Assert.Contains(DioceseMessages.MeetingStartInFuture, messages);
            Assert.Contains(DioceseMessages.MeetingEndInFuture, messages);
        }

        [Fact]
        public void End_NotGiven_Fails()
        {
            var input = Valid();
            input.EndsAt = default;

            Assert.Equal([DioceseMessages.MeetingEndRequired], Messages(input));
        }

        [Fact]
        public void End_NotAfterTheStart_Fails()
        {
            var input = Valid();
            input.EndsAt = input.StartsAt;
            Assert.Equal([DioceseMessages.MeetingEndNotAfterStart], Messages(input));

            input.EndsAt = input.StartsAt.AddMinutes(-1);
            Assert.Equal([DioceseMessages.MeetingEndNotAfterStart], Messages(input));
        }

        [Fact]
        public void Texts_OverTheLimit_Fail_AtTheLimit_Pass()
        {
            var input = Valid();
            input.Agenda = new string('a', MeetingLimits.TextMaxLength);
            input.Proceedings = new string('p', MeetingLimits.TextMaxLength);
            input.Remarks = new string('r', MeetingLimits.TextMaxLength);
            Assert.Empty(Messages(input));

            input.Agenda += "x";
            input.Proceedings += "x";
            input.Remarks += "x";
            Assert.Equal(3, Messages(input).Count(message => message == DioceseMessages.MeetingTextTooLong));
        }

        [Fact]
        public void ActionItems_NullIsAllowed_TheItemsAreKept()
        {
            var input = Valid();
            input.ActionItems = null;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void ActionItems_EmptyListIsAllowed()
        {
            var input = Valid();
            input.ActionItems = [];

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void ActionItems_AValidItem_Passes()
        {
            var input = Valid();
            input.ActionItems = [new MeetingActionItemDTO { Item = "Buy chairs", ResponsibleUserId = 3, Deadline = new DateTime(2024, 7, 1) }];

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void ActionItems_EmptyText_NoPersonNoDeadline_EachFails()
        {
            var input = Valid();
            input.ActionItems = [new MeetingActionItemDTO { Item = "", ResponsibleUserId = 3, Deadline = new DateTime(2024, 7, 1) }];
            Assert.Contains(DioceseMessages.MeetingActionItemRequired, Messages(input));

            input.ActionItems = [new MeetingActionItemDTO { Item = "x", ResponsibleUserId = 0, Deadline = new DateTime(2024, 7, 1) }];
            Assert.Contains(DioceseMessages.MeetingResponsibleRequired, Messages(input));

            input.ActionItems = [new MeetingActionItemDTO { Item = "x", ResponsibleUserId = 3 }];
            Assert.Contains(DioceseMessages.MeetingDeadlineRequired, Messages(input));
        }

        [Fact]
        public void ActionItems_TextTooLong_Fails()
        {
            var input = Valid();
            input.ActionItems = [new MeetingActionItemDTO { Item = new string('i', MeetingLimits.ItemMaxLength + 1), ResponsibleUserId = 3, Deadline = new DateTime(2024, 7, 1) }];

            Assert.Contains(DioceseMessages.MeetingActionItemTooLong, Messages(input));
        }

        [Fact]
        public void ActionItems_MoreThanTheLimit_Fails()
        {
            var input = Valid();
            input.ActionItems = [.. Enumerable.Range(1, MeetingLimits.MaxActionItems + 1).Select(n => new MeetingActionItemDTO { Item = $"Item {n}", ResponsibleUserId = 3, Deadline = new DateTime(2024, 7, 1) })];

            Assert.Contains(DioceseMessages.MeetingActionItemsTooMany, Messages(input));
        }

        [Fact]
        public void Add_WithoutAMinistry_Fails()
        {
            var input = Valid();
            input.OwnerId = 0;

            Assert.Equal([DioceseMessages.MeetingOwnerRequired], Messages(input));
        }

        [Fact]
        public void Update_NeedsAnId_AndTakesNoMinistry()
        {
            var valid = new MeetingUpdateDTO { Id = 3, Name = "Board", StartsAt = new DateTime(2024, 6, 1, 10, 0, 0), EndsAt = new DateTime(2024, 6, 1, 12, 0, 0) };
            var noId = new MeetingUpdateDTO { Name = "Board", StartsAt = new DateTime(2024, 6, 1, 10, 0, 0), EndsAt = new DateTime(2024, 6, 1, 12, 0, 0) };

            Assert.True(new MeetingUpdateDTOValidator().Validate(valid).IsValid);
            Assert.Equal([DioceseMessages.MeetingIdRequired], new MeetingUpdateDTOValidator().Validate(noId).Errors.Select(error => error.ErrorMessage));
            Assert.DoesNotContain(typeof(MeetingUpdateDTO).GetProperties(), property => property.Name == "OwnerId");
        }

        [Fact]
        public void Query_NeedsTheMinistryAndTheSharedPagingRules()
        {
            Assert.True(new MeetingQueryDTOValidator().Validate(new MeetingQueryDTO { OwnerId = 1, PageNumber = 1, PageSize = 10 }).IsValid);
            Assert.False(new MeetingQueryDTOValidator().Validate(new MeetingQueryDTO { OwnerId = 0, PageNumber = 1, PageSize = 10 }).IsValid);
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(50, true)]
        [InlineData(0, false)]
        [InlineData(51, false)]
        public void PersonQuery_RowCountBetweenOneAndFifty(int rows, bool valid)
        {
            Assert.Equal(valid, new MeetingPersonQueryDTOValidator().Validate(new MeetingPersonQueryDTO { OwnerId = 1, PageSize = rows }).IsValid);
        }

        [Fact]
        public void AttachmentKey_BothIdsAreNeeded()
        {
            Assert.True(new MeetingAttachmentKeyDTOValidator().Validate(new MeetingAttachmentKeyDTO { MeetingId = 1, AttachmentId = 2 }).IsValid);
            Assert.Equal([DioceseMessages.MeetingIdRequired], new MeetingAttachmentKeyDTOValidator().Validate(new MeetingAttachmentKeyDTO { AttachmentId = 2 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DioceseMessages.MeetingAttachmentIdRequired], new MeetingAttachmentKeyDTOValidator().Validate(new MeetingAttachmentKeyDTO { MeetingId = 1 }).Errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData("minutes.pdf")]
        [InlineData("Minutes.PDF")]
        public void File_APdfWithinTheLimits_IsValid(string name)
        {
            Assert.Empty(FileMessages(Pdf(1024, name)));
        }

        [Fact]
        public void File_AtExactlyTheLimit_IsValid_OneByteMoreFails()
        {
            Assert.Empty(FileMessages(Pdf(MeetingLimits.AttachmentMaxBytes, "minutes.pdf")));
            Assert.Equal([DioceseMessages.MeetingFileTooLarge], FileMessages(Pdf(MeetingLimits.AttachmentMaxBytes + 1, "minutes.pdf")));
        }

        [Fact]
        public void File_MissingOrEmpty_FailsWithFileRequired()
        {
            Assert.Equal([DioceseMessages.MeetingFileRequired], FileMessages(null));
            Assert.Equal([DioceseMessages.MeetingFileRequired], FileMessages(Pdf(0, "minutes.pdf")));
        }

        [Theory]
        [InlineData("minutes.txt")]
        [InlineData("minutes.pdf.exe")]
        [InlineData("minutes")]
        [InlineData("minutes.docx")]
        public void File_NotNamedPdf_Fails(string name)
        {
            Assert.Equal([DioceseMessages.MeetingFileNotPdf], FileMessages(Pdf(1024, name)));
        }

        [Fact]
        public void File_NamedPdfButNotAPdf_FailsOnItsFirstBytes()
        {
            Assert.Equal([DioceseMessages.MeetingFileNotPdf], FileMessages(Pdf(1024, "minutes.pdf", signature: false)));
        }

        [Fact]
        public void File_NameLongerThanTheColumn_Fails()
        {
            string name = new string('a', MeetingLimits.FileNameMaxLength) + ".pdf";

            Assert.Equal([DioceseMessages.MeetingFileNameTooLong], FileMessages(Pdf(1024, name)));
        }

        [Fact]
        public void File_WithoutAMeeting_Fails()
        {
            Assert.Equal([DioceseMessages.MeetingIdRequired], FileMessages(Pdf(1024, "minutes.pdf"), meetingId: 0));
        }

        /// <summary>
        /// Every plain-text field of a meeting refuses an HTML tag with its own message.
        /// </summary>
        [Fact]
        public void PlainTextFields_WithHtmlTag_EachFailsWithTheHtmlMessage()
        {
            var input = Valid();
            input.Name = "<b>x</b>";
            input.Venue = "<b>x</b>";
            input.Agenda = "<b>x</b>";
            input.Proceedings = "<b>x</b>";
            input.Remarks = "<b>x</b>";

            Assert.Equal(["Name Must Not Contain HTML Tags.", "Venue Must Not Contain HTML Tags.", "Agenda Must Not Contain HTML Tags.", "Proceedings Must Not Contain HTML Tags.", "Remarks Must Not Contain HTML Tags."], Messages(input));
        }

        /// <summary>
        /// Plain text with punctuation passes the HTML check.
        /// </summary>
        [Fact]
        public void PlainTextFields_WithPunctuation_Pass()
        {
            var input = Valid();
            input.Name = "Faith & Light, St. Mary's";
            input.Venue = "Hall B";
            input.Agenda = "Under 5 < 6 people";

            Assert.Empty(Messages(input));
        }

        /// <summary>
        /// The text of an action item refuses an HTML tag and plain text passes.
        /// </summary>
        [Fact]
        public void ActionItem_WithHtmlTag_FailsAndPlainTextPasses()
        {
            var item = new MeetingActionItemDTO { Item = "<b>x</b>", ResponsibleUserId = 3, Deadline = new DateTime(2024, 7, 1) };
            string[] messages = [.. new MeetingActionItemDTOValidator().Validate(item).Errors.Select(error => error.ErrorMessage)];
            Assert.Equal(["Item Must Not Contain HTML Tags."], messages);

            item.Item = "Send the minutes, St. Mary's";
            Assert.True(new MeetingActionItemDTOValidator().Validate(item).IsValid);
        }
    }
}
