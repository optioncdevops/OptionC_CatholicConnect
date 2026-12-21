namespace CatholicConnect.DPCommon.Application.Tests.Validators.Newsletter
{
    /// <summary>
    /// Tests for the Newsletter validators (<see cref="NewsletterDTOValidator"/>, <see cref="NewsletterUpdateDTOValidator"/>, <see cref="NewsletterCurrentDTOValidator"/>,
    /// <see cref="NewsletterCoverUploadDTOValidator"/>, <see cref="NewsletterIssueFileUploadDTOValidator"/>): a valid form passes; each rule refuses its value with the message of
    /// its own field (the texts of the frontend validator, word for word); the external link is checked only for an External Link newsletter; the parishes are required without
    /// All Parishes for a Diocese portal user only; the uploads are checked on the bytes and the size (a cover PNG or JPEG of 5 MB, an issue file PDF, PNG or JPEG of 10 MB).
    /// </summary>
    public class NewsletterValidatorTests
    {
        private static readonly UserContextData _diocese = new() { UserId = 5, DioceseId = 1, ParishId = 0, RoleId = 1 };

        private static readonly UserContextData _parish = new() { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = 1 };

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];

        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private static readonly Dictionary<string, Action<NewsletterDTO>> _changes = new()
        {
            ["publication"] = input => input.PublicationId = 0,
            ["title"] = input => input.Title = " ",
            ["titleLong"] = input => input.Title = new string('x', 201),
            ["period"] = input => input.IssuePeriod = new string('x', 101),
            ["issueDate"] = input => input.IssueDate = "01/06/2026",
            ["issueDateEmpty"] = input => input.IssueDate = string.Empty,
            ["shortDescription"] = input => input.ShortDescription = new string('x', 501),
            ["sourceType"] = input => input.SourceType = 3,
            ["urlMissing"] = input => input.ExternalUrl = " ",
            ["urlScheme"] = input => input.ExternalUrl = "javascript:alert(1)",
            ["urlLong"] = input => input.ExternalUrl = "https://x.example/" + new string('a', 500),
            ["status"] = input => input.Status = 4,
            ["publishAt"] = input => input.PublishAt = null,
            ["expiresAt"] = input => input.ExpiresAt = input.PublishAt!.Value.AddMinutes(-1),
            ["roles"] = input => input.RoleIds = [7, 7],
            ["parishes"] = input => input.ParishIds = []
        };

        private static NewsletterDTO Valid()
        {
            var now = DateTimeOffset.UtcNow;
            return new NewsletterDTO
            {
                PublicationId = 1,
                Title = "Summer Magazine",
                IssuePeriod = "Summer/Fall 2026",
                IssueDate = "2026-06-01",
                ShortDescription = "The summer issue.",
                SourceType = 2,
                ExternalUrl = "https://issuu.example/summer",
                IsCurrent = true,
                Status = 2,
                PublishAt = now,
                ExpiresAt = now.AddDays(90),
                IsFeatured = true,
                AllParishes = false,
                ParishIds = [3, 4],
                RoleIds = [7]
            };
        }

        private static List<string> Errors(NewsletterDTO input, UserContextData? user = null)
        {
            return [.. new NewsletterDTOValidator(user ?? _diocese).Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static NewsletterDTO With(Action<NewsletterDTO> change)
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
        public void Form_Valid_Passes()
        {
            Assert.Empty(Errors(Valid()));
        }

        [Fact]
        public void Form_FileNewsletterWithoutLinkAndOptionalFieldsEmpty_Passes()
        {
            Assert.Empty(Errors(With(input =>
            {
                input.SourceType = 1;
                input.ExternalUrl = "not a link";
                input.IssuePeriod = null;
                input.ShortDescription = null;
                input.ExpiresAt = null;
                input.RoleIds = [];
            })));
        }

        public static TheoryData<string, string> FieldErrors { get; } = new()
        {
            { "publication", "Publication Is Required." },
            { "title", "Title Is Required." },
            { "titleLong", "Title Must Be 200 Characters Or Fewer." },
            { "period", "Issue Period Must Be 100 Characters Or Fewer." },
            { "issueDate", "Issue Date Is Required And Must Be A Valid Date." },
            { "issueDateEmpty", "Issue Date Is Required And Must Be A Valid Date." },
            { "shortDescription", "Short Description Must Be 500 Characters Or Fewer." },
            { "sourceType", "Source Type Is Not Valid." },
            { "urlMissing", "External Link Is Required For An External Link Newsletter." },
            { "urlScheme", "External Link Must Be A Valid Http Or Https Link Of At Most 500 Characters." },
            { "urlLong", "External Link Must Be A Valid Http Or Https Link Of At Most 500 Characters." },
            { "status", "Status Is Not Valid." },
            { "publishAt", "Publish At Is Required." },
            { "expiresAt", "Expires At Must Be After Publish At." },
            { "roles", "Each Role Must Be A Valid Selection Chosen Once." },
            { "parishes", "Select All Parishes Or At Least One Parish." }
        };

        [Theory]
        [MemberData(nameof(FieldErrors))]
        public void Form_OneWrongValue_IsRefusedWithTheMessageOfItsField(string field, string message)
        {
            Assert.Equal([message], Errors(With(_changes[field])));
        }

        [Fact]
        public void Form_ParishPortalWithoutParishesOrDioceseAllParishes_Passes()
        {
            Assert.Empty(Errors(With(input => input.ParishIds = []), _parish));
            Assert.Empty(Errors(With(input =>
            {
                input.ParishIds = [];
                input.AllParishes = true;
            })));
        }

        [Fact]
        public void Update_NoIdentifier_IsRefusedWithTheNewsletterMessage()
        {
            var input = new NewsletterUpdateDTO { Id = 0, PublicationId = 1, Title = "T", IssueDate = "2026-06-01", SourceType = 1, Status = 1, PublishAt = DateTimeOffset.UtcNow, AllParishes = true };

            Assert.Equal(["The Selected Newsletter Is Not Valid."], new NewsletterUpdateDTOValidator(_diocese).Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Current_IdentifierRequired()
        {
            Assert.True(new NewsletterCurrentDTOValidator().Validate(new NewsletterCurrentDTO { Id = 3, IsCurrent = true }).IsValid);
            Assert.Equal([DPCommonMessages.NewsletterInvalid], new NewsletterCurrentDTOValidator().Validate(new NewsletterCurrentDTO { Id = 0 }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public async Task Cover_PngOrJpegOfAtMost5Mb_PassesOtherwiseRefused()
        {
            var validator = new NewsletterCoverUploadDTOValidator();

            Assert.True((await validator.ValidateAsync(new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_png, "c.png") })).IsValid);
            Assert.True((await validator.ValidateAsync(new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_jpeg, "c.jpg") })).IsValid);
            Assert.Equal(["Cover Must Be A PNG Or JPEG Image."], (await validator.ValidateAsync(new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_pdf, "c.png") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal(["Cover Must Be 5 MB Or Smaller."], (await validator.ValidateAsync(new NewsletterCoverUploadDTO { NewsletterId = 4, File = File(_png, "c.png", NewsLimits.MaxImageBytes + 1L) })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsFileRequired], (await validator.ValidateAsync(new NewsletterCoverUploadDTO { NewsletterId = 4 })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsletterInvalid], (await validator.ValidateAsync(new NewsletterCoverUploadDTO { NewsletterId = 0, File = File(_png, "c.png") })).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public async Task IssueFile_PdfPngOrJpegOfAtMost10Mb_PassesOtherwiseRefused()
        {
            var validator = new NewsletterIssueFileUploadDTOValidator();

            Assert.True((await validator.ValidateAsync(new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_pdf, "f.pdf") })).IsValid);
            Assert.True((await validator.ValidateAsync(new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_jpeg, "f.jpg", NewsletterLimits.MaxIssueFileBytes) })).IsValid);
            Assert.Equal(["Newsletter File Must Be A PDF, PNG Or JPEG File."], (await validator.ValidateAsync(new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File([1, 2, 3, 4], "f.pdf") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal(["Newsletter File Must Be 10 MB Or Smaller."], (await validator.ValidateAsync(new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_pdf, "f.pdf", NewsletterLimits.MaxIssueFileBytes + 1L) })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsFileNameTooLong], (await validator.ValidateAsync(new NewsletterIssueFileUploadDTO { NewsletterId = 4, File = File(_pdf, new string('a', 252) + ".pdf") })).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([DPCommonMessages.NewsFileRequired], (await validator.ValidateAsync(new NewsletterIssueFileUploadDTO { NewsletterId = 4 })).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Form_IssueDateInYear9999_IsRefused()
        {
            var input = Valid();
            input.IssueDate = "9999-06-01";

            Assert.Equal([DPCommonMessages.NewsletterIssueDateInvalid], Errors(input));
        }
    }
}
