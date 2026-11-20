namespace CatholicConnect.Event.API.Tests.Validators.Badge
{
    /// <summary>
    /// Tests for the badge validators: the people query (event, role), the template form (title, text, colour, font size, alignment, optional image by type, first
    /// bytes, size and name) and the print request (event, template, 1 to 200 distinct keys of the form A or S and a number).
    /// </summary>
    public class BadgeValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A];

        private static BadgeTemplateDTO Template(IFormFile? image = null)
        {
            return new BadgeTemplateDTO { Title = "Gold", BodyText = "[NAME]\n[USERROLE]", TextColor = "#1A2B3C", FontSize = 24, Alignment = BadgeLimits.AlignmentCenter, Image = image };
        }

        private static string[] TemplateMessages(BadgeTemplateDTO input)
        {
            return [.. new BadgeTemplateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] PrintMessages(BadgePrintDTO input)
        {
            return [.. new BadgePrintDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void People_EventAndRole_IsValid()
        {
            Assert.True(new BadgePeopleQueryDTOValidator().Validate(new BadgePeopleQueryDTO { EventId = 5, Role = 2 }).IsValid);
            Assert.True(new BadgePeopleQueryDTOValidator().Validate(new BadgePeopleQueryDTO { EventId = 5 }).IsValid);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(3)]
        public void People_RoleOutOfRange_FailsWithRoleInvalid(int role)
        {
            var result = new BadgePeopleQueryDTOValidator().Validate(new BadgePeopleQueryDTO { EventId = 5, Role = role });

            Assert.Equal([EventMessages.BadgeRoleInvalid], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void People_NoEvent_FailsWithEventRequired()
        {
            var result = new BadgePeopleQueryDTOValidator().Validate(new BadgePeopleQueryDTO());

            Assert.Equal([EventMessages.EventIdRequired], result.Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Template_WithoutAndWithPngImage_IsValid()
        {
            Assert.Empty(TemplateMessages(Template()));
            Assert.Empty(TemplateMessages(Template(new FormFile(new MemoryStream(_png), 0, _png.Length, "image", "back.png"))));
        }

        [Fact]
        public void Template_MissingTitleAndText_FailsWithTheirMessages()
        {
            var missing = Template();
            missing.Title = null;
            missing.BodyText = null;

            Assert.Equal([EventMessages.BadgeTitleRequired, EventMessages.BadgeBodyRequired], TemplateMessages(missing));
        }

        [Fact]
        public void Template_BlankOrLongTitleAndText_FailsWithTheirMessages()
        {
            var blank = Template();
            blank.Title = "  ";
            blank.BodyText = string.Empty;
            var tooLong = Template();
            tooLong.Title = new string('t', 101);
            tooLong.BodyText = new string('b', 501);

            Assert.Equal([EventMessages.BadgeTitleRequired, EventMessages.BadgeBodyRequired], TemplateMessages(blank));
            Assert.Equal([EventMessages.BadgeTitleRequired, EventMessages.BadgeBodyRequired], TemplateMessages(tooLong));
        }

        [Theory]
        [InlineData("#12345")]
        [InlineData("123456")]
        [InlineData("#GGGGGG")]
        [InlineData("red")]
        [InlineData("#123456;background:url(x)")]
        public void Template_BadColor_FailsWithColorInvalid(string color)
        {
            var input = Template();
            input.TextColor = color;

            Assert.Equal([EventMessages.BadgeColorInvalid], TemplateMessages(input));
        }

        [Theory]
        [InlineData(11, 2, "Size")]
        [InlineData(49, 2, "Size")]
        [InlineData(24, 0, "Alignment")]
        [InlineData(24, 4, "Alignment")]
        public void Template_SizeOrAlignmentOutOfRange_FailsWithItsMessage(int fontSize, int alignment, string field)
        {
            var input = Template();
            input.FontSize = fontSize;
            input.Alignment = alignment;

            Assert.Equal([field == "Size" ? EventMessages.BadgeFontSizeInvalid : EventMessages.BadgeAlignmentInvalid], TemplateMessages(input));
        }

        [Fact]
        public void Template_ImageNotAnImageOrTooLargeOrLongName_FailsWithItsMessage()
        {
            Assert.Equal([EventMessages.BadgeImageInvalidType], TemplateMessages(Template(new FormFile(new MemoryStream("<svg/>"u8.ToArray()), 0, 6, "image", "back.png"))));
            Assert.Equal([EventMessages.BadgeImageInvalidType], TemplateMessages(Template(new FormFile(new MemoryStream(_png), 0, _png.Length, "image", "back.gif"))));
            Assert.Equal([EventMessages.BadgeImageTooLarge], TemplateMessages(Template(new FormFile(new MemoryStream(_png), 0, (1024 * 1024) + 1, "image", "back.png"))));
            Assert.Equal([EventMessages.EventImageNameTooLong], TemplateMessages(Template(new FormFile(new MemoryStream(_png), 0, _png.Length, "image", new string('n', 97) + ".png"))));
        }

        [Fact]
        public void Print_EventTemplateAndKeys_IsValid()
        {
            Assert.Empty(PrintMessages(new BadgePrintDTO { EventId = 5, TemplateId = 1, Keys = ["A41", "S3"] }));
            Assert.Empty(PrintMessages(new BadgePrintDTO { EventId = 5, TemplateId = 1, Keys = [.. Enumerable.Range(1, 200).Select(index => $"A{index}")] }));
        }

        [Fact]
        public void Print_NoEventOrTemplate_FailsWithTheirMessages()
        {
            Assert.Equal([EventMessages.EventIdRequired, EventMessages.BadgeTemplateIdInvalid], PrintMessages(new BadgePrintDTO { Keys = ["A1"] }));
        }

        [Fact]
        public void Print_NoKeysOrOver200_FailsWithKeysInvalid()
        {
            Assert.Equal([EventMessages.BadgeKeysInvalid], PrintMessages(new BadgePrintDTO { EventId = 5, TemplateId = 1 }));
            Assert.Equal([EventMessages.BadgeKeysInvalid], PrintMessages(new BadgePrintDTO { EventId = 5, TemplateId = 1, Keys = [.. Enumerable.Range(1, 201).Select(index => $"A{index}")] }));
        }

        [Theory]
        [InlineData("a41")]
        [InlineData("X41")]
        [InlineData("A")]
        [InlineData("A-1")]
        [InlineData("A1234567890")]
        public void Print_BadKey_FailsWithKeyInvalid(string key)
        {
            Assert.Equal([EventMessages.BadgeKeyInvalid], PrintMessages(new BadgePrintDTO { EventId = 5, TemplateId = 1, Keys = ["A1", key] }));
        }

        [Fact]
        public void Print_KeyTwice_FailsWithKeyDuplicate()
        {
            Assert.Equal([EventMessages.BadgeKeyDuplicate], PrintMessages(new BadgePrintDTO { EventId = 5, TemplateId = 1, Keys = ["A1", "S2", "A1"] }));
        }
    }
}
