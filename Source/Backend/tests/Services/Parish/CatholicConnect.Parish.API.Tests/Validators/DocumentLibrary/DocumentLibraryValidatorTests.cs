namespace CatholicConnect.Parish.API.Tests.Validators.DocumentLibrary
{
    /// <summary>
    /// Tests for the document library validators: valid category, document, status and query forms pass; every rule gives its catalog message; the lengths
    /// pass at their limits and fail one character above; the display order is 0 to 999; the access mode is 1, 2 or 3; a Link document needs a portal link
    /// (starting with / but not //) or an https address and no file; a file document needs no link, a file on add, at most 10 MB, a name of at most 260
    /// characters, an extension its access mode accepts and a language; a tag date needs a tag; the expiry is not before the publish day; the status is 1 or 2;
    /// the queries sort by their whitelists only.
    /// </summary>
    public class DocumentLibraryValidatorTests
    {
        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        /// <summary>Gets links a Link document accepts.</summary>
        public static TheoryData<string> ValidLinks { get; } = ["/events", "/documents?category=2", "https://example.org", "HTTPS://EXAMPLE.ORG/forms"];

        /// <summary>Gets links a Link document refuses.</summary>
        public static TheoryData<string> InvalidLinks { get; } = ["//evil.example.org", "http://example.org", "javascript:alert(1)", "example.org", "ftp://example.org", "https://"];

        /// <summary>Gets file names a View Only document accepts.</summary>
        public static TheoryData<string> ViewOnlyNames { get; } = ["form.pdf", "form.PDF", "photo.jpg", "photo.jpeg", "photo.png"];

        /// <summary>Gets file names only a View And Download document accepts.</summary>
        public static TheoryData<string> DownloadOnlyNames { get; } = ["form.docx", "form.doc", "sheet.xlsx", "sheet.xls"];

        /// <summary>Gets file names no document accepts.</summary>
        public static TheoryData<string> RefusedNames { get; } = ["form.exe", "form.gif", "form", "form.pdf.exe", "form.html"];

        /// <summary>An uploaded file.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="length">The length the form reports, or null for the length of the content.</param>
        /// <returns>The file.</returns>
        private static FormFile File(string name = "form.pdf", long? length = null)
        {
            return new FormFile(new MemoryStream(_pdf), 0, length ?? _pdf.Length, "file", name);
        }

        /// <summary>A valid add form of a View Only document with a PDF.</summary>
        /// <returns>The form.</returns>
        private static DocumentDTO ViewOnly()
        {
            return new DocumentDTO { CategoryId = 1, Title = "Baptism Form", AccessMode = DocumentLimits.AccessModeViewOnly, LanguageId = 1, File = File() };
        }

        /// <summary>A valid add form of a Link document.</summary>
        /// <returns>The form.</returns>
        private static DocumentDTO Link()
        {
            return new DocumentDTO { CategoryId = 1, Title = "Events", AccessMode = DocumentLimits.AccessModeLink, LinkUrl = "/events" };
        }

        /// <summary>The messages of the add validator.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(DocumentDTO input)
        {
            return [.. new DocumentDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of the update validator.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(DocumentUpdateDTO input)
        {
            return [.. new DocumentUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of the category validator.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(DocumentCategoryDTO input)
        {
            return [.. new DocumentCategoryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>Valid forms pass.</summary>
        [Fact]
        public void ValidForms_Pass()
        {
            Assert.Empty(Messages(ViewOnly()));
            Assert.Empty(Messages(Link()));
            Assert.Empty(Messages(new DocumentCategoryDTO { Name = "Forms", SortOrder = 0 }));
            Assert.True(new DocumentCategoryUpdateDTOValidator().Validate(new DocumentCategoryUpdateDTO { Id = 1, Name = "Forms", SortOrder = 999 }).IsValid);
            Assert.True(new DocumentStatusDTOValidator().Validate(new DocumentStatusDTO { Id = 1, Status = DocumentLimits.StatusPublished }).IsValid);
            Assert.True(new DocumentQueryDTOValidator().Validate(new DocumentQueryDTO { SortBy = DocumentLimits.SortByTitle, Status = DocumentLimits.StatusDraft, AccessMode = DocumentLimits.AccessModeLink }).IsValid);
            Assert.True(new DocumentCategoryQueryDTOValidator().Validate(new DocumentCategoryQueryDTO { SortBy = DocumentLimits.CategorySortByDocuments }).IsValid);
            Assert.Empty(Messages(new DocumentUpdateDTO { Id = 3, CategoryId = 1, Title = "Baptism Form", AccessMode = DocumentLimits.AccessModeViewAndDownload }));
        }

        /// <summary>The category name is required and at most 100 characters; the description at most 250; the display order 0 to 999.</summary>
        [Fact]
        public void Category_Rules()
        {
            Assert.Equal([ParishMessages.DocumentCategoryNameRequired], Messages(new DocumentCategoryDTO { Name = " " }));
            Assert.Empty(Messages(new DocumentCategoryDTO { Name = new string('a', 100) }));
            Assert.Equal([ParishMessages.DocumentCategoryNameTooLong], Messages(new DocumentCategoryDTO { Name = new string('a', 101) }));
            Assert.Equal([ParishMessages.DocumentCategoryDescriptionTooLong], Messages(new DocumentCategoryDTO { Name = "Forms", Description = new string('a', 251) }));
            Assert.Equal([ParishMessages.DocumentCategorySortOrderInvalid], Messages(new DocumentCategoryDTO { Name = "Forms", SortOrder = -1 }));
            Assert.Equal([ParishMessages.DocumentCategorySortOrderInvalid], Messages(new DocumentCategoryDTO { Name = "Forms", SortOrder = 1000 }));
            Assert.Contains(ParishMessages.DocumentCategoryInvalid, new DocumentCategoryUpdateDTOValidator().Validate(new DocumentCategoryUpdateDTO { Id = 0, Name = "Forms" }).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The title, description, keywords and tag lengths.</summary>
        [Fact]
        public void Document_Lengths()
        {
            var input = ViewOnly();
            input.Title = new string('a', 150);
            input.Description = new string('a', 500);
            input.Keywords = new string('a', 300);
            input.TagText = new string('a', 50);
            Assert.Empty(Messages(input));

            input = ViewOnly();
            input.Title = "";
            Assert.Equal([ParishMessages.DocumentTitleRequired], Messages(input));
            input.Title = new string('a', 151);
            Assert.Equal([ParishMessages.DocumentTitleTooLong], Messages(input));

            input = ViewOnly();
            input.Description = new string('a', 501);
            Assert.Equal([ParishMessages.DocumentDescriptionTooLong], Messages(input));

            input = ViewOnly();
            input.Keywords = new string('a', 301);
            Assert.Equal([ParishMessages.DocumentKeywordsTooLong], Messages(input));

            input = ViewOnly();
            input.TagText = new string('a', 51);
            Assert.Equal([ParishMessages.DocumentTagTooLong], Messages(input));
        }

        /// <summary>The category is positive and the access mode is 1, 2, 3 or 4 (Online Form, phase DC3).</summary>
        /// <param name="mode">An access mode that does not exist.</param>
        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)5)]
        public void Document_InvalidAccessMode_Fails(byte mode)
        {
            var input = ViewOnly();
            input.AccessMode = mode;

            Assert.Contains(ParishMessages.DocumentAccessModeInvalid, Messages(input));

            input = ViewOnly();
            input.CategoryId = 0;
            Assert.Equal([ParishMessages.DocumentCategoryInvalid], Messages(input));
        }

        /// <summary>A Link document accepts a portal link or an https address.</summary>
        /// <param name="link">The link.</param>
        [Theory]
        [MemberData(nameof(ValidLinks))]
        public void Link_ValidLink_Passes(string link)
        {
            var input = Link();
            input.LinkUrl = link;

            Assert.Empty(Messages(input));
        }

        /// <summary>A Link document refuses any other link.</summary>
        /// <param name="link">The link.</param>
        [Theory]
        [MemberData(nameof(InvalidLinks))]
        public void Link_InvalidLink_Fails(string link)
        {
            var input = Link();
            input.LinkUrl = link;

            Assert.Equal([ParishMessages.DocumentLinkInvalid], Messages(input));
        }

        /// <summary>A Link document needs its link, at most 500 characters, and takes no file.</summary>
        [Fact]
        public void Link_Rules()
        {
            var input = Link();
            input.LinkUrl = null;
            Assert.Equal([ParishMessages.DocumentLinkRequired], Messages(input));

            input.LinkUrl = "/" + new string('a', 500);
            Assert.Equal([ParishMessages.DocumentLinkTooLong], Messages(input));

            input = Link();
            input.File = File();
            Assert.Equal([ParishMessages.DocumentFileNotAllowedForLink], Messages(input));
        }

        /// <summary>A file document takes no link and needs a file on add and a language with its file.</summary>
        [Fact]
        public void FileDocument_Rules()
        {
            var input = ViewOnly();
            input.LinkUrl = "/events";
            Assert.Equal([ParishMessages.DocumentLinkNotAllowed], Messages(input));

            input = ViewOnly();
            input.File = null;
            Assert.Equal([ParishMessages.DocumentFileRequired], Messages(input));

            input = ViewOnly();
            input.LanguageId = null;
            Assert.Equal([ParishMessages.DocumentLanguageRequired], Messages(input));
            input.LanguageId = 0;
            Assert.Equal([ParishMessages.DocumentLanguageInvalid], Messages(input));
        }

        /// <summary>A file is at most 10 MB with a name of at most 260 characters.</summary>
        [Fact]
        public void File_SizeAndName()
        {
            var input = ViewOnly();
            input.File = File(length: DocumentLimits.MaxFileBytes);
            Assert.Empty(Messages(input));

            input.File = File(length: DocumentLimits.MaxFileBytes + 1L);
            Assert.Equal([ParishMessages.DocumentFileTooLarge], Messages(input));

            input.File = File(new string('a', 257) + ".pdf");
            Assert.Equal([ParishMessages.DocumentFileNameTooLong], Messages(input));
        }

        /// <summary>A View Only document accepts PDF, JPG and PNG names.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(ViewOnlyNames))]
        public void ViewOnly_AcceptedName_Passes(string name)
        {
            var input = ViewOnly();
            input.File = File(name);

            Assert.Empty(Messages(input));
        }

        /// <summary>A View Only document refuses Word and Excel; a View And Download document accepts them.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(DownloadOnlyNames))]
        public void DownloadOnlyName_FitsViewAndDownloadOnly(string name)
        {
            var input = ViewOnly();
            input.File = File(name);
            Assert.Equal([ParishMessages.DocumentViewOnlyFileTypeNotAllowed], Messages(input));

            input.AccessMode = DocumentLimits.AccessModeViewAndDownload;
            Assert.Empty(Messages(input));
        }

        /// <summary>No document accepts another extension.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(RefusedNames))]
        public void RefusedName_Fails(string name)
        {
            var input = ViewOnly();
            input.AccessMode = DocumentLimits.AccessModeViewAndDownload;
            input.File = File(name);

            Assert.Equal([ParishMessages.DocumentFileTypeNotAllowed], Messages(input));
        }

        /// <summary>A tag date needs a tag; the expiry is not before the publish day.</summary>
        [Fact]
        public void Dates_Rules()
        {
            var input = ViewOnly();
            input.TagDate = new DateTime(2026, 12, 31);
            Assert.Equal([ParishMessages.DocumentTagDateWithoutTag], Messages(input));
            input.TagText = "New";
            Assert.Empty(Messages(input));

            input = ViewOnly();
            input.PublishFrom = new DateTime(2026, 12, 10);
            input.ExpireOn = new DateTime(2026, 12, 9);
            Assert.Equal([ParishMessages.DocumentExpireBeforePublish], Messages(input));
            input.ExpireOn = new DateTime(2026, 12, 10);
            Assert.Empty(Messages(input));
        }

        /// <summary>The status of an add and of a status change is 1 or 2.</summary>
        /// <param name="status">A status that does not exist.</param>
        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)3)]
        public void Status_Invalid_Fails(byte status)
        {
            var input = ViewOnly();
            input.Status = status;

            Assert.Equal([ParishMessages.DocumentStatusInvalid], Messages(input));
            Assert.Equal([ParishMessages.DocumentStatusInvalid], new DocumentStatusDTOValidator().Validate(new DocumentStatusDTO { Id = 1, Status = status }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.DocumentInvalid], new DocumentStatusDTOValidator().Validate(new DocumentStatusDTO { Id = 0, Status = 1 }).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>An update needs a positive identifier; a file document may keep its files (no file given).</summary>
        [Fact]
        public void Update_Rules()
        {
            Assert.Equal([ParishMessages.DocumentInvalid], Messages(new DocumentUpdateDTO { Id = 0, CategoryId = 1, Title = "A", AccessMode = DocumentLimits.AccessModeViewOnly }));
            Assert.Empty(Messages(new DocumentUpdateDTO { Id = 1, CategoryId = 1, Title = "A", AccessMode = DocumentLimits.AccessModeViewOnly }));
        }

        /// <summary>The queries sort by their whitelists only.</summary>
        /// <param name="sortBy">A sort key that is not in any whitelist.</param>
        [Theory]
        [InlineData("createdBy")]
        [InlineData("relevant")]
        public void Queries_UnknownSort_Fails(string sortBy)
        {
            Assert.Contains(ValidationMessages.SortByInvalid, new DocumentQueryDTOValidator().Validate(new DocumentQueryDTO { SortBy = sortBy }).Errors.Select(error => error.ErrorMessage));
            Assert.Contains(ValidationMessages.SortByInvalid, new DocumentCategoryQueryDTOValidator().Validate(new DocumentCategoryQueryDTO { SortBy = sortBy }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.DocumentStatusInvalid], new DocumentQueryDTOValidator().Validate(new DocumentQueryDTO { Status = 9 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.DocumentAccessModeInvalid], new DocumentQueryDTOValidator().Validate(new DocumentQueryDTO { AccessMode = 9 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.DocumentCategoryInvalid], new DocumentQueryDTOValidator().Validate(new DocumentQueryDTO { CategoryId = 0 }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
