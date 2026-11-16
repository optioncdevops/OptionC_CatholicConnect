namespace CatholicConnect.Parish.API.Tests.Validators.ConnectCard
{
    /// <summary>
    /// Tests for the connect card validators: a valid add form of each type, edit form, image upload and query pass; every rule gives its catalog message (the
    /// rules stop at the first failure); the type is one of the four card types; the name, link, content and footer pass at their limits and fail one character
    /// above them; the roles are one to twenty distinct positive values; both days are required and Date To is not before Date From; a link is an absolute http
    /// or https address; the type-specific add rules (the link of a Link Card, the content of a Page or Quote Card, the background of every type but the Quote
    /// Card); a given image is at most 2 MB, its name fits 255 characters and it has a JPEG or PNG extension (its bytes are the service's check); the edit form
    /// needs a positive identifier and no background; the image upload needs a positive card and an image; the query sorts by name, dateFrom or type only.
    /// </summary>
    public class ConnectCardValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2];

        /// <summary>Gets identifiers that are not positive.</summary>
        public static TheoryData<int> NonPositive { get; } = [0, -1];

        /// <summary>Gets the four card types.</summary>
        public static TheoryData<byte> Types { get; } = [ConnectCardLimits.PageCardTypeId, ConnectCardLimits.LinkCardTypeId, ConnectCardLimits.QuoteCardTypeId, ConnectCardLimits.GalleryCardTypeId];

        /// <summary>Gets values that are not a card type.</summary>
        public static TheoryData<byte> NotTypes { get; } = [0, 3, 4, 5, 7, 9, 255];

        /// <summary>Gets the image names with an accepted extension, in any case.</summary>
        public static TheoryData<string> AcceptedNames { get; } = ["cover.jpg", "cover.JPG", "cover.jpeg", "cover.JPEG", "cover.png", "cover.Png"];

        /// <summary>Gets the image names without an accepted extension.</summary>
        public static TheoryData<string> RefusedNames { get; } = ["cover.pdf", "cover.gif", "cover.webp", "cover.bmp", "cover", "cover.png.exe"];

        /// <summary>Gets links that are absolute http or https addresses.</summary>
        public static TheoryData<string> ValidLinks { get; } = ["http://www.example.com/index.html", "https://example.com", "https://example.com/path?query=1#top", "HTTPS://EXAMPLE.COM"];

        /// <summary>Gets links that are not absolute http or https addresses.</summary>
        public static TheoryData<string> InvalidLinks { get; } = ["www.example.com", "example", "ftp://example.com/file", "mailto:priest@example.com", "javascript:alert(1)", "file:///C:/secret.txt", "http//example.com"];

        #region Builders

        /// <summary>An uploaded image.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="length">The length the form reports, or null for the length of the content.</param>
        /// <returns>The image.</returns>
        private static FormFile Image(string name = "cover.png", long? length = null)
        {
            return new FormFile(new MemoryStream(_png), 0, length ?? _png.Length, "file", name);
        }

        /// <summary>Fills the shared columns of a connect card form with valid values (no link, content, footer or background).</summary>
        /// <typeparam name="T">The form type.</typeparam>
        /// <param name="input">The form.</param>
        /// <returns>The same form.</returns>
        private static T Fill<T>(T input)
            where T : ConnectCardBaseDTO
        {
            input.Name = "Welcome";
            input.DateFrom = new DateTime(2026, 11, 1);
            input.DateTo = new DateTime(2026, 11, 30);
            input.RoleIds = [4, 5];
            return input;
        }

        /// <summary>A valid add form of a card type, with the fields the type needs.</summary>
        /// <param name="typeId">The card type.</param>
        /// <returns>The form.</returns>
        private static ConnectCardDTO Form(byte typeId = ConnectCardLimits.PageCardTypeId)
        {
            var input = Fill(new ConnectCardDTO { TypeId = typeId });
            switch (typeId)
            {
                case ConnectCardLimits.PageCardTypeId:
                    input.Content = "Welcome home.";
                    input.Background = Image();
                    break;
                case ConnectCardLimits.LinkCardTypeId:
                    input.Link = "https://www.example.com/index.html";
                    input.Background = Image();
                    break;
                case ConnectCardLimits.QuoteCardTypeId:
                    input.Content = "Be not afraid.";
                    input.Footer = "John Paul II";
                    break;
                default:
                    input.Background = Image();
                    break;
            }

            return input;
        }

        /// <summary>A valid edit form without a new background.</summary>
        /// <returns>The form.</returns>
        private static ConnectCardUpdateDTO UpdateForm()
        {
            return Fill(new ConnectCardUpdateDTO { Id = 5 });
        }

        /// <summary>The messages of an add form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(ConnectCardDTO input)
        {
            return [.. new ConnectCardDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of an edit form.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(ConnectCardUpdateDTO input)
        {
            return [.. new ConnectCardUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of an image upload.</summary>
        /// <param name="input">The upload.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(ConnectCardImageDTO input)
        {
            return [.. new ConnectCardImageDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>The messages of a list query.</summary>
        /// <param name="input">The query.</param>
        /// <returns>The messages, in rule order.</returns>
        private static string[] Messages(ConnectCardQueryDTO input)
        {
            return [.. new ConnectCardQueryDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        #endregion Builders

        #region Catalog and limits

        /// <summary>The validator messages are the catalog texts, in Title Case.</summary>
        [Fact]
        public void Messages_AreTheCatalogTexts()
        {
            Assert.Equal("Card Type Is Required.", ParishMessages.ConnectCardTypeRequired);
            Assert.Equal("Card Name Is Required.", ParishMessages.ConnectCardNameRequired);
            Assert.Equal("Card Name Must Be 150 Characters Or Fewer.", ParishMessages.ConnectCardNameTooLong);
            Assert.Equal("Show To Is Required.", ParishMessages.ConnectCardRolesRequired);
            Assert.Equal("At Most 20 Roles Can Be Chosen.", ParishMessages.ConnectCardRolesTooMany);
            Assert.Equal("A Selected Role Is Not Valid.", ParishMessages.ConnectCardRoleInvalid);
            Assert.Equal("Date From Is Required.", ParishMessages.ConnectCardDateFromRequired);
            Assert.Equal("Date To Is Required.", ParishMessages.ConnectCardDateToRequired);
            Assert.Equal("Date To Must Be On Or After Date From.", ParishMessages.ConnectCardDateToBeforeDateFrom);
            Assert.Equal("Link Must Be 250 Characters Or Fewer.", ParishMessages.ConnectCardLinkTooLong);
            Assert.Equal("Please Enter A Valid URL (http://www.example.com/index.html).", ParishMessages.ConnectCardLinkInvalid);
            Assert.Equal("Link Is Required.", ParishMessages.ConnectCardLinkRequired);
            Assert.Equal("Content Must Be 20000 Characters Or Fewer.", ParishMessages.ConnectCardContentTooLong);
            Assert.Equal("Content Is Required.", ParishMessages.ConnectCardContentRequired);
            Assert.Equal("Footer Must Be 50 Characters Or Fewer.", ParishMessages.ConnectCardFooterTooLong);
            Assert.Equal("Background Image Is Required.", ParishMessages.ConnectCardBackgroundRequired);
            Assert.Equal("The Image Must Be 2 MB Or Smaller.", ParishMessages.ConnectCardImageTooLarge);
            Assert.Equal("The File Name Must Be 255 Characters Or Fewer.", ParishMessages.ConnectCardImageNameTooLong);
            Assert.Equal("Choose A JPEG Or PNG Image.", ParishMessages.ConnectCardImageInvalid);
            Assert.Equal("Image Is Required.", ParishMessages.ConnectCardImageRequired);
            Assert.Equal("The Selected Card Is Not Valid.", ParishMessages.ConnectCardInvalid);
        }

        /// <summary>The limits are the card types, the column sizes and the request bounds.</summary>
        [Fact]
        public void Limits_AreTheColumnSizes()
        {
            Assert.Equal(1, ConnectCardLimits.PageCardTypeId);
            Assert.Equal(2, ConnectCardLimits.LinkCardTypeId);
            Assert.Equal(6, ConnectCardLimits.QuoteCardTypeId);
            Assert.Equal(8, ConnectCardLimits.GalleryCardTypeId);
            Assert.Equal(150, ConnectCardLimits.NameMaxLength);
            Assert.Equal(250, ConnectCardLimits.LinkMaxLength);
            Assert.Equal(20000, ConnectCardLimits.ContentMaxLength);
            Assert.Equal(50, ConnectCardLimits.FooterMaxLength);
            Assert.Equal(20, ConnectCardLimits.RolesMax);
            Assert.Equal(10, ConnectCardLimits.MaxImages);
            Assert.Equal(2 * 1024 * 1024, ConnectCardLimits.MaxImageBytes);
            Assert.Equal(255, ConnectCardLimits.OriginalFileNameMaxLength);
            Assert.Equal(100, ConnectCardLimits.StoredFileNameMaxLength);
            Assert.Equal(-1, ConnectCardLimits.UnboundedTextSize);
            string[] sortKeys = [ConnectCardLimits.SortByName, ConnectCardLimits.SortByDateFrom, ConnectCardLimits.SortByType];
            Assert.Equal(["name", "dateFrom", "type"], sortKeys);
        }

        #endregion Catalog and limits

        #region Add form

        /// <summary>A complete add form of each type is valid.</summary>
        /// <param name="typeId">The card type.</param>
        [Theory]
        [MemberData(nameof(Types))]
        public void Add_ValidOfEachType_IsValid(byte typeId)
        {
            Assert.Empty(Messages(Form(typeId)));
        }

        /// <summary>A value that is not one of the four card types gives the type message.</summary>
        /// <param name="typeId">The value.</param>
        [Theory]
        [MemberData(nameof(NotTypes))]
        public void Add_NotACardType_GivesTheTypeMessage(byte typeId)
        {
            var input = Form();
            input.TypeId = typeId;

            Assert.Equal([ParishMessages.ConnectCardTypeRequired], Messages(input));
        }

        /// <summary>An empty add form gives the required message of each required field, in rule order (no type: the background is required).</summary>
        [Fact]
        public void Add_Empty_GivesEveryRequiredMessage()
        {
            Assert.Equal(
                [
                    ParishMessages.ConnectCardTypeRequired, ParishMessages.ConnectCardNameRequired, ParishMessages.ConnectCardRolesRequired,
                    ParishMessages.ConnectCardDateFromRequired, ParishMessages.ConnectCardDateToRequired, ParishMessages.ConnectCardBackgroundRequired
                ],
                Messages(new ConnectCardDTO()));
        }

        /// <summary>The name at its limit is valid, one character above it gives its own message only, white space only counts as missing.</summary>
        [Fact]
        public void Add_NameLength_150IsTheEdge()
        {
            var atLimit = Form();
            atLimit.Name = new string('a', ConnectCardLimits.NameMaxLength);
            var overLimit = Form();
            overLimit.Name = new string('a', ConnectCardLimits.NameMaxLength + 1);
            var blank = Form();
            blank.Name = "  ";

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.ConnectCardNameTooLong], Messages(overLimit));
            Assert.Equal([ParishMessages.ConnectCardNameRequired], Messages(blank));
        }

        /// <summary>No role, or a null list, gives the Show To message only.</summary>
        [Fact]
        public void Add_NoRole_GivesTheRequiredMessage()
        {
            var empty = Form();
            empty.RoleIds = [];
            var missing = Form();
            missing.RoleIds = null!;

            Assert.Equal([ParishMessages.ConnectCardRolesRequired], Messages(empty));
            Assert.Equal([ParishMessages.ConnectCardRolesRequired], Messages(missing));
        }

        /// <summary>Twenty distinct roles are valid and twenty-one give the count message once.</summary>
        [Fact]
        public void Add_RoleCount_TwentyIsTheEdge()
        {
            var atLimit = Form();
            atLimit.RoleIds = [.. Enumerable.Range(1, ConnectCardLimits.RolesMax)];
            var overLimit = Form();
            overLimit.RoleIds = [.. Enumerable.Range(1, ConnectCardLimits.RolesMax + 1)];

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.ConnectCardRolesTooMany], Messages(overLimit));
        }

        /// <summary>A role given twice gives the role message once.</summary>
        [Fact]
        public void Add_DuplicateRole_GivesTheRoleMessage()
        {
            var input = Form();
            input.RoleIds = [4, 5, 4];

            Assert.Equal([ParishMessages.ConnectCardRoleInvalid], Messages(input));
        }

        /// <summary>A zero or negative role gives the role message once.</summary>
        /// <param name="roleId">The role.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Add_NonPositiveRole_GivesTheRoleMessage(int roleId)
        {
            var input = Form();
            input.RoleIds = [4, roleId];

            Assert.Equal([ParishMessages.ConnectCardRoleInvalid], Messages(input));
        }

        /// <summary>Both days are required: without Date From, without Date To, or without both, the required messages only.</summary>
        [Fact]
        public void Add_Days_AreRequired()
        {
            var noFrom = Form();
            noFrom.DateFrom = null;
            var noTo = Form();
            noTo.DateTo = null;
            var none = Form();
            none.DateFrom = null;
            none.DateTo = null;

            Assert.Equal([ParishMessages.ConnectCardDateFromRequired], Messages(noFrom));
            Assert.Equal([ParishMessages.ConnectCardDateToRequired], Messages(noTo));
            Assert.Equal([ParishMessages.ConnectCardDateFromRequired, ParishMessages.ConnectCardDateToRequired], Messages(none));
        }

        /// <summary>Date To before Date From gives its message only, and Date To on Date From is valid.</summary>
        [Fact]
        public void Add_DateOrder_GivesTheOrderMessage()
        {
            var before = Form();
            before.DateTo = before.DateFrom!.Value.AddDays(-1);
            var same = Form();
            same.DateTo = same.DateFrom;

            Assert.Equal([ParishMessages.ConnectCardDateToBeforeDateFrom], Messages(before));
            Assert.Empty(Messages(same));
        }

        /// <summary>An absolute http or https link is valid.</summary>
        /// <param name="link">The link.</param>
        [Theory]
        [MemberData(nameof(ValidLinks))]
        public void Add_HttpLink_IsValid(string link)
        {
            var input = Form(ConnectCardLimits.LinkCardTypeId);
            input.Link = link;

            Assert.Empty(Messages(input));
        }

        /// <summary>A link that is not an absolute http or https address gives the link message only.</summary>
        /// <param name="link">The link.</param>
        [Theory]
        [MemberData(nameof(InvalidLinks))]
        public void Add_NotAnHttpLink_GivesTheLinkMessage(string link)
        {
            var input = Form(ConnectCardLimits.LinkCardTypeId);
            input.Link = link;

            Assert.Equal([ParishMessages.ConnectCardLinkInvalid], Messages(input));
        }

        /// <summary>A link of 250 characters is valid, 251 give the length message only (the rules stop at the first failure).</summary>
        [Fact]
        public void Add_LinkLength_250IsTheEdge()
        {
            const string prefix = "https://example.com/";
            var atLimit = Form(ConnectCardLimits.LinkCardTypeId);
            atLimit.Link = prefix + new string('a', ConnectCardLimits.LinkMaxLength - prefix.Length);
            var overLimit = Form(ConnectCardLimits.LinkCardTypeId);
            overLimit.Link = prefix + new string('a', ConnectCardLimits.LinkMaxLength - prefix.Length + 1);
            var invalidAndLong = Form(ConnectCardLimits.LinkCardTypeId);
            invalidAndLong.Link = new string('a', ConnectCardLimits.LinkMaxLength + 1);

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.ConnectCardLinkTooLong], Messages(overLimit));
            Assert.Equal([ParishMessages.ConnectCardLinkTooLong], Messages(invalidAndLong));
        }

        /// <summary>The content and the footer at their limits are valid, one character above them give their own messages.</summary>
        [Fact]
        public void Add_ContentAndFooterLength_AreTheEdges()
        {
            var atLimit = Form(ConnectCardLimits.QuoteCardTypeId);
            atLimit.Content = new string('a', ConnectCardLimits.ContentMaxLength);
            atLimit.Footer = new string('a', ConnectCardLimits.FooterMaxLength);
            var overLimit = Form(ConnectCardLimits.QuoteCardTypeId);
            overLimit.Content = new string('a', ConnectCardLimits.ContentMaxLength + 1);
            overLimit.Footer = new string('a', ConnectCardLimits.FooterMaxLength + 1);

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.ConnectCardContentTooLong, ParishMessages.ConnectCardFooterTooLong], Messages(overLimit));
        }

        /// <summary>A Link Card needs its link.</summary>
        [Fact]
        public void Add_LinkCardWithoutALink_GivesTheLinkRequiredMessage()
        {
            var input = Form(ConnectCardLimits.LinkCardTypeId);
            input.Link = null;
            var empty = Form(ConnectCardLimits.LinkCardTypeId);
            empty.Link = string.Empty;

            Assert.Equal([ParishMessages.ConnectCardLinkRequired], Messages(input));
            Assert.Equal([ParishMessages.ConnectCardLinkRequired], Messages(empty));
        }

        /// <summary>A Page Card and a Quote Card need their content.</summary>
        /// <param name="typeId">The card type.</param>
        [Theory]
        [InlineData(ConnectCardLimits.PageCardTypeId)]
        [InlineData(ConnectCardLimits.QuoteCardTypeId)]
        public void Add_ContentCardWithoutContent_GivesTheContentRequiredMessage(byte typeId)
        {
            var input = Form(typeId);
            input.Content = null;
            var blank = Form(typeId);
            blank.Content = " ";

            Assert.Equal([ParishMessages.ConnectCardContentRequired], Messages(input));
            Assert.Equal([ParishMessages.ConnectCardContentRequired], Messages(blank));
        }

        /// <summary>A Link Card and a Gallery Card need no content, a Page, Quote and Gallery Card no link.</summary>
        [Fact]
        public void Add_FieldsOfOtherTypes_AreNotRequired()
        {
            Assert.Null(Form(ConnectCardLimits.LinkCardTypeId).Content);
            Assert.Null(Form(ConnectCardLimits.GalleryCardTypeId).Content);
            Assert.Null(Form(ConnectCardLimits.GalleryCardTypeId).Link);
            Assert.Null(Form(ConnectCardLimits.PageCardTypeId).Link);
            Assert.Empty(Messages(Form(ConnectCardLimits.LinkCardTypeId)));
            Assert.Empty(Messages(Form(ConnectCardLimits.GalleryCardTypeId)));
        }

        /// <summary>Every type but the Quote Card needs a background; an empty file counts as none.</summary>
        /// <param name="typeId">The card type.</param>
        [Theory]
        [InlineData(ConnectCardLimits.PageCardTypeId)]
        [InlineData(ConnectCardLimits.LinkCardTypeId)]
        [InlineData(ConnectCardLimits.GalleryCardTypeId)]
        public void Add_NoBackground_GivesTheBackgroundRequiredMessage(byte typeId)
        {
            var missing = Form(typeId);
            missing.Background = null;
            var empty = Form(typeId);
            empty.Background = new FormFile(new MemoryStream([]), 0, 0, "file", "cover.png");

            Assert.Equal([ParishMessages.ConnectCardBackgroundRequired], Messages(missing));
            Assert.Equal([ParishMessages.ConnectCardBackgroundRequired], Messages(empty));
        }

        /// <summary>A Quote Card is valid without a background and with one.</summary>
        [Fact]
        public void Add_QuoteCard_BackgroundIsOptional()
        {
            var without = Form(ConnectCardLimits.QuoteCardTypeId);
            var with = Form(ConnectCardLimits.QuoteCardTypeId);
            with.Background = Image("quote.jpg");

            Assert.Null(without.Background);
            Assert.Empty(Messages(without));
            Assert.Empty(Messages(with));
        }

        /// <summary>A background of exactly 2 MB is valid, one byte more gives the size message only.</summary>
        [Fact]
        public void Add_BackgroundSize_2MbIsTheEdge()
        {
            var atLimit = Form();
            atLimit.Background = Image(length: ConnectCardLimits.MaxImageBytes);
            var overLimit = Form();
            overLimit.Background = Image(length: ConnectCardLimits.MaxImageBytes + 1);

            Assert.Empty(Messages(atLimit));
            Assert.Equal([ParishMessages.ConnectCardImageTooLarge], Messages(overLimit));
        }

        /// <summary>A background name of 255 characters is valid, 256 give the file name message only; a client path is not counted.</summary>
        [Fact]
        public void Add_BackgroundNameLength_255IsTheEdge()
        {
            var atLimit = Form();
            atLimit.Background = Image(new string('a', ConnectCardLimits.OriginalFileNameMaxLength - 4) + ".png");
            var withPath = Form();
            withPath.Background = Image("photos/" + new string('a', ConnectCardLimits.OriginalFileNameMaxLength - 4) + ".png");
            var overLimit = Form();
            overLimit.Background = Image(new string('a', ConnectCardLimits.OriginalFileNameMaxLength - 3) + ".png");

            Assert.Empty(Messages(atLimit));
            Assert.Empty(Messages(withPath));
            Assert.Equal([ParishMessages.ConnectCardImageNameTooLong], Messages(overLimit));
        }

        /// <summary>A JPG, JPEG or PNG background is valid in any case.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(AcceptedNames))]
        public void Add_AcceptedBackgroundExtension_IsValid(string name)
        {
            var input = Form();
            input.Background = Image(name);

            Assert.Empty(Messages(input));
        }

        /// <summary>Any other background extension, or none, gives the image type message only.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(RefusedNames))]
        public void Add_OtherBackgroundExtension_GivesTheImageMessage(string name)
        {
            var input = Form();
            input.Background = Image(name);

            Assert.Equal([ParishMessages.ConnectCardImageInvalid], Messages(input));
        }

        #endregion Add form

        #region Edit form

        /// <summary>A complete edit form is valid without a background, with a new one, with the removal and with a background the type does not use.</summary>
        [Fact]
        public void Update_Valid_IsValid()
        {
            var input = UpdateForm();

            Assert.Empty(Messages(input));
            input.Background = Image("new.jpg");
            Assert.Empty(Messages(input));
            input.Background = null;
            input.RemoveBackground = true;
            Assert.Empty(Messages(input));
        }

        /// <summary>The edit form does not check the fields of the type: the type is the row's and the procedure answers -6.</summary>
        [Fact]
        public void Update_TypeFields_AreNotChecked()
        {
            var input = UpdateForm();
            input.Link = null;
            input.Content = null;
            input.Background = null;

            Assert.Empty(Messages(input));
        }

        /// <summary>An edit form without a positive identifier gives the card message only.</summary>
        /// <param name="id">The identifier.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Update_NonPositiveId_GivesTheCardMessage(int id)
        {
            var input = UpdateForm();
            input.Id = id;

            Assert.Equal([ParishMessages.ConnectCardInvalid], Messages(input));
        }

        /// <summary>An edit form gives the identifier rule first, then every shared rule.</summary>
        [Fact]
        public void Update_KeepsTheSharedRules()
        {
            var limits = UpdateForm();
            limits.Name = new string('a', ConnectCardLimits.NameMaxLength + 1);
            limits.RoleIds = [4, 4];
            limits.DateTo = limits.DateFrom!.Value.AddDays(-1);
            limits.Link = "www.example.com";
            limits.Footer = new string('a', ConnectCardLimits.FooterMaxLength + 1);
            limits.Background = Image("cover.gif");

            Assert.Equal(
                [
                    ParishMessages.ConnectCardInvalid, ParishMessages.ConnectCardNameRequired, ParishMessages.ConnectCardRolesRequired,
                    ParishMessages.ConnectCardDateFromRequired, ParishMessages.ConnectCardDateToRequired
                ],
                Messages(new ConnectCardUpdateDTO()));
            Assert.Equal(
                [
                    ParishMessages.ConnectCardNameTooLong, ParishMessages.ConnectCardRoleInvalid, ParishMessages.ConnectCardDateToBeforeDateFrom,
                    ParishMessages.ConnectCardLinkInvalid, ParishMessages.ConnectCardFooterTooLong, ParishMessages.ConnectCardImageInvalid
                ],
                Messages(limits));
        }

        #endregion Edit form

        #region Image upload

        /// <summary>An image upload with a positive card and an accepted image is valid.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(AcceptedNames))]
        public void Image_Valid_IsValid(string name)
        {
            Assert.Empty(Messages(new ConnectCardImageDTO { CardId = 5, File = Image(name) }));
        }

        /// <summary>An empty upload gives the card and the image required messages.</summary>
        [Fact]
        public void Image_Empty_GivesTheRequiredMessages()
        {
            Assert.Equal([ParishMessages.ConnectCardInvalid, ParishMessages.ConnectCardImageRequired], Messages(new ConnectCardImageDTO()));
            Assert.Equal([ParishMessages.ConnectCardImageRequired], Messages(new ConnectCardImageDTO { CardId = 5, File = new FormFile(new MemoryStream([]), 0, 0, "file", "cover.png") }));
        }

        /// <summary>A non-positive card gives the card message only.</summary>
        /// <param name="cardId">The card.</param>
        [Theory]
        [MemberData(nameof(NonPositive))]
        public void Image_NonPositiveCard_GivesTheCardMessage(int cardId)
        {
            Assert.Equal([ParishMessages.ConnectCardInvalid], Messages(new ConnectCardImageDTO { CardId = cardId, File = Image() }));
        }

        /// <summary>The image size, name and extension rules give their own messages, and stop at the first failure.</summary>
        [Fact]
        public void Image_FileRules_GiveTheirMessages()
        {
            Assert.Empty(Messages(new ConnectCardImageDTO { CardId = 5, File = Image(length: ConnectCardLimits.MaxImageBytes) }));
            Assert.Equal([ParishMessages.ConnectCardImageTooLarge], Messages(new ConnectCardImageDTO { CardId = 5, File = Image(length: ConnectCardLimits.MaxImageBytes + 1) }));
            Assert.Equal([ParishMessages.ConnectCardImageTooLarge], Messages(new ConnectCardImageDTO { CardId = 5, File = Image("cover.gif", ConnectCardLimits.MaxImageBytes + 1) }));
            Assert.Equal([ParishMessages.ConnectCardImageNameTooLong], Messages(new ConnectCardImageDTO { CardId = 5, File = Image(new string('a', ConnectCardLimits.OriginalFileNameMaxLength) + ".png") }));
            Assert.Empty(Messages(new ConnectCardImageDTO { CardId = 5, File = Image(new string('a', ConnectCardLimits.OriginalFileNameMaxLength - 4) + ".png") }));
        }

        /// <summary>Any other image extension, or none, gives the image type message only.</summary>
        /// <param name="name">The file name.</param>
        [Theory]
        [MemberData(nameof(RefusedNames))]
        public void Image_OtherExtension_GivesTheImageMessage(string name)
        {
            Assert.Equal([ParishMessages.ConnectCardImageInvalid], Messages(new ConnectCardImageDTO { CardId = 5, File = Image(name) }));
        }

        #endregion Image upload

        #region Query

        /// <summary>The known sort columns (name, the default, dateFrom and type) pass in both directions, and so does no sort, with or without a type filter.</summary>
        /// <param name="sortBy">The sort column.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("name")]
        [InlineData("dateFrom")]
        [InlineData("type")]
        public void Query_KnownSort_IsValid(string? sortBy)
        {
            Assert.Empty(Messages(new ConnectCardQueryDTO { SortBy = sortBy }));
            Assert.Empty(Messages(new ConnectCardQueryDTO { SortBy = sortBy, SortDescending = true, TypeId = ConnectCardLimits.QuoteCardTypeId }));
        }

        /// <summary>A plain column name outside the whitelist gives the sort message once.</summary>
        /// <param name="sortBy">The sort value.</param>
        [Theory]
        [InlineData("dateTo")]
        [InlineData("typeId")]
        [InlineData("Name")]
        [InlineData("showTo")]
        public void Query_UnknownColumn_GivesTheSortMessage(string sortBy)
        {
            Assert.Equal([ValidationMessages.SortByInvalid], Messages(new ConnectCardQueryDTO { SortBy = sortBy }));
        }

        /// <summary>A sort value that is not a plain column name gives the sort message.</summary>
        /// <param name="sortBy">The sort value.</param>
        [Theory]
        [InlineData("name;drop")]
        [InlineData("name desc")]
        public void Query_NotAColumnName_GivesTheSortMessage(string sortBy)
        {
            string[] messages = Messages(new ConnectCardQueryDTO { SortBy = sortBy });

            Assert.NotEmpty(messages);
            Assert.All(messages, message => Assert.Equal(ValidationMessages.SortByInvalid, message));
        }

        /// <summary>The query keeps the shared paging and search rules.</summary>
        [Fact]
        public void Query_KeepsThePagingRules()
        {
            Assert.Empty(Messages(new ConnectCardQueryDTO { PageSize = Constant.Paging.MaxPageSize, Search = "We" }));
            Assert.Equal([ValidationMessages.PageSizeInvalid], Messages(new ConnectCardQueryDTO { PageSize = 0 }));
            Assert.Equal([ValidationMessages.PageNumberInvalid], Messages(new ConnectCardQueryDTO { PageNumber = 0 }));
            Assert.Equal([ValidationMessages.SearchTooLong], Messages(new ConnectCardQueryDTO { Search = new string('a', Constant.Paging.MaxSearchLength + 1) }));
        }

        #endregion Query

        /// <summary>A Page Card whose rich text has no text left once it is sanitised counts as missing (P67).</summary>
        /// <param name="content">The rich text.</param>
        [Theory]
        [InlineData("<p><br></p>")]
        [InlineData("<p>&nbsp;</p>")]
        [InlineData("<script>alert(1)</script>")]
        public void Content_RichTextWithoutTextOnAPageCard_GivesTheRequiredMessage(string content)
        {
            var input = Form();
            input.Content = content;

            Assert.Contains(ParishMessages.ConnectCardContentRequired, new ConnectCardDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }
    }
}
