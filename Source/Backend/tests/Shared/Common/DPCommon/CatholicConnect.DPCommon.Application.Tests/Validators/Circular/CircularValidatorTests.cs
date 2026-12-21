namespace CatholicConnect.DPCommon.Application.Tests.Validators.Circular
{
    /// <summary>
    /// Tests for the Circulars validators (<see cref="CircularDTOValidator"/>, <see cref="CircularUpdateDTOValidator"/>, <see cref="CircularIdDTOValidator"/>,
    /// <see cref="CircularStatusDTOValidator"/>, <see cref="CircularFileUploadDTOValidator"/>, <see cref="CircularAttachmentUploadDTOValidator"/>): a valid form passes; each rule
    /// refuses its value with the message of its own field (the texts of the frontend validator, word for word, the content with its own "Content" text); the dates are
    /// compared with the issue date; the acknowledgment due date and the parishes are checked for a Diocese portal user only; the uploads are checked on the bytes and the size
    /// (a circular file PDF of 10 MB, an attachment PDF, PNG or JPEG of 10 MB).
    /// </summary>
    public class CircularValidatorTests
    {
        private static readonly UserContextData _diocese = new() { UserId = 5, DioceseId = 1, ParishId = 0, RoleId = 1 };

        private static readonly UserContextData _parish = new() { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = 1 };

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private static CircularDTO Valid()
        {
            var now = DateTimeOffset.UtcNow;
            return new CircularDTO
            {
                CircularNumber = "2026/001",
                Title = "Lenten Regulations",
                IssueDate = "2026-02-01",
                IssuedById = 1,
                CategoryId = 2,
                LanguageId = 1,
                ShortDescription = "The Lenten regulations.",
                Content = "<p>Body</p>",
                EffectiveDate = "2026-02-01",
                ReadOutInstruction = "Read at all Masses on 6 December 2026",
                IsAcknowledgmentRequired = true,
                AcknowledgmentDueDate = "2026-02-01",
                SupersedesId = 3,
                Status = 2,
                PublishAt = now,
                ExpiresAt = now.AddDays(90),
                AllParishes = false,
                ParishIds = [3, 4],
                RoleIds = [7]
            };
        }

        private static List<string> Errors(CircularDTO input, UserContextData? user = null)
        {
            return [.. new CircularDTOValidator(user ?? _diocese).Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static CircularDTO With(Action<CircularDTO> change)
        {
            var input = Valid();
            change(input);
            return input;
        }

        private static FormFile File(byte[] content, string name, long? length = null)
        {
            return new FormFile(new MemoryStream(content), 0, length ?? content.Length, "file", name);
        }

        [Fact]
        public void Form_Valid_PassesForBothPortalsAndAnEmptyNumberIsAllowed()
        {
            Assert.Empty(Errors(Valid()));
            Assert.Empty(Errors(With(input => input.CircularNumber = null)));
            var optional = Valid();
            optional.EffectiveDate = null;
            optional.LanguageId = null;
            optional.SupersedesId = null;
            optional.Content = null;
            Assert.Empty(Errors(optional));
            var parish = Valid();
            parish.ParishIds = [];
            parish.AcknowledgmentDueDate = null;
            Assert.Empty(Errors(parish, _parish));
        }

        [Theory]
        [InlineData("number", "Circular Number Must Be 50 Characters Or Fewer.")]
        [InlineData("title", "Title Is Required.")]
        [InlineData("titleLong", "Title Must Be 200 Characters Or Fewer.")]
        [InlineData("issueDate", "Issue Date Is Required And Must Be A Valid Date.")]
        [InlineData("issuedBy", "Issued By Is Required.")]
        [InlineData("category", "Category Is Required.")]
        [InlineData("language", "The Selected Language Is Not Valid.")]
        [InlineData("shortDescription", "Short Description Is Required.")]
        [InlineData("shortDescriptionLong", "Short Description Must Be 500 Characters Or Fewer.")]
        [InlineData("content", "Content Must Be 100,000 Characters Or Fewer.")]
        [InlineData("effectiveDate", "Effective Date Must Be A Valid Date.")]
        [InlineData("effectiveBefore", "Effective Date Must Be On Or After Issue Date.")]
        [InlineData("readOut", "Read-Out Instruction Must Be 300 Characters Or Fewer.")]
        [InlineData("dueMissing", "Acknowledgment Due Date Is Required When Acknowledgment Is Required.")]
        [InlineData("dueInvalid", "Acknowledgment Due Date Must Be A Valid Date.")]
        [InlineData("dueBefore", "Acknowledgment Due Date Must Be On Or After Issue Date.")]
        [InlineData("supersedes", "The Selected Circular Cannot Be Superseded By This Circular.")]
        [InlineData("status", "Status Is Not Valid.")]
        [InlineData("publishAt", "Publish At Is Required.")]
        [InlineData("expiresAt", "Expires At Must Be After Publish At.")]
        [InlineData("roles", "Each Role Must Be A Valid Selection Chosen Once.")]
        [InlineData("parishes", "Select All Parishes Or At Least One Parish.")]
        public void Form_OneBadValue_IsRefusedWithItsOwnMessage(string field, string message)
        {
            var changes = new Dictionary<string, Action<CircularDTO>>
            {
                ["number"] = input => input.CircularNumber = new string('x', 51),
                ["title"] = input => input.Title = " ",
                ["titleLong"] = input => input.Title = new string('x', 201),
                ["issueDate"] = input => input.IssueDate = "01/02/2026",
                ["issuedBy"] = input => input.IssuedById = 0,
                ["category"] = input => input.CategoryId = 0,
                ["language"] = input => input.LanguageId = 0,
                ["shortDescription"] = input => input.ShortDescription = " ",
                ["shortDescriptionLong"] = input => input.ShortDescription = new string('x', 501),
                ["content"] = input => input.Content = new string('x', 100_001),
                ["effectiveDate"] = input => input.EffectiveDate = "2026-13-01",
                ["effectiveBefore"] = input => input.EffectiveDate = "2026-01-31",
                ["readOut"] = input => input.ReadOutInstruction = new string('x', 301),
                ["dueMissing"] = input => input.AcknowledgmentDueDate = null,
                ["dueInvalid"] = input => input.AcknowledgmentDueDate = "tomorrow",
                ["dueBefore"] = input => input.AcknowledgmentDueDate = "2026-01-31",
                ["supersedes"] = input => input.SupersedesId = 0,
                ["status"] = input => input.Status = 4,
                ["publishAt"] = input => input.PublishAt = null,
                ["expiresAt"] = input => input.ExpiresAt = input.PublishAt!.Value.AddMinutes(-1),
                ["roles"] = input => input.RoleIds = [7, 7],
                ["parishes"] = input => input.ParishIds = []
            };

            Assert.Equal([message], Errors(With(changes[field])));
        }

        [Fact]
        public void Form_AtTheLimits_IsValid()
        {
            var input = Valid();
            input.CircularNumber = new string('x', 50);
            input.ReadOutInstruction = new string('x', 300);
            input.Content = "<p>" + new string('x', 997) + string.Concat(Enumerable.Repeat("<br>", 24749)) + "</p>";
            Assert.Empty(Errors(input));
        }

        [Fact]
        public void Form_NoAcknowledgmentOrAParishUser_IgnoresTheDueDate()
        {
            var notRequired = Valid();
            notRequired.IsAcknowledgmentRequired = false;
            notRequired.AcknowledgmentDueDate = "junk";
            Assert.Empty(Errors(notRequired));
            Assert.Empty(Errors(With(input => input.AcknowledgmentDueDate = null), _parish));
        }

        [Fact]
        public void Update_IdMissing_IsRefusedAndTheFormRulesApply()
        {
            var valid = new CircularUpdateDTO { Id = 4, Title = "T", IssueDate = "2026-02-01", IssuedById = 1, CategoryId = 1, ShortDescription = "S", Status = 1, PublishAt = DateTimeOffset.UtcNow, AllParishes = true };

            Assert.True(new CircularUpdateDTOValidator(_diocese).Validate(valid).IsValid);
            valid.Id = 0;
            Assert.Equal(["The Selected Circular Is Not Valid."], new CircularUpdateDTOValidator(_diocese).Validate(valid).Errors.Select(error => error.ErrorMessage));
            valid.Id = 4;
            valid.Title = string.Empty;
            Assert.Equal([DPCommonMessages.NewsTitleRequired], new CircularUpdateDTOValidator(_diocese).Validate(valid).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Id_AndStatus_AreChecked()
        {
            Assert.True(new CircularIdDTOValidator().Validate(new CircularIdDTO { Id = 4 }).IsValid);
            Assert.Equal([DPCommonMessages.CircularInvalid], new CircularIdDTOValidator().Validate(new CircularIdDTO()).Errors.Select(error => error.ErrorMessage));
            Assert.True(new CircularStatusDTOValidator().Validate(new CircularStatusDTO { Id = 4, Status = 2 }).IsValid);
            Assert.True(new CircularStatusDTOValidator().Validate(new CircularStatusDTO { Id = 4, Status = 3 }).IsValid);
            Assert.Equal([DPCommonMessages.NewsStatusInvalid], new CircularStatusDTOValidator().Validate(new CircularStatusDTO { Id = 4, Status = 1 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.CircularInvalid], new CircularStatusDTOValidator().Validate(new CircularStatusDTO { Status = 3 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public async Task CircularFile_PdfPassesAndAnImageEmptyOrTooLargeFileIsRefused()
        {
            var validator = new CircularFileUploadDTOValidator();

            Assert.True((await validator.ValidateAsync(new CircularFileUploadDTO { CircularId = 4, File = File(_pdf, "Lent.pdf") })).IsValid);
            Assert.Equal(["Circular File Must Be A PDF File."], (await validator.ValidateAsync(new CircularFileUploadDTO { CircularId = 4, File = File(_png, "scan.pdf") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal(["Circular File Must Be 10 MB Or Smaller."], (await validator.ValidateAsync(new CircularFileUploadDTO { CircularId = 4, File = File(_pdf, "big.pdf", CircularLimits.MaxCircularFileBytes + 1L) })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsFileRequired], (await validator.ValidateAsync(new CircularFileUploadDTO { CircularId = 4 })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.CircularInvalid], (await validator.ValidateAsync(new CircularFileUploadDTO { File = File(_pdf, "a.pdf") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsFileNameTooLong], (await validator.ValidateAsync(new CircularFileUploadDTO { CircularId = 4, File = File(_pdf, new string('a', 252) + ".pdf") })).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public async Task Attachment_PdfPngPassAndAnUnknownOrTooLargeFileIsRefused()
        {
            var validator = new CircularAttachmentUploadDTOValidator();

            Assert.True((await validator.ValidateAsync(new CircularAttachmentUploadDTO { CircularId = 4, File = File(_pdf, "a.pdf") })).IsValid);
            Assert.True((await validator.ValidateAsync(new CircularAttachmentUploadDTO { CircularId = 4, File = File(_png, "a.png") })).IsValid);
            Assert.Equal(["Attachment Must Be A PDF, PNG Or JPEG File."], (await validator.ValidateAsync(new CircularAttachmentUploadDTO { CircularId = 4, File = File([0x50, 0x4B, 3, 4], "a.docx") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal(["Attachment Must Be 10 MB Or Smaller."], (await validator.ValidateAsync(new CircularAttachmentUploadDTO { CircularId = 4, File = File(_png, "big.png", CircularLimits.MaxAttachmentBytes + 1L) })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal(10 * 1024 * 1024, CircularLimits.MaxAttachmentBytes);
            Assert.Equal(10 * 1024 * 1024, CircularLimits.MaxCircularFileBytes);
        }

        [Fact]
        public void Constructors_NullUser_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new CircularDTOValidator(null!));
        }

        [Fact]
        public void Form_ContentTextOverTheLimit_IsRefused()
        {
            var input = Valid();
            input.Content = "<p>" + new string('c', NewsLimits.DescriptionTextMaxLength + 1) + "</p>";

            Assert.Equal([DPCommonMessages.CircularContentTextTooLong], Errors(input));
        }

        [Theory]
        [InlineData("2026/<b>")]
        [InlineData("2026 ✨")]
        [InlineData("A&B")]
        public void Form_CircularNumberWithOtherCharacters_IsRefused(string number)
        {
            var input = Valid();
            input.CircularNumber = number;

            Assert.Equal([DPCommonMessages.CircularNumberInvalid], Errors(input));
        }

        [Fact]
        public void Form_IssueDateInYear9999_IsRefused()
        {
            var input = Valid();
            input.IssueDate = "9999-02-01";

            Assert.Contains(DPCommonMessages.NewsletterIssueDateInvalid, Errors(input));
        }
    }
}
