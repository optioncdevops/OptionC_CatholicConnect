namespace CatholicConnect.DPCommon.Application.Tests.Validators.News
{
    /// <summary>
    /// Tests for the News validators (<see cref="NewsDTOValidator"/>, <see cref="NewsUpdateDTOValidator"/>, <see cref="NewsBannerUploadDTOValidator"/>,
    /// <see cref="NewsFileUploadDTOValidator"/>, <see cref="NewsConvertEventDTOValidator"/>): a valid form passes, and each rule refuses its value with its message; the parishes are required without All Parishes
    /// for a Diocese portal user only; the uploads are checked on the bytes, the size and the kind.
    /// </summary>
    public class NewsValidatorTests
    {
        private static readonly UserContextData _diocese = new() { UserId = 5, DioceseId = 1, ParishId = 0, RoleId = 1 };

        private static readonly UserContextData _parish = new() { UserId = 7, DioceseId = 1, ParishId = 12, RoleId = 1 };

        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];

        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        private static NewsDTO Valid()
        {
            var now = DateTimeOffset.UtcNow;
            return new NewsDTO
            {
                CategoryId = 1,
                NewsType = 2,
                Title = "Title",
                NewsDate = "2026-11-23",
                NewsTime = "09:30",
                Author = "Fr A",
                ShortDescription = "Short",
                Description = "<p>Body</p>",
                VideoUrl = "https://video.example/1",
                SourceUrl = "http://source.example",
                Status = 2,
                PublishAt = now,
                ExpiresAt = now.AddDays(1),
                IsFeatured = true,
                AllParishes = false,
                ParishIds = [3, 4],
                RoleIds = [7],
                Tags = ["Feast", "Youth"]
            };
        }

        private static List<string> Errors(NewsDTO input, UserContextData? user = null)
        {
            return [.. new NewsDTOValidator(user ?? _diocese).Validate(input).Errors.Select(error => error.ErrorMessage)];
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
        public void Form_NullUser_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new NewsDTOValidator(null!));
        }

        [Fact]
        public void Form_EachRule_RefusesWithItsMessage()
        {
            var cases = new List<(Action<NewsDTO> Change, string Message)>
            {
                (input => input.CategoryId = 0, DPCommonMessages.NewsCategoryRequired),
                (input => input.NewsType = 4, DPCommonMessages.NewsTypeInvalid),
                (input => input.Title = " ", DPCommonMessages.NewsTitleRequired),
                (input => input.Title = new string('t', NewsLimits.TitleMaxLength + 1), DPCommonMessages.NewsTitleTooLong),
                (input => input.NewsDate = "23/11/2026", DPCommonMessages.NewsDateInvalid),
                (input => input.NewsTime = "25:00", DPCommonMessages.NewsTimeInvalid),
                (input => input.Author = new string('a', NewsLimits.AuthorMaxLength + 1), DPCommonMessages.NewsAuthorTooLong),
                (input => input.ShortDescription = string.Empty, DPCommonMessages.NewsShortDescriptionRequired),
                (input => input.ShortDescription = new string('s', NewsLimits.ShortDescriptionMaxLength + 1), DPCommonMessages.NewsShortDescriptionTooLong),
                (input => input.Description = new string('d', NewsLimits.DescriptionMaxLength + 1), DPCommonMessages.NewsDescriptionTooLong),
                (input => input.VideoUrl = "javascript:alert(1)", DPCommonMessages.NewsVideoUrlInvalid),
                (input => input.SourceUrl = "ftp://x.example", DPCommonMessages.NewsSourceUrlInvalid),
                (input => input.SourceUrl = "https://x.example/" + new string('p', NewsLimits.UrlMaxLength), DPCommonMessages.NewsSourceUrlInvalid),
                (input => input.Status = 0, DPCommonMessages.NewsStatusInvalid),
                (input => input.PublishAt = null, DPCommonMessages.NewsPublishAtRequired),
                (input => input.ExpiresAt = input.PublishAt, DPCommonMessages.NewsExpiresAtBeforePublishAt),
                (input => input.Tags = [.. Enumerable.Range(1, NewsLimits.MaxTags + 1).Select(n => $"t{n}")], DPCommonMessages.NewsTooManyTags),
                (input => input.Tags = ["ok", " "], DPCommonMessages.NewsTagInvalid),
                (input => input.Tags = [new string('g', NewsLimits.TagMaxLength + 1)], DPCommonMessages.NewsTagInvalid),
                (input => input.Tags = ["Youth", "youth "], DPCommonMessages.NewsTagDuplicate),
                (input => input.RoleIds = [7, 7], DPCommonMessages.NewsRolesInvalid),
                (input => input.RoleIds = [0], DPCommonMessages.NewsRolesInvalid),
                (input => input.ParishIds = [3, 3], DPCommonMessages.NewsParishesInvalid),
                (input => input.ParishIds = [], DPCommonMessages.NewsParishesRequired)
            };

            foreach (var (change, message) in cases)
            {
                var input = Valid();
                change(input);
                Assert.Equal([message], Errors(input));
            }
        }

        [Fact]
        public void Form_AllParishesWithoutParishes_Passes()
        {
            var input = Valid();
            input.AllParishes = true;
            input.ParishIds = [];

            Assert.Empty(Errors(input));
        }

        [Fact]
        public void Form_ParishPortalWithoutParishes_Passes()
        {
            var input = Valid();
            input.NewsType = 3;
            input.ParishIds = [];

            Assert.Empty(Errors(input, _parish));
        }

        [Fact]
        public void Form_OptionalValuesEmpty_Passes()
        {
            var input = Valid();
            input.NewsTime = null;
            input.Author = null;
            input.VideoUrl = null;
            input.SourceUrl = string.Empty;
            input.ExpiresAt = null;
            input.Description = string.Empty;
            input.Tags = [];
            input.RoleIds = [];

            Assert.Empty(Errors(input));
        }

        [Fact]
        public void Form_NullDescription_PassesWithoutATooLongMessage()
        {
            var input = Valid();
            input.Description = null!;

            Assert.Empty(Errors(input));
        }

        [Fact]
        public void Update_IdentifierMissing_IsRefused()
        {
            var form = Valid();
            var input = new NewsUpdateDTO { Id = 0, CategoryId = form.CategoryId, NewsType = form.NewsType, Title = form.Title, NewsDate = form.NewsDate, ShortDescription = form.ShortDescription, Status = form.Status, PublishAt = form.PublishAt, AllParishes = true };

            var errors = new NewsUpdateDTOValidator(_diocese).Validate(input).Errors.Select(error => error.ErrorMessage).ToList();

            Assert.Equal([DPCommonMessages.NewsInvalid], errors);
            input.Id = 3;
            Assert.True(new NewsUpdateDTOValidator(_diocese).Validate(input).IsValid);
        }

        [Fact]
        public async Task Banner_Png_Passes()
        {
            Assert.True((await new NewsBannerUploadDTOValidator().ValidateAsync(new NewsBannerUploadDTO { NewsId = 1, File = File(_png, "b.png") })).IsValid);
        }

        [Fact]
        public async Task Banner_EachRule_RefusesWithItsMessage()
        {
            var validator = new NewsBannerUploadDTOValidator();

            Assert.Equal(DPCommonMessages.NewsInvalid, (await validator.ValidateAsync(new NewsBannerUploadDTO { NewsId = 0, File = File(_png, "b.png") })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsFileRequired, (await validator.ValidateAsync(new NewsBannerUploadDTO { NewsId = 1 })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsImageTooLarge, (await validator.ValidateAsync(new NewsBannerUploadDTO { NewsId = 1, File = File(_png, "b.png", NewsLimits.MaxImageBytes + 1L) })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsFileNameTooLong, (await validator.ValidateAsync(new NewsBannerUploadDTO { NewsId = 1, File = File(_png, new string('n', NewsLimits.OriginalNameMaxLength) + ".png") })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsImageInvalidType, (await validator.ValidateAsync(new NewsBannerUploadDTO { NewsId = 1, File = File(_pdf, "b.png") })).Errors.Single().ErrorMessage);
        }

        [Fact]
        public async Task File_ImageAndAttachment_Pass()
        {
            var validator = new NewsFileUploadDTOValidator();

            Assert.True((await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 1, Kind = 1, File = File(_png, "g.png") })).IsValid);
            Assert.True((await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 1, Kind = 2, File = File(_pdf, "a.pdf", NewsLimits.MaxImageBytes + 1L) })).IsValid);
        }

        [Fact]
        public async Task File_EachRule_RefusesWithItsMessage()
        {
            var validator = new NewsFileUploadDTOValidator();

            Assert.Equal(DPCommonMessages.NewsInvalid, (await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 0, Kind = 1, File = File(_png, "g.png") })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsFileKindInvalid, (await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 1, Kind = 3, File = File(_png, "g.png") })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsFileRequired, (await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 1, Kind = 1 })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsImageTooLarge, (await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 1, Kind = 1, File = File(_png, "g.png", NewsLimits.MaxImageBytes + 1L) })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsImageInvalidType, (await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 1, Kind = 1, File = File(_pdf, "g.png") })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsAttachmentTooLarge, (await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 1, Kind = 2, File = File(_pdf, "a.pdf", NewsLimits.MaxAttachmentBytes + 1L) })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsAttachmentInvalidType, (await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 1, Kind = 2, File = File(_png, "a.pdf") })).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsFileNameTooLong, (await validator.ValidateAsync(new NewsFileUploadDTO { NewsId = 1, Kind = 2, File = File(_pdf, new string('n', NewsLimits.OriginalNameMaxLength) + ".pdf") })).Errors.Single().ErrorMessage);
        }

        [Fact]
        public void ConvertEvent_EventAndCategory_Pass()
        {
            Assert.True(new NewsConvertEventDTOValidator().Validate(new NewsConvertEventDTO { EventId = 9, CategoryId = 3 }).IsValid);
        }

        [Fact]
        public void ConvertEvent_EachRule_RefusesWithItsMessage()
        {
            var validator = new NewsConvertEventDTOValidator();

            Assert.Equal(DPCommonMessages.ChurchEventInvalid, validator.Validate(new NewsConvertEventDTO { EventId = 0, CategoryId = 3 }).Errors.Single().ErrorMessage);
            Assert.Equal(DPCommonMessages.NewsCategoryRequired, validator.Validate(new NewsConvertEventDTO { EventId = 9, CategoryId = 0 }).Errors.Single().ErrorMessage);
        }

        [Fact]
        public void Form_DescriptionTextOverTheLimit_IsRefused()
        {
            var input = Valid();
            input.Description = "<p>" + new string('d', NewsLimits.DescriptionTextMaxLength) + "</p>";
            Assert.Empty(Errors(input));

            input.Description = "<p>" + new string('d', NewsLimits.DescriptionTextMaxLength + 1) + "</p>";
            Assert.Equal([DPCommonMessages.NewsDescriptionTextTooLong], Errors(input));
        }

        [Theory]
        [InlineData("9999-09-09")]
        [InlineData("1899-12-31")]
        public void Form_NewsDateOutsideTheYearRange_IsRefused(string date)
        {
            var input = Valid();
            input.NewsDate = date;

            Assert.Equal([DPCommonMessages.NewsDateInvalid], Errors(input));
        }
    }
}
