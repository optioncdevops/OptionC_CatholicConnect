namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the staff resource validators: the kind, the title, the texts and address, the sort order and the sort whitelist.
    /// </summary>
    public class CatholicResourceValidatorTests
    {
        /// <summary>Creates a valid resource.</summary>
        /// <returns>The resource.</returns>
        private static CatholicResourceDTO Valid()
        {
            return new CatholicResourceDTO { Kind = 1, Title = "USCCB" };
        }

        /// <summary>A complete resource passes, new or changed.</summary>
        [Fact]
        public void ACompleteResource_Passes()
        {
            var changed = Valid();
            changed.Kind = 2;
            changed.Id = 2;

            Assert.True(new CatholicResourceDTOValidator().Validate(Valid()).IsValid);
            Assert.True(new CatholicResourceDTOValidator().Validate(changed).IsValid);
        }

        /// <summary>A negative identifier is refused with the not-found message.</summary>
        [Fact]
        public void ANegativeId_IsRefused()
        {
            var input = Valid();
            input.Id = -1;

            Assert.Equal([ParishMessages.CatholicResourceNotFound], new CatholicResourceDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The kind is a link or a parish item.</summary>
        /// <param name="kind">The kind.</param>
        /// <param name="valid">Whether it passes.</param>
        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        [InlineData(2, true)]
        [InlineData(3, false)]
        public void Kind_IsOneOrTwo(int kind, bool valid)
        {
            var input = Valid();
            input.Kind = kind;

            Assert.Equal(valid, new CatholicResourceDTOValidator().Validate(input).IsValid);
        }

        /// <summary>The title is required and bounded.</summary>
        [Fact]
        public void Title_IsRequiredAndBounded()
        {
            var empty = Valid();
            empty.Title = string.Empty;
            var tooLong = Valid();
            tooLong.Title = new string('a', PrayerContentLimits.ShortTitleMaxLength + 1);

            Assert.Equal([ParishMessages.ContentTitleRequired], new CatholicResourceDTOValidator().Validate(empty).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ContentShortTitleTooLong], new CatholicResourceDTOValidator().Validate(tooLong).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The description, the address and the sort order are bounded by their columns.</summary>
        [Fact]
        public void DescriptionAddressAndOrder_AreBounded()
        {
            var input = Valid();
            input.Description = new string('a', PrayerContentLimits.DescriptionMaxLength + 1);
            input.Url = new string('a', PrayerContentLimits.UrlMaxLength + 1);
            input.SortOrder = short.MaxValue + 1;

            Assert.Equal([ParishMessages.ContentDescriptionTooLong, ParishMessages.ContentUrlTooLong, ParishMessages.ContentSortOrderInvalid], new CatholicResourceDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>An address that is not an http or https web address (a script or a relative address) is refused; an empty one and a web address pass.</summary>
        [Theory]
        [InlineData("javascript:alert(1)", false)]
        [InlineData("JaVaScRiPt:alert(1)", false)]
        [InlineData("data:text/html,<script>alert(1)</script>", false)]
        [InlineData("vbscript:msgbox(1)", false)]
        [InlineData("/relative/path", false)]
        [InlineData("www.example.org", false)]
        [InlineData("ftp://example.org/file", false)]
        [InlineData("https://bible.usccb.org/", true)]
        [InlineData("http://example.org/a?b=c", true)]
        [InlineData("", true)]
        public void Address_AcceptsWebAddressesOnly(string url, bool valid)
        {
            var input = Valid();
            input.Url = url;

            var result = new CatholicResourceDTOValidator().Validate(input);

            Assert.Equal(valid, result.IsValid);
            if (!valid)
            {
                Assert.Equal([ParishMessages.ResourceLinkInvalid], result.Errors.Select(error => error.ErrorMessage));
            }
        }

        /// <summary>The list sorts by the whitelist or by nothing.</summary>
        [Fact]
        public void Query_SortsByTheWhitelistOnly()
        {
            var validator = new CatholicResourceQueryDTOValidator();

            Assert.True(validator.Validate(new CatholicResourceQueryDTO()).IsValid);
            Assert.True(validator.Validate(new CatholicResourceQueryDTO { SortBy = PrayerContentLimits.SortBySortOrder }).IsValid);
            Assert.True(validator.Validate(new CatholicResourceQueryDTO { SortBy = PrayerContentLimits.SortByKind }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new CatholicResourceQueryDTO { SortBy = "Url" }).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>Builds a resource file upload.</summary>
        /// <param name="name">The client's file name.</param>
        /// <param name="length">The length the file claims, or null for its content length.</param>
        /// <param name="id">The resource.</param>
        /// <returns>The upload.</returns>
        private static CatholicResourceFileDTO FileUpload(string name, long? length = null, int id = 4)
        {
            byte[] content = [0x25, 0x50, 0x44, 0x46, 0x2D];
            return new CatholicResourceFileDTO { Id = id, File = new FormFile(new MemoryStream(content), 0, length ?? content.Length, "File", name) };
        }

        /// <summary>The messages of a file upload.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The messages.</returns>
        private static string[] FileMessages(CatholicResourceFileDTO input)
        {
            return [.. new CatholicResourceFileDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A PDF, PNG or JPEG file passes, whatever the case of the extension.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [InlineData("bulletin.pdf")]
        [InlineData("poster.PNG")]
        [InlineData("photo.jpg")]
        [InlineData("photo.jpeg")]
        public void FileUpload_AllowedExtension_Passes(string name)
        {
            Assert.Empty(FileMessages(FileUpload(name)));
        }

        /// <summary>A file of exactly 10 MB passes; one byte more is refused.</summary>
        [Fact]
        public void FileUpload_SizeLimit_IsTenMegabytes()
        {
            Assert.Empty(FileMessages(FileUpload("a.pdf", PrayerContentLimits.ResourceFileMaxBytes)));
            Assert.Equal([ParishMessages.CatholicResourceFileTooLarge], FileMessages(FileUpload("a.pdf", PrayerContentLimits.ResourceFileMaxBytes + 1)));
        }

        /// <summary>Another extension is refused with the type message.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [InlineData("notes.docx")]
        [InlineData("setup.exe")]
        [InlineData("noextension")]
        [InlineData("image.webp")]
        public void FileUpload_OtherExtension_IsRefused(string name)
        {
            Assert.Equal([ParishMessages.CatholicResourceFileInvalid], FileMessages(FileUpload(name)));
        }

        /// <summary>A missing or empty file is refused with the required message.</summary>
        [Fact]
        public void FileUpload_NoFile_IsRefused()
        {
            Assert.Equal([ParishMessages.CatholicResourceFileRequired], FileMessages(new CatholicResourceFileDTO { Id = 4 }));
            Assert.Equal([ParishMessages.CatholicResourceFileRequired], FileMessages(FileUpload("a.pdf", 0)));
        }

        /// <summary>A file name longer than its column is refused.</summary>
        [Fact]
        public void FileUpload_NameTooLong_IsRefused()
        {
            string fits = new string('a', PrayerContentLimits.ResourceFileNameMaxLength - 4) + ".pdf";

            Assert.Empty(FileMessages(FileUpload(fits)));
            Assert.Equal([ParishMessages.CatholicResourceFileNameTooLong], FileMessages(FileUpload("a" + fits)));
        }

        /// <summary>The resource must be positive.</summary>
        /// <param name="id">The resource.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void FileUpload_NoResource_IsRefused(int id)
        {
            Assert.Equal([ParishMessages.CatholicResourceNotFound], FileMessages(FileUpload("a.pdf", null, id)));
        }
    }
}
