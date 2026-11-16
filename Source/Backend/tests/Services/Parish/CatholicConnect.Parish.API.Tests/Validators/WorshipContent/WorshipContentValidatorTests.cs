namespace CatholicConnect.Parish.API.Tests.Validators.WorshipContent
{
    /// <summary>
    /// Tests for the worship content validators: a valid daily reading, song, category, update and query pass; every rule gives its catalog message (one per
    /// field, the rules stop at the first failure); every limit passes at the edge and fails one character above it; the song link must be an absolute http or
    /// https address; the updates need a positive identifier; the queries keep the shared paging rules and the song query a positive category when given.
    /// </summary>
    public class WorshipContentValidatorTests
    {
        private const string LinkPrefix = "https://example.org/";

        /// <summary>A valid daily reading add form.</summary>
        /// <returns>The form.</returns>
        private static DailyReadingDTO ReadingForm()
        {
            return new DailyReadingDTO { Title = "First Sunday Of Advent", ReadingDate = new DateTime(2026, 11, 29), BookName = "Isaiah", BibleVerse = "2:1-5", Reference = "Is 2", Content = "Text" };
        }

        /// <summary>A valid song add form.</summary>
        /// <returns>The form.</returns>
        private static SongDTO SongForm()
        {
            return new SongDTO { CategoryId = 2, Title = "Amazing Grace", Link = "https://example.org/amazing-grace", Lyrics = "Amazing grace" };
        }

        /// <summary>The messages of a daily reading add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(DailyReadingDTO input)
        {
            return [.. new DailyReadingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a daily reading edit form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(DailyReadingUpdateDTO input)
        {
            return [.. new DailyReadingUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a daily reading query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(DailyReadingQueryDTO input)
        {
            return [.. new DailyReadingQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a song add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(SongDTO input)
        {
            return [.. new SongDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a song edit form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(SongUpdateDTO input)
        {
            return [.. new SongUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a song query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(SongQueryDTO input)
        {
            return [.. new SongQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a song category form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(SongCategoryDTO input)
        {
            return [.. new SongCategoryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A song form with a link of the given length.</summary>
        /// <param name="length">The length of the link.</param>
        /// <returns>The form.</returns>
        private static SongDTO SongWithLinkOf(int length)
        {
            var input = SongForm();
            input.Link = LinkPrefix + new string('a', length - LinkPrefix.Length);
            return input;
        }

        /// <summary>The validator messages are the catalog texts, in Title Case.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Title Is Required.", ParishMessages.DailyReadingTitleRequired);
            Assert.Equal("Title Must Be 50 Characters Or Fewer.", ParishMessages.DailyReadingTitleTooLong);
            Assert.Equal("Date Of Reading Is Required.", ParishMessages.DailyReadingDateRequired);
            Assert.Equal("Book Name Is Required.", ParishMessages.DailyReadingBookRequired);
            Assert.Equal("Book Name Must Be 50 Characters Or Fewer.", ParishMessages.DailyReadingBookTooLong);
            Assert.Equal("Bible Verse Is Required.", ParishMessages.DailyReadingVerseRequired);
            Assert.Equal("Bible Verse Must Be 15 Characters Or Fewer.", ParishMessages.DailyReadingVerseTooLong);
            Assert.Equal("Reference Must Be 50 Characters Or Fewer.", ParishMessages.DailyReadingReferenceTooLong);
            Assert.Equal("Content Is Required.", ParishMessages.DailyReadingContentRequired);
            Assert.Equal("Content Must Be 20000 Characters Or Fewer.", ParishMessages.DailyReadingContentTooLong);
            Assert.Equal("The Selected Reading Is Not Valid.", ParishMessages.DailyReadingInvalid);
            Assert.Equal("Category Is Required.", ParishMessages.SongCategoryRequired);
            Assert.Equal("Song Name Is Required.", ParishMessages.SongTitleRequired);
            Assert.Equal("Song Name Must Be 50 Characters Or Fewer.", ParishMessages.SongTitleTooLong);
            Assert.Equal("Song Link Is Required.", ParishMessages.SongLinkRequired);
            Assert.Equal("Song Link Must Be 1000 Characters Or Fewer.", ParishMessages.SongLinkTooLong);
            Assert.Equal("Song Link Must Be A Valid Web Address.", ParishMessages.SongLinkInvalid);
            Assert.Equal("Lyrics Must Be 20000 Characters Or Fewer.", ParishMessages.SongLyricsTooLong);
            Assert.Equal("The Selected Song Is Not Valid.", ParishMessages.SongInvalid);
            Assert.Equal("The Selected Category Is Not Valid.", ParishMessages.SongCategoryInvalid);
            Assert.Equal("Category Name Is Required.", ParishMessages.SongCategoryNameRequired);
            Assert.Equal("Category Name Must Be 100 Characters Or Fewer.", ParishMessages.SongCategoryNameTooLong);
        }

        /// <summary>The limits are the column sizes and the request bounds.</summary>
        [Fact]
        public void Limits_AreTheColumnSizes()
        {
            Assert.Equal(50, DailyReadingLimits.TitleMaxLength);
            Assert.Equal(50, DailyReadingLimits.BookNameMaxLength);
            Assert.Equal(15, DailyReadingLimits.BibleVerseMaxLength);
            Assert.Equal(50, DailyReadingLimits.ReferenceMaxLength);
            Assert.Equal(20000, DailyReadingLimits.ContentMaxLength);
            Assert.Equal(50, SongLimits.TitleMaxLength);
            Assert.Equal(1000, SongLimits.LinkMaxLength);
            Assert.Equal(20000, SongLimits.LyricsMaxLength);
            Assert.Equal(100, SongLimits.CategoryNameMaxLength);
        }

        /// <summary>A complete daily reading is valid, and so is one without a reference.</summary>
        [Fact]
        public void Reading_Valid_IsValid()
        {
            var input = ReadingForm();

            Assert.Empty(Messages(input));
            input.Reference = null;
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty daily reading gives the required message of each required field, in rule order.</summary>
        [Fact]
        public void Reading_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal(
                [
                    ParishMessages.DailyReadingTitleRequired, ParishMessages.DailyReadingDateRequired, ParishMessages.DailyReadingBookRequired,
                    ParishMessages.DailyReadingVerseRequired, ParishMessages.DailyReadingContentRequired
                ],
                Messages(new DailyReadingDTO()));
        }

        /// <summary>Texts of white space only count as missing.</summary>
        [Fact]
        public void Reading_WhiteSpaceTexts_GiveTheRequiredMessages()
        {
            var input = ReadingForm();
            input.Title = "  ";
            input.BookName = " ";
            input.BibleVerse = " ";
            input.Content = "   ";

            Assert.Equal(
                [ParishMessages.DailyReadingTitleRequired, ParishMessages.DailyReadingBookRequired, ParishMessages.DailyReadingVerseRequired, ParishMessages.DailyReadingContentRequired],
                Messages(input));
        }

        /// <summary>Every text one character above its limit gives its own message, and only that one.</summary>
        [Fact]
        public void Reading_OneAboveTheLimits_GivesTheirMessages()
        {
            var input = ReadingForm();
            input.Title = new string('a', DailyReadingLimits.TitleMaxLength + 1);
            input.BookName = new string('a', DailyReadingLimits.BookNameMaxLength + 1);
            input.BibleVerse = new string('1', DailyReadingLimits.BibleVerseMaxLength + 1);
            input.Reference = new string('a', DailyReadingLimits.ReferenceMaxLength + 1);
            input.Content = new string('a', DailyReadingLimits.ContentMaxLength + 1);

            Assert.Equal(
                [
                    ParishMessages.DailyReadingTitleTooLong, ParishMessages.DailyReadingBookTooLong, ParishMessages.DailyReadingVerseTooLong,
                    ParishMessages.DailyReadingReferenceTooLong, ParishMessages.DailyReadingContentTooLong
                ],
                Messages(input));
        }

        /// <summary>Every text at its limit is valid.</summary>
        [Fact]
        public void Reading_AtTheLimits_IsValid()
        {
            var input = ReadingForm();
            input.Title = new string('a', DailyReadingLimits.TitleMaxLength);
            input.BookName = new string('a', DailyReadingLimits.BookNameMaxLength);
            input.BibleVerse = new string('1', DailyReadingLimits.BibleVerseMaxLength);
            input.Reference = new string('a', DailyReadingLimits.ReferenceMaxLength);
            input.Content = new string('a', DailyReadingLimits.ContentMaxLength);

            Assert.Empty(Messages(input));
        }

        /// <summary>An edit form without a positive identifier gives the reading message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ReadingUpdate_NonPositiveId_GivesTheReadingMessage(int id)
        {
            var form = ReadingForm();
            var input = new DailyReadingUpdateDTO { Id = id, Title = form.Title, ReadingDate = form.ReadingDate, BookName = form.BookName, BibleVerse = form.BibleVerse, Content = form.Content };

            Assert.Equal([ParishMessages.DailyReadingInvalid], Messages(input));
        }

        /// <summary>An edit form keeps the rules of the add form, and a valid one passes.</summary>
        [Fact]
        public void ReadingUpdate_KeepsTheAddRules()
        {
            var form = ReadingForm();
            var valid = new DailyReadingUpdateDTO { Id = 3, Title = form.Title, ReadingDate = form.ReadingDate, BookName = form.BookName, BibleVerse = form.BibleVerse, Content = form.Content };

            Assert.Empty(Messages(valid));
            Assert.Equal(
                [
                    ParishMessages.DailyReadingTitleRequired, ParishMessages.DailyReadingDateRequired, ParishMessages.DailyReadingBookRequired,
                    ParishMessages.DailyReadingVerseRequired, ParishMessages.DailyReadingContentRequired, ParishMessages.DailyReadingInvalid
                ],
                Messages(new DailyReadingUpdateDTO()));
        }

        /// <summary>The reading query keeps the shared paging, search and sort rules.</summary>
        [Fact]
        public void ReadingQuery_KeepsThePagingRules()
        {
            Assert.Empty(Messages(new DailyReadingQueryDTO()));
            Assert.Empty(Messages(new DailyReadingQueryDTO { PageSize = Constant.Paging.MaxPageSize, Search = "Ad", SortBy = "readingDate" }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new DailyReadingQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }));
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new DailyReadingQueryDTO { PageNumber = 0 }));
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new DailyReadingQueryDTO { SortBy = "title;drop" }));
        }

        /// <summary>A complete song is valid, and so is one without lyrics.</summary>
        [Fact]
        public void Song_Valid_IsValid()
        {
            var input = SongForm();

            Assert.Empty(Messages(input));
            input.Lyrics = null;
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty song gives the category, name and link messages, in rule order (the link stops at its required rule).</summary>
        [Fact]
        public void Song_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal([ParishMessages.SongCategoryRequired, ParishMessages.SongTitleRequired, ParishMessages.SongLinkRequired], Messages(new SongDTO()));
        }

        /// <summary>A category that is not positive gives the category message.</summary>
        /// <param name="categoryId">The category.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Song_NonPositiveCategory_GivesTheCategoryMessage(int categoryId)
        {
            var input = SongForm();
            input.CategoryId = categoryId;

            Assert.Equal([ParishMessages.SongCategoryRequired], Messages(input));
        }

        /// <summary>The name, the link and the lyrics one character above their limits give their own messages, and only those.</summary>
        [Fact]
        public void Song_OneAboveTheLimits_GivesTheirMessages()
        {
            var input = SongWithLinkOf(SongLimits.LinkMaxLength + 1);
            input.Title = new string('a', SongLimits.TitleMaxLength + 1);
            input.Lyrics = new string('a', SongLimits.LyricsMaxLength + 1);

            Assert.Equal([ParishMessages.SongTitleTooLong, ParishMessages.SongLinkTooLong, ParishMessages.SongLyricsTooLong], Messages(input));
        }

        /// <summary>The name, the link and the lyrics at their limits are valid.</summary>
        [Fact]
        public void Song_AtTheLimits_IsValid()
        {
            var input = SongWithLinkOf(SongLimits.LinkMaxLength);
            input.Title = new string('a', SongLimits.TitleMaxLength);
            input.Lyrics = new string('a', SongLimits.LyricsMaxLength);

            Assert.Equal(SongLimits.LinkMaxLength, input.Link.Length);
            Assert.Empty(Messages(input));
        }

        /// <summary>A link that is not an absolute http or https address gives the link message.</summary>
        /// <param name="link">The link.</param>
        [Theory]
        [InlineData("ftp://example.org/song.mp3")]
        [InlineData("/songs/amazing-grace")]
        [InlineData("songs/amazing-grace")]
        [InlineData("not a url")]
        [InlineData("example.org/song")]
        [InlineData("mailto:choir@example.org")]
        [InlineData("javascript:alert(1)")]
        [InlineData("file:///C:/songs/song.mp3")]
        public void Song_LinkNotAWebAddress_GivesTheLinkMessage(string link)
        {
            var input = SongForm();
            input.Link = link;

            Assert.Equal([ParishMessages.SongLinkInvalid], Messages(input));
        }

        /// <summary>An absolute http or https link is valid.</summary>
        /// <param name="link">The link.</param>
        [Theory]
        [InlineData("http://example.org/song")]
        [InlineData("https://example.org/song")]
        [InlineData("HTTPS://www.youtube.com/watch?v=abc123")]
        public void Song_HttpOrHttpsLink_IsValid(string link)
        {
            var input = SongForm();
            input.Link = link;

            Assert.Empty(Messages(input));
        }

        /// <summary>A link of white space only gives the required message, not the address message.</summary>
        [Fact]
        public void Song_WhiteSpaceLink_GivesTheRequiredMessageOnly()
        {
            var input = SongForm();
            input.Link = "   ";

            Assert.Equal([ParishMessages.SongLinkRequired], Messages(input));
        }

        /// <summary>An edit form without a positive identifier gives the song message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void SongUpdate_NonPositiveId_GivesTheSongMessage(int id)
        {
            var input = new SongUpdateDTO { Id = id, CategoryId = 2, Title = "Amazing Grace", Link = "https://example.org/amazing-grace" };

            Assert.Equal([ParishMessages.SongInvalid], Messages(input));
        }

        /// <summary>An edit form keeps the rules of the add form, the link rule included, and a valid one passes.</summary>
        [Fact]
        public void SongUpdate_KeepsTheAddRules()
        {
            Assert.Empty(Messages(new SongUpdateDTO { Id = 3, CategoryId = 2, Title = "Amazing Grace", Link = "https://example.org/amazing-grace" }));
            Assert.Equal([ParishMessages.SongLinkInvalid], Messages(new SongUpdateDTO { Id = 3, CategoryId = 2, Title = "Amazing Grace", Link = "ftp://example.org/song" }));
            Assert.Equal(
                [ParishMessages.SongCategoryRequired, ParishMessages.SongTitleRequired, ParishMessages.SongLinkRequired, ParishMessages.SongInvalid],
                Messages(new SongUpdateDTO()));
        }

        /// <summary>The song query accepts no category or a positive one and refuses a non-positive one.</summary>
        [Fact]
        public void SongQuery_Category_IsPositiveWhenGiven()
        {
            Assert.Empty(Messages(new SongQueryDTO()));
            Assert.Empty(Messages(new SongQueryDTO { CategoryId = 2, Search = "Am", SortBy = "category" }));
            Assert.Equal([ParishMessages.SongCategoryInvalid], Messages(new SongQueryDTO { CategoryId = 0 }));
            Assert.Equal([ParishMessages.SongCategoryInvalid], Messages(new SongQueryDTO { CategoryId = -1 }));
        }

        /// <summary>The song query keeps the shared paging, search and sort rules.</summary>
        [Fact]
        public void SongQuery_KeepsThePagingRules()
        {
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new SongQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }));
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new SongQueryDTO { PageNumber = 0 }));
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new SongQueryDTO { SortBy = "title;drop" }));
        }

        /// <summary>A category name is required, white space only counts as missing.</summary>
        /// <param name="name">The name.</param>
        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Category_NoName_GivesTheRequiredMessage(string name)
        {
            Assert.Equal([ParishMessages.SongCategoryNameRequired], Messages(new SongCategoryDTO { Name = name }));
        }

        /// <summary>A category name is valid at its limit and refused one character above it.</summary>
        [Fact]
        public void Category_Limit_IsTheEdge()
        {
            Assert.Empty(Messages(new SongCategoryDTO { Name = "Hymns" }));
            Assert.Empty(Messages(new SongCategoryDTO { Name = new string('a', SongLimits.CategoryNameMaxLength) }));
            Assert.Equal([ParishMessages.SongCategoryNameTooLong], Messages(new SongCategoryDTO { Name = new string('a', SongLimits.CategoryNameMaxLength + 1) }));
        }
    }
}
