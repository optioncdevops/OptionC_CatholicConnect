namespace CatholicConnect.Parish.API.Tests.Validators.Post
{
    /// <summary>
    /// Tests for the post validators: a valid add form, edit form, query, comment, comment edit and reaction pass; every rule gives its catalog message (the rules
    /// stop at the first failure); the title, the media link, the content and the comment pass at their limits and fail one character above them; the date and a
    /// category are required; the tags are at most twenty distinct positive values (none is valid); a media link is an absolute http or https address; a given
    /// image is at most 2 MB, its name fits 255 characters and it has a JPEG or PNG extension (its bytes, and whether the kind takes an image, are the service's
    /// checks); the edit form needs a positive identifier and no image; the query sorts by postDate or title only; a comment needs its post or its identifier,
    /// a reaction its post.
    /// </summary>
    public class PostValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2];

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets the image names with an accepted extension, in any case.</summary>
        public static TheoryData<string> AcceptedNames { get; } = ["photo.jpg", "photo.JPG", "photo.jpeg", "photo.Jpeg", "photo.png", "photo.PNG"];

        /// <summary>Gets the image names without an accepted extension.</summary>
        public static TheoryData<string> RefusedNames { get; } = ["photo.pdf", "photo.gif", "photo.svg", "photo", "photo.jpg.exe"];

        /// <summary>Gets media links that are absolute http or https addresses.</summary>
        public static TheoryData<string> ValidLinks { get; } = ["https://www.youtube.com/watch?v=abc", "http://example.com/video.mp4", "HTTPS://EXAMPLE.COM"];

        /// <summary>Gets media links that are not absolute http or https addresses.</summary>
        public static TheoryData<string> InvalidLinks { get; } = ["www.youtube.com/watch?v=abc", "video", "ftp://example.com/video.mp4", "javascript:alert(1)", "data:text/html,hi"];

        #region Builders

        /// <summary>An uploaded image.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="length">The length the form reports, or null for the length of the content.</param>
        /// <returns>The image.</returns>
        private static FormFile Image(string name = "photo.png", long? length = null)
        {
            return new FormFile(new MemoryStream(_png), 0, length ?? _png.Length, "image", name);
        }

        /// <summary>Fills a post form with valid values.</summary>
        /// <typeparam name="T">The form type.</typeparam>
        /// <param name="input">The form.</param>
        /// <returns>The same form.</returns>
        private static T Fill<T>(T input)
            where T : PostDTO
        {
            input.Title = "Advent Thoughts";
            input.PostDate = new DateTime(2026, 11, 29);
            input.Content = "Prepare the way of the Lord.";
            input.MediaLink = "https://www.youtube.com/watch?v=abc";
            input.CategoryId = 3;
            input.IsActive = true;
            input.TagIds = [1, 2];
            input.Image = Image();
            return input;
        }

        /// <summary>A valid add form.</summary>
        /// <returns>The form.</returns>
        private static PostDTO Form()
        {
            return Fill(new PostDTO());
        }

        /// <summary>A valid edit form.</summary>
        /// <returns>The form.</returns>
        private static PostUpdateDTO UpdateForm()
        {
            return Fill(new PostUpdateDTO { Id = 7 });
        }

        /// <summary>The messages of an add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(PostDTO input)
        {
            return [.. new PostDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of an edit form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(PostUpdateDTO input)
        {
            return [.. new PostUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a list query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(PostQueryDTO input)
        {
            return [.. new PostQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a new comment.</summary>
        /// <param name="input">The comment.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(PostCommentDTO input)
        {
            return [.. new PostCommentDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a comment edit.</summary>
        /// <param name="input">The comment.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(PostCommentUpdateDTO input)
        {
            return [.. new PostCommentUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a reaction.</summary>
        /// <param name="input">The reaction.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(PostReactionDTO input)
        {
            return [.. new PostReactionDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        #endregion Builders

        #region Catalog and limits

        /// <summary>The validator messages are the catalog texts, in Title Case.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Title Is Required.", ParishMessages.PostTitleRequired);
            Assert.Equal("Title Must Be 100 Characters Or Fewer.", ParishMessages.PostTitleTooLong);
            Assert.Equal("Date Is Required.", ParishMessages.PostDateRequired);
            Assert.Equal("Category Is Required.", ParishMessages.PostCategoryRequired);
            Assert.Equal("At Most 20 Tags Can Be Chosen.", ParishMessages.PostTagsTooMany);
            Assert.Equal("A Selected Tag Is Not Valid.", ParishMessages.PostTagInvalid);
            Assert.Equal("Media Link Must Be 250 Characters Or Fewer.", ParishMessages.PostMediaLinkTooLong);
            Assert.Equal("Media Link Must Be A Valid Web Address.", ParishMessages.PostMediaLinkInvalid);
            Assert.Equal("Content Is Required.", ParishMessages.PostContentRequired);
            Assert.Equal("Content Must Be 5000 Characters Or Fewer.", ParishMessages.PostContentTooLong);
            Assert.Equal("The Image Must Be 2 MB Or Smaller.", ParishMessages.PostImageTooLarge);
            Assert.Equal("The File Name Must Be 255 Characters Or Fewer.", ParishMessages.PostImageNameTooLong);
            Assert.Equal("Choose A JPEG Or PNG Image.", ParishMessages.PostImageInvalid);
            Assert.Equal("The Selected Post Is Not Valid.", ParishMessages.PostInvalid);
            Assert.Equal("Comment Is Required.", ParishMessages.PostCommentRequired);
            Assert.Equal("Comment Must Be 500 Characters Or Fewer.", ParishMessages.PostCommentTooLong);
            Assert.Equal("The Selected Comment Is Not Valid.", ParishMessages.PostCommentInvalid);
        }

        /// <summary>The limits are the column sizes and the request bounds.</summary>
        [Fact]
        public void Limits_AreTheColumnSizes()
        {
            Assert.Equal(100, PostLimits.TitleMaxLength);
            Assert.Equal(250, PostLimits.MediaLinkMaxLength);
            Assert.Equal(5000, PostLimits.ContentMaxLength);
            Assert.Equal(20, PostLimits.TagsMax);
            Assert.Equal(2 * 1024 * 1024, PostLimits.MaxImageBytes);
            Assert.Equal(255, PostLimits.OriginalFileNameMaxLength);
            Assert.Equal(100, PostLimits.StoredFileNameMaxLength);
            Assert.Equal(500, PostLimits.CommentMaxLength);
            Assert.Equal(-1, PostLimits.UnboundedTextSize);
            Assert.Equal("postDate", PostLimits.SortByPostDate);
            Assert.Equal("title", PostLimits.SortByTitle);
        }

        #endregion Catalog and limits

        #region Add form

        /// <summary>A complete add form is valid, and so is one without a media link, tags or an image, and an inactive one.</summary>
        [Fact]
        public void Add_Valid_IsValid()
        {
            var input = Form();

            Assert.Empty(Messages(input));
            input.MediaLink = null;
            input.TagIds = [];
            input.Image = null;
            input.IsActive = false;
            Assert.Empty(Messages(input));
            input.MediaLink = string.Empty;
            input.Image = new FormFile(new MemoryStream([]), 0, 0, "image", "photo.png");
            Assert.Empty(Messages(input));
        }

        /// <summary>An empty add form gives the required message of each required field, in rule order.</summary>
        [Fact]
        public void Add_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal(
                [ParishMessages.PostTitleRequired, ParishMessages.PostDateRequired, ParishMessages.PostCategoryRequired, ParishMessages.PostContentRequired],
                Messages(new PostDTO()));
        }

        /// <summary>A title and a content of white space only count as missing.</summary>
        [Fact]
        public void Add_WhiteSpaceTexts_GiveTheRequiredMessages()
        {
            var input = Form();
            input.Title = "   ";
            input.Content = "\r\n ";

            Assert.Equal([ParishMessages.PostTitleRequired, ParishMessages.PostContentRequired], Messages(input));
        }

        /// <summary>The title and the content at their limits are valid.</summary>
        [Fact]
        public void Add_AtTheLimits_IsValid()
        {
            var input = Form();
            input.Title = new string('a', PostLimits.TitleMaxLength);
            input.Content = new string('a', PostLimits.ContentMaxLength);

            Assert.Empty(Messages(input));
        }

        /// <summary>The title and the content one character above their limits give their own messages, and only those.</summary>
        [Fact]
        public void Add_OneAboveTheLimits_GivesTheirMessages()
        {
            var input = Form();
            input.Title = new string('a', PostLimits.TitleMaxLength + 1);
            input.Content = new string('a', PostLimits.ContentMaxLength + 1);

            Assert.Equal([ParishMessages.PostTitleTooLong, ParishMessages.PostContentTooLong], Messages(input));
        }

        /// <summary>A non-positive category gives the category message only.</summary>
        /// <param name="categoryId">The category.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Add_NonPositiveCategory_GivesTheCategoryMessage(int categoryId)
        {
            var input = Form();
            input.CategoryId = categoryId;

            Assert.Equal([ParishMessages.PostCategoryRequired], Messages(input));
        }

        /// <summary>Twenty distinct tags are valid and twenty-one give the count message once.</summary>
        [Fact]
        public void Add_TagCount_TwentyIsTheEdge()
        {
            var atLimit = Form();
            atLimit.TagIds = [.. Enumerable.Range(1, PostLimits.TagsMax)];
            var overLimit = Form();
            overLimit.TagIds = [.. Enumerable.Range(1, PostLimits.TagsMax + 1)];

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.PostTagsTooMany], Messages(overLimit));
        }

        /// <summary>A missing tag list gives the tag message instead of throwing.</summary>
        [Fact]
        public void Add_NullTags_GivesTheTagMessage()
        {
            var input = Form();
            input.TagIds = null!;

            Assert.Equal([ParishMessages.PostTagInvalid], Messages(input));
        }

        /// <summary>A tag given twice gives the tag message once.</summary>
        [Fact]
        public void Add_DuplicateTag_GivesTheTagMessage()
        {
            var input = Form();
            input.TagIds = [2, 1, 2];

            Assert.Equal([ParishMessages.PostTagInvalid], Messages(input));
        }

        /// <summary>A zero or negative tag gives the tag message once.</summary>
        /// <param name="tagId">The tag.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Add_NonPositiveTag_GivesTheTagMessage(int tagId)
        {
            var input = Form();
            input.TagIds = [1, tagId];

            Assert.Equal([ParishMessages.PostTagInvalid], Messages(input));
        }

        /// <summary>An absolute http or https media link is valid.</summary>
        /// <param name="link">The link.</param>
        [Theory]
        [MemberData(nameof(ValidLinks))]
        public void Add_HttpMediaLink_IsValid(string link)
        {
            var input = Form();
            input.MediaLink = link;

            Assert.Empty(Messages(input));
        }

        /// <summary>A media link that is not an absolute http or https address gives the media link message only.</summary>
        /// <param name="link">The link.</param>
        [Theory]
        [MemberData(nameof(InvalidLinks))]
        public void Add_NotAnHttpMediaLink_GivesTheMediaLinkMessage(string link)
        {
            var input = Form();
            input.MediaLink = link;

            Assert.Equal([ParishMessages.PostMediaLinkInvalid], Messages(input));
        }

        /// <summary>A media link of 250 characters is valid, 251 give the length message only.</summary>
        [Fact]
        public void Add_MediaLinkLength_250IsTheEdge()
        {
            const string prefix = "https://example.com/";
            var atLimit = Form();
            atLimit.MediaLink = prefix + new string('a', PostLimits.MediaLinkMaxLength - prefix.Length);
            var overLimit = Form();
            overLimit.MediaLink = prefix + new string('a', PostLimits.MediaLinkMaxLength - prefix.Length + 1);

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.PostMediaLinkTooLong], Messages(overLimit));
        }

        /// <summary>An image of exactly 2 MB is valid, one byte more gives the size message only.</summary>
        [Fact]
        public void Add_ImageSize_2MbIsTheEdge()
        {
            var atLimit = Form();
            atLimit.Image = Image(length: PostLimits.MaxImageBytes);
            var overLimit = Form();
            overLimit.Image = Image(length: PostLimits.MaxImageBytes + 1);

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.PostImageTooLarge], Messages(overLimit));
        }

        /// <summary>An image name of 255 characters is valid, 256 give the file name message only; a client path is not counted.</summary>
        [Fact]
        public void Add_ImageNameLength_255IsTheEdge()
        {
            var atLimit = Form();
            atLimit.Image = Image(new string('a', PostLimits.OriginalFileNameMaxLength - 4) + ".png");
            var withPath = Form();
            withPath.Image = Image("photos/" + new string('a', PostLimits.OriginalFileNameMaxLength - 4) + ".png");
            var overLimit = Form();
            overLimit.Image = Image(new string('a', PostLimits.OriginalFileNameMaxLength - 3) + ".png");

            Assert.Empty(Messages(atLimit));
            Assert.Empty(Messages(withPath));
            Assert.Equal([ParishMessages.PostImageNameTooLong], Messages(overLimit));
        }

        /// <summary>A JPG, JPEG or PNG image is valid in any case.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(AcceptedNames))]
        public void Add_AcceptedImageExtension_IsValid(string name)
        {
            var input = Form();
            input.Image = Image(name);

            Assert.Empty(Messages(input));
        }

        /// <summary>Any other image extension, or none, gives the image type message only.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(RefusedNames))]
        public void Add_OtherImageExtension_GivesTheImageMessage(string name)
        {
            var input = Form();
            input.Image = Image(name);

            Assert.Equal([ParishMessages.PostImageInvalid], Messages(input));
        }

        /// <summary>The image rules stop at the first failure: an image too large with a wrong extension gives the size message only.</summary>
        [Fact]
        public void Add_ImageRules_StopAtTheFirstFailure()
        {
            var input = Form();
            input.Image = Image("photo.gif", PostLimits.MaxImageBytes + 1);

            Assert.Equal([ParishMessages.PostImageTooLarge], Messages(input));
        }

        #endregion Add form

        #region Edit form

        /// <summary>A complete edit form is valid, with a new image, without one, and with the removal.</summary>
        [Fact]
        public void Update_Valid_IsValid()
        {
            var input = UpdateForm();

            Assert.Empty(Messages(input));
            input.Image = null;
            Assert.Empty(Messages(input));
            input.RemoveImage = true;
            Assert.Empty(Messages(input));
        }

        /// <summary>An edit form without a positive identifier gives the post message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Update_NonPositiveId_GivesThePostMessage(int id)
        {
            var input = UpdateForm();
            input.Id = id;

            Assert.Equal([ParishMessages.PostInvalid], Messages(input));
        }

        /// <summary>An edit form gives the identifier rule first, then every rule of the add form.</summary>
        [Fact]
        public void Update_KeepsTheAddRules()
        {
            var limits = UpdateForm();
            limits.Title = new string('a', PostLimits.TitleMaxLength + 1);
            limits.TagIds = [3, 3];
            limits.MediaLink = "video";
            limits.Content = new string('a', PostLimits.ContentMaxLength + 1);
            limits.Image = Image("photo.gif");

            Assert.Equal(
                [ParishMessages.PostInvalid, ParishMessages.PostTitleRequired, ParishMessages.PostDateRequired, ParishMessages.PostCategoryRequired, ParishMessages.PostContentRequired],
                Messages(new PostUpdateDTO()));
            Assert.Equal(
                [ParishMessages.PostTitleTooLong, ParishMessages.PostTagInvalid, ParishMessages.PostMediaLinkInvalid, ParishMessages.PostContentTooLong, ParishMessages.PostImageInvalid],
                Messages(limits));
        }

        #endregion Edit form

        #region Query

        /// <summary>The known sort columns (postDate, the default, and title) pass in both directions, and so does no sort, with or without the filters.</summary>
        /// <param name="sortBy">The sort column.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("postDate")]
        [InlineData("title")]
        public void Query_KnownSort_IsValid(string? sortBy)
        {
            Assert.Empty(Messages(new PostQueryDTO { SortBy = sortBy }));
            Assert.Empty(Messages(new PostQueryDTO { SortBy = sortBy, SortDescending = true, CategoryId = 3, TagId = 2 }));
        }

        /// <summary>A plain column name outside the whitelist gives the sort message once.</summary>
        /// <param name="sortBy">The sort value.</param>
        [Theory]
        [InlineData("content")]
        [InlineData("likeCount")]
        [InlineData("Title")]
        [InlineData("postdate")]
        public void Query_UnknownColumn_GivesTheSortMessage(string sortBy)
        {
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new PostQueryDTO { SortBy = sortBy }));
        }

        /// <summary>A sort value that is not a plain column name gives the sort message.</summary>
        /// <param name="sortBy">The sort value.</param>
        [Theory]
        [InlineData("title;drop")]
        [InlineData("title desc")]
        public void Query_NotAColumnName_GivesTheSortMessage(string sortBy)
        {
            string[] messages = Messages(new PostQueryDTO { SortBy = sortBy });

            Assert.NotEmpty(messages);
            Assert.All(messages, message => Assert.Equal(ValidationMessages.SortByInvalid, message));
        }

        /// <summary>The query keeps the shared paging and search rules.</summary>
        [Fact]
        public void Query_KeepsThePagingRules()
        {
            Assert.Empty(Messages(new PostQueryDTO { PageSize = Constant.Paging.MaxPageSize, Search = "Ad" }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new PostQueryDTO { PageSize = Constant.Paging.MaxPageSize + 1 }));
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new PostQueryDTO { PageNumber = 0 }));
            Assert.Equal([ValidationMessages.SearchTooLong], Messages(new PostQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }));
        }

        #endregion Query

        #region Comments and reactions

        /// <summary>A comment on a post is valid up to 500 characters; 501 give the length message only.</summary>
        [Fact]
        public void Comment_Length_500IsTheEdge()
        {
            Assert.Empty(Messages(new PostCommentDTO { PostId = 7, Comment = "Amen." }));
            Assert.Empty(Messages(new PostCommentDTO { PostId = 7, Comment = new string('a', PostLimits.CommentMaxLength) }));
            Assert.Equal([ParishMessages.PostCommentTooLong], Messages(new PostCommentDTO { PostId = 7, Comment = new string('a', PostLimits.CommentMaxLength + 1) }));
        }

        /// <summary>An empty comment gives the post and the comment required messages; white space only counts as missing.</summary>
        [Fact]
        public void Comment_Empty_GivesTheRequiredMessages()
        {
            Assert.Equal([ParishMessages.PostInvalid, ParishMessages.PostCommentRequired], Messages(new PostCommentDTO()));
            Assert.Equal([ParishMessages.PostCommentRequired], Messages(new PostCommentDTO { PostId = 7, Comment = "  " }));
        }

        /// <summary>A comment without a positive post gives the post message only.</summary>
        /// <param name="postId">The post.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Comment_NonPositivePost_GivesThePostMessage(int postId)
        {
            Assert.Equal([ParishMessages.PostInvalid], Messages(new PostCommentDTO { PostId = postId, Comment = "Amen." }));
        }

        /// <summary>A comment edit needs a positive comment and keeps the comment rules.</summary>
        /// <param name="id">The comment identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void CommentUpdate_NonPositiveId_GivesTheCommentMessage(int id)
        {
            Assert.Empty(Messages(new PostCommentUpdateDTO { Id = 3, Comment = new string('a', PostLimits.CommentMaxLength) }));
            Assert.Equal([ParishMessages.PostCommentInvalid], Messages(new PostCommentUpdateDTO { Id = id, Comment = "Amen." }));
            Assert.Equal([ParishMessages.PostCommentInvalid, ParishMessages.PostCommentRequired], Messages(new PostCommentUpdateDTO { Id = id }));
            Assert.Equal([ParishMessages.PostCommentTooLong], Messages(new PostCommentUpdateDTO { Id = 3, Comment = new string('a', PostLimits.CommentMaxLength + 1) }));
        }

        /// <summary>A like or a dislike of a positive post is valid; a non-positive post gives the post message only.</summary>
        /// <param name="postId">The post.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Reaction_Post_IsRequired(int postId)
        {
            Assert.Empty(Messages(new PostReactionDTO { PostId = 7, IsLike = true }));
            Assert.Empty(Messages(new PostReactionDTO { PostId = 7, IsLike = false }));
            Assert.Equal([ParishMessages.PostInvalid], Messages(new PostReactionDTO { PostId = postId, IsLike = true }));
        }

        #endregion Comments and reactions

        /// <summary>Rich text with no text left once it is sanitised counts as missing (P67).</summary>
        /// <param name="content">The rich text.</param>
        [Theory]
        [InlineData("<p><br></p>")]
        [InlineData("<p>&nbsp;</p>")]
        [InlineData("<script>alert(1)</script>")]
        public void Content_RichTextWithoutText_GivesTheRequiredMessage(string content)
        {
            var input = Form();
            input.Content = content;

            Assert.Contains(ParishMessages.PostContentRequired, new PostDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }
    }
}
