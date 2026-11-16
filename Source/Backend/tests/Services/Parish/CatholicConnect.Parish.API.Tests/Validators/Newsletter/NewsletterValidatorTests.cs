namespace CatholicConnect.Parish.API.Tests.Validators.Newsletter
{
    /// <summary>
    /// Tests for the newsletter validators: a valid add form, edit form and query pass; every rule gives its catalog message (one per field, the rules stop
    /// at the first failure); the name passes at its limit and fails one character above it; Date From is required and Date To may be empty or on or after
    /// it; the add form needs a file, the edit form takes none (the current file is kept); a given file is at most 5 MB, its name fits 255 characters and it
    /// has a PDF, JPEG or PNG extension (its bytes are the service's check); the edit form needs a positive identifier; the query keeps the shared paging rules,
    /// sorts by dateFrom or name only and takes both days of the range or neither, the last not before the first, at most 366 days counted inclusively.
    /// </summary>
    public class NewsletterValidatorTests
    {
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 1, 2, 3];

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets the file names with an accepted extension, in any case.</summary>
        public static TheoryData<string> AcceptedNames { get; } = ["bulletin.pdf", "bulletin.PDF", "cover.jpg", "cover.JPG", "cover.jpeg", "cover.Jpeg", "cover.png", "cover.PNG"];

        /// <summary>Gets the file names without an accepted extension.</summary>
        public static TheoryData<string> RefusedNames { get; } = ["bulletin.docx", "cover.gif", "cover.webp", "bulletin", "bulletin.pdf.exe", "bulletin."];

        #region Builders

        /// <summary>An uploaded file.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="length">The length the form reports, or null for the length of the content.</param>
        /// <returns>The file.</returns>
        private static FormFile File(string name, long? length = null)
        {
            return new FormFile(new MemoryStream(_pdf), 0, length ?? _pdf.Length, "file", name);
        }

        /// <summary>Fills the shared columns of a newsletter form with valid values.</summary>
        /// <typeparam name="T">The form type.</typeparam>
        /// <param name="input">The form.</param>
        /// <returns>The same form.</returns>
        private static T Fill<T>(T input)
            where T : NewsletterBaseDTO
        {
            input.Name = "November Bulletin";
            input.DateFrom = new DateTime(2026, 11, 1);
            input.DateTo = new DateTime(2026, 11, 30);
            input.File = File("bulletin.pdf");
            return input;
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static NewsletterDTO Form()
        {
            return Fill(new NewsletterDTO());
        }

        /// <summary>A valid edit form with a new file.</summary>
        /// <returns>The form.</returns>
        private static NewsletterUpdateDTO UpdateForm()
        {
            return Fill(new NewsletterUpdateDTO { Id = 3 });
        }

        /// <summary>A query over a range of days.</summary>
        /// <param name="from">The first day.</param>
        /// <param name="to">The last day.</param>
        /// <returns>The query.</returns>
        private static NewsletterQueryDTO Range(DateTime? from, DateTime? to)
        {
            return new NewsletterQueryDTO { FromDate = from, ToDate = to };
        }

        /// <summary>The messages of an add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(NewsletterDTO input)
        {
            return [.. new NewsletterDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of an edit form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(NewsletterUpdateDTO input)
        {
            return [.. new NewsletterUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a list query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(NewsletterQueryDTO input)
        {
            return [.. new NewsletterQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        #endregion Builders

        #region Catalog and limits

        /// <summary>The validator messages are the catalog texts, in Title Case.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Newsletter Name Is Required.", ParishMessages.NewsletterNameRequired);
            Assert.Equal("Newsletter Name Must Be 200 Characters Or Fewer.", ParishMessages.NewsletterNameTooLong);
            Assert.Equal("Date From Is Required.", ParishMessages.NewsletterDateFromRequired);
            Assert.Equal("Date To Must Be On Or After Date From.", ParishMessages.NewsletterDateToBeforeDateFrom);
            Assert.Equal("File Is Required.", ParishMessages.NewsletterFileRequired);
            Assert.Equal("The File Must Be 5 MB Or Smaller.", ParishMessages.NewsletterFileTooLarge);
            Assert.Equal("The File Name Must Be 255 Characters Or Fewer.", ParishMessages.NewsletterFileNameTooLong);
            Assert.Equal("Choose A PDF, JPEG Or PNG File.", ParishMessages.NewsletterFileInvalid);
            Assert.Equal("The Selected Newsletter Is Not Valid.", ParishMessages.NewsletterInvalid);
            Assert.Equal("Choose Both Dates Of The Range.", ParishMessages.NewsletterRangeIncomplete);
            Assert.Equal("Choose A Date Range Of At Most One Year.", ParishMessages.NewsletterRangeTooLong);
        }

        /// <summary>The limits are the column sizes and the request bounds.</summary>
        [Fact]
        public void Limits_AreTheColumnSizes()
        {
            Assert.Equal(200, NewsletterLimits.NameMaxLength);
            Assert.Equal(5 * 1024 * 1024, NewsletterLimits.MaxFileBytes);
            Assert.Equal(255, NewsletterLimits.OriginalFileNameMaxLength);
            Assert.Equal(100, NewsletterLimits.StoredFileNameMaxLength);
            Assert.Equal(50, NewsletterLimits.ContentTypeMaxLength);
            Assert.Equal(366, NewsletterLimits.RangeMaxDays);
            Assert.Equal("dateFrom", NewsletterLimits.SortByDateFrom);
            Assert.Equal("name", NewsletterLimits.SortByName);
        }

        #endregion Catalog and limits

        #region Add form

        /// <summary>A complete add form is valid, and so is one without Date To.</summary>
        [Fact]
        public void Add_Valid_IsValid()
        {
            var input = Form();

            Assert.Empty(Messages(input));
            input.DateTo = null;
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty add form gives the required message of each required field, in rule order.</summary>
        [Fact]
        public void Add_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal(
                [ParishMessages.NewsletterNameRequired, ParishMessages.NewsletterDateFromRequired, ParishMessages.NewsletterFileRequired],
                Messages(new NewsletterDTO()));
        }

        /// <summary>A name of white space only counts as missing.</summary>
        [Fact]
        public void Add_WhiteSpaceName_GivesTheRequiredMessage()
        {
            var input = Form();
            input.Name = "   ";

            Assert.Equal([ParishMessages.NewsletterNameRequired], Messages(input));
        }

        /// <summary>The name at its limit is valid, one character above it gives its own message only.</summary>
        [Fact]
        public void Add_NameLength_200IsTheEdge()
        {
            var atLimit = Form();
            atLimit.Name = new string('a', NewsletterLimits.NameMaxLength);
            var overLimit = Form();
            overLimit.Name = new string('a', NewsletterLimits.NameMaxLength + 1);

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.NewsletterNameTooLong], Messages(overLimit));
        }

        /// <summary>Date To before Date From gives its message only, and Date To on Date From is valid.</summary>
        [Fact]
        public void Add_DateOrder_GivesTheOrderMessage()
        {
            var before = Form();
            before.DateTo = before.DateFrom!.Value.AddDays(-1);
            var same = Form();
            same.DateTo = same.DateFrom;

            Assert.Equal([ParishMessages.NewsletterDateToBeforeDateFrom], Messages(before));
            Assert.Empty(Messages(same));
        }

        /// <summary>Without Date From only the required message is given, the order rule of Date To does not run.</summary>
        [Fact]
        public void Add_NoDateFromWithDateTo_GivesTheRequiredMessageOnly()
        {
            var input = Form();
            input.DateFrom = null;

            Assert.Equal([ParishMessages.NewsletterDateFromRequired], Messages(input));
        }

        /// <summary>An add form without a file, or with an empty one, gives the file required message only.</summary>
        [Fact]
        public void Add_NoFileOrEmpty_GivesTheRequiredMessage()
        {
            var missing = Form();
            missing.File = null;
            var empty = Form();
            empty.File = new FormFile(new MemoryStream([]), 0, 0, "file", "bulletin.pdf");

            Assert.Equal([ParishMessages.NewsletterFileRequired], Messages(missing));
            Assert.Equal([ParishMessages.NewsletterFileRequired], Messages(empty));
        }

        /// <summary>A file of exactly 5 MB is valid, one byte more gives the size message only.</summary>
        [Fact]
        public void Add_FileSize_5MbIsTheEdge()
        {
            var atLimit = Form();
            atLimit.File = File("bulletin.pdf", NewsletterLimits.MaxFileBytes);
            var overLimit = Form();
            overLimit.File = File("bulletin.pdf", NewsletterLimits.MaxFileBytes + 1);

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.NewsletterFileTooLarge], Messages(overLimit));
        }

        /// <summary>A file name of 255 characters is valid, 256 give the file name message only; a client path is not counted.</summary>
        [Fact]
        public void Add_FileNameLength_255IsTheEdge()
        {
            var atLimit = Form();
            atLimit.File = File(new string('a', NewsletterLimits.OriginalFileNameMaxLength - 4) + ".pdf");
            var withPath = Form();
            withPath.File = File("folder/" + new string('a', NewsletterLimits.OriginalFileNameMaxLength - 4) + ".pdf");
            var overLimit = Form();
            overLimit.File = File(new string('a', NewsletterLimits.OriginalFileNameMaxLength - 3) + ".pdf");

            Assert.Empty(Messages(atLimit));
            Assert.Empty(Messages(withPath));
            Assert.Equal([ParishMessages.NewsletterFileNameTooLong], Messages(overLimit));
        }

        /// <summary>A PDF, JPG, JPEG or PNG extension is valid in any case.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(AcceptedNames))]
        public void Add_AcceptedExtension_IsValid(string name)
        {
            var input = Form();
            input.File = File(name);

            Assert.Empty(Messages(input));
        }

        /// <summary>Any other extension, or none, gives the file type message only.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(RefusedNames))]
        public void Add_OtherExtension_GivesTheFileTypeMessage(string name)
        {
            var input = Form();
            input.File = File(name);

            Assert.Equal([ParishMessages.NewsletterFileInvalid], Messages(input));
        }

        /// <summary>The file rules stop at the first failure: a file too large with a wrong extension gives the size message only.</summary>
        [Fact]
        public void Add_FileRules_StopAtTheFirstFailure()
        {
            var input = Form();
            input.File = File("cover.gif", NewsletterLimits.MaxFileBytes + 1);

            Assert.Equal([ParishMessages.NewsletterFileTooLarge], Messages(input));
        }

        /// <summary>The validator checks the extension only: a PNG named .pdf passes here and is refused by the service on its bytes.</summary>
        [Fact]
        public void Add_ContentIsNotChecked_ByTheValidator()
        {
            byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];
            var input = Form();
            input.File = new FormFile(new MemoryStream(png), 0, png.Length, "file", "bulletin.pdf");

            Assert.Empty(Messages(input));
        }

        #endregion Add form

        #region Edit form

        /// <summary>A complete edit form is valid, with a new file and without one (the current file is kept).</summary>
        [Fact]
        public void Update_Valid_IsValid()
        {
            var input = UpdateForm();

            Assert.Empty(Messages(input));
            input.File = null;
            Assert.Empty(Messages(input));
            input.File = new FormFile(new MemoryStream([]), 0, 0, "file", "bulletin.pdf");
            Assert.Empty(Messages(input));
        }

        /// <summary>An edit form without a positive identifier gives the newsletter message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Update_NonPositiveId_GivesTheNewsletterMessage(int id)
        {
            var input = UpdateForm();
            input.Id = id;

            Assert.Equal([ParishMessages.NewsletterInvalid], Messages(input));
        }

        /// <summary>An edit form keeps every rule of the shared form, then the identifier rule, and never asks for a file.</summary>
        [Fact]
        public void Update_KeepsTheSharedRules()
        {
            var limits = UpdateForm();
            limits.Name = new string('a', NewsletterLimits.NameMaxLength + 1);
            limits.DateTo = limits.DateFrom!.Value.AddDays(-1);
            limits.File = File("cover.gif");

            Assert.Equal([ParishMessages.NewsletterNameRequired, ParishMessages.NewsletterDateFromRequired, ParishMessages.NewsletterInvalid], Messages(new NewsletterUpdateDTO()));
            Assert.Equal([ParishMessages.NewsletterNameTooLong, ParishMessages.NewsletterDateToBeforeDateFrom, ParishMessages.NewsletterFileInvalid], Messages(limits));
        }

        /// <summary>A new file on the edit form follows the size and file name rules.</summary>
        [Fact]
        public void Update_NewFile_FollowsTheFileRules()
        {
            var large = UpdateForm();
            large.File = File("bulletin.pdf", NewsletterLimits.MaxFileBytes + 1);
            var longName = UpdateForm();
            longName.File = File(new string('a', NewsletterLimits.OriginalFileNameMaxLength) + ".pdf");

            Assert.Equal([ParishMessages.NewsletterFileTooLarge], Messages(large));
            Assert.Equal([ParishMessages.NewsletterFileNameTooLong], Messages(longName));
        }

        #endregion Edit form

        #region Query

        /// <summary>A query without a range and one with a valid range are valid.</summary>
        [Fact]
        public void Query_NoRangeOrAValidRange_IsValid()
        {
            Assert.Empty(Messages(new NewsletterQueryDTO()));
            Assert.Empty(Messages(Range(new DateTime(2026, 11, 1), new DateTime(2026, 11, 30))));
            Assert.Empty(Messages(Range(new DateTime(2026, 11, 15), new DateTime(2026, 11, 15))));
        }

        /// <summary>Only one day of the range gives the incomplete message only.</summary>
        [Fact]
        public void Query_OneDayOfTheRange_GivesTheIncompleteMessage()
        {
            Assert.Equal([ParishMessages.NewsletterRangeIncomplete], Messages(Range(new DateTime(2026, 11, 1), null)));
            Assert.Equal([ParishMessages.NewsletterRangeIncomplete], Messages(Range(null, new DateTime(2026, 11, 30))));
        }

        /// <summary>A last day before the first gives the order message only.</summary>
        [Fact]
        public void Query_LastDayBeforeTheFirst_GivesTheOrderMessage()
        {
            Assert.Equal([ParishMessages.NewsletterDateToBeforeDateFrom], Messages(Range(new DateTime(2026, 11, 30), new DateTime(2026, 11, 1))));
        }

        /// <summary>A range of 366 days counted inclusively is valid (a leap year included), 367 days give the range message only.</summary>
        [Fact]
        public void Query_RangeLength_366DaysIsTheEdge()
        {
            var first = new DateTime(2026, 1, 1);

            Assert.Empty(Messages(Range(first, first.AddDays(NewsletterLimits.RangeMaxDays - 1))));
            Assert.Empty(Messages(Range(new DateTime(2028, 1, 1), new DateTime(2028, 12, 31))));
            Assert.Equal([ParishMessages.NewsletterRangeTooLong], Messages(Range(first, first.AddDays(NewsletterLimits.RangeMaxDays))));
            Assert.Equal([ParishMessages.NewsletterRangeTooLong], Messages(Range(first, first.AddYears(2))));
        }

        /// <summary>The known sort columns (dateFrom, the default, and name) pass in both directions, and so does no sort.</summary>
        /// <param name="sortBy">The sort column.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("dateFrom")]
        [InlineData("name")]
        public void Query_KnownSort_IsValid(string? sortBy)
        {
            Assert.Empty(Messages(new NewsletterQueryDTO { SortBy = sortBy }));
            Assert.Empty(Messages(new NewsletterQueryDTO { SortBy = sortBy, SortDescending = true }));
        }

        /// <summary>A sort value that is not a plain column name gives the sort message.</summary>
        /// <param name="sortBy">The sort value.</param>
        [Theory]
        [InlineData("name;drop")]
        [InlineData("name desc")]
        [InlineData("[name]")]
        public void Query_NotAColumnName_GivesTheSortMessage(string sortBy)
        {
            string[] messages = Messages(new NewsletterQueryDTO { SortBy = sortBy });

            Assert.NotEmpty(messages);
            Assert.All(messages, message => Assert.Equal(ValidationMessages.SortByInvalid, message));
        }

        /// <summary>A plain column name outside the whitelist (dateFrom, name) gives the sort message once.</summary>
        /// <param name="sortBy">The sort value.</param>
        [Theory]
        [InlineData("dateTo")]
        [InlineData("title")]
        [InlineData("Name")]
        [InlineData("datefrom")]
        [InlineData("sizeBytes")]
        public void Query_UnknownColumn_GivesTheSortMessage(string sortBy)
        {
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new NewsletterQueryDTO { SortBy = sortBy }));
        }

        /// <summary>The query keeps the shared paging and search rules, alone and with a range.</summary>
        [Fact]
        public void Query_KeepsThePagingRules()
        {
            Assert.Empty(Messages(new NewsletterQueryDTO { PageSize = Constant.Paging.MaxPageSize, Search = "No" }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new NewsletterQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }));
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new NewsletterQueryDTO { PageNumber = 0 }));
            Assert.Equal([ValidationMessages.SearchTooLong], Messages(new NewsletterQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }));
            Assert.Equal(
                [ValidationMessages.PageNumberInvalid, ParishMessages.NewsletterRangeIncomplete],
                Messages(new NewsletterQueryDTO { PageNumber = 0, FromDate = new DateTime(2026, 11, 1) }));
        }

        #endregion Query
    }
}
