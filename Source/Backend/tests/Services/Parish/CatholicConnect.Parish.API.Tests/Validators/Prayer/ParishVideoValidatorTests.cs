namespace CatholicConnect.Parish.API.Tests.Validators.Prayer
{
    /// <summary>
    /// Tests for the video validators: the kind, the title, the texts and address, the duration, the published date and the sort whitelist.
    /// </summary>
    public class ParishVideoValidatorTests
    {
        /// <summary>Creates a valid video.</summary>
        /// <returns>The video.</returns>
        private static ParishVideoDTO Valid()
        {
            return new ParishVideoDTO { Kind = 1, Title = "Homily", Category = "Sacraments", PublishedOn = new DateTime(2026, 12, 6) };
        }

        /// <summary>A complete video passes, new or changed.</summary>
        [Fact]
        public void ACompleteVideo_Passes()
        {
            var validator = new ParishVideoDTOValidator();
            var formation = Valid();
            formation.Kind = 2;
            formation.Id = 3;

            Assert.True(validator.Validate(Valid()).IsValid);
            Assert.True(validator.Validate(formation).IsValid);
        }

        /// <summary>A video without a category is refused with the required message.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void AMissingCategory_IsRefused(string? category)
        {
            var input = Valid();
            input.Category = category;

            Assert.Equal([ParishMessages.VideoCategoryRequired], new ParishVideoDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>A negative identifier is refused with the not-found message.</summary>
        [Fact]
        public void ANegativeId_IsRefused()
        {
            var input = Valid();
            input.Id = -1;

            Assert.Equal([ParishMessages.ParishVideoNotFound], new ParishVideoDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The kind is a homily or a formation video.</summary>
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

            Assert.Equal(valid, new ParishVideoDTOValidator().Validate(input).IsValid);
        }

        /// <summary>The title is required and bounded.</summary>
        [Fact]
        public void Title_IsRequiredAndBounded()
        {
            var validator = new ParishVideoDTOValidator();
            var empty = Valid();
            empty.Title = string.Empty;
            var tooLong = Valid();
            tooLong.Title = new string('a', PrayerContentLimits.TitleMaxLength + 1);

            Assert.Equal([ParishMessages.ContentTitleRequired], validator.Validate(empty).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.ContentTitleTooLong], validator.Validate(tooLong).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The subtitle, the category and the address are bounded by their columns.</summary>
        [Fact]
        public void TextsAndAddress_AreBoundedByTheirColumns()
        {
            var input = Valid();
            input.Subtitle = new string('a', PrayerContentLimits.SubtitleMaxLength + 1);
            input.Category = new string('a', PrayerContentLimits.TagMaxLength + 1);
            input.VideoUrl = new string('a', PrayerContentLimits.UrlMaxLength + 1);

            Assert.Equal([ParishMessages.ContentSubtitleTooLong, ParishMessages.ContentTagTooLong, ParishMessages.ContentUrlTooLong], new ParishVideoDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage));
        }

        /// <summary>The duration is not negative and the published date is required.</summary>
        [Fact]
        public void DurationAndPublishedDate_AreChecked()
        {
            var validator = new ParishVideoDTOValidator();
            var negative = Valid();
            negative.DurationSeconds = -1;
            var noDate = Valid();
            noDate.PublishedOn = null;
            var zero = Valid();
            zero.DurationSeconds = 0;

            Assert.Equal([ParishMessages.VideoDurationInvalid], validator.Validate(negative).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.VideoPublishedRequired], validator.Validate(noDate).Errors.Select(error => error.ErrorMessage));
            Assert.True(validator.Validate(zero).IsValid);
        }

        /// <summary>The video address must be an http or https web address.</summary>
        [Fact]
        public void VideoAddress_AcceptsWebAddressesOnly()
        {
            var validator = new ParishVideoDTOValidator();
            var script = Valid();
            script.VideoUrl = "javascript:alert(1)";
            var web = Valid();
            web.VideoUrl = "https://youtu.be/abc";

            Assert.Equal([ParishMessages.VideoLinkInvalid], validator.Validate(script).Errors.Select(error => error.ErrorMessage));
            Assert.True(validator.Validate(web).IsValid);
        }

        /// <summary>The list sorts by the whitelist or by nothing.</summary>
        [Fact]
        public void Query_SortsByTheWhitelistOnly()
        {
            var validator = new ParishVideoQueryDTOValidator();

            Assert.True(validator.Validate(new ParishVideoQueryDTO()).IsValid);
            Assert.True(validator.Validate(new ParishVideoQueryDTO { SortBy = PrayerContentLimits.SortByPublishedOn }).IsValid);
            Assert.True(validator.Validate(new ParishVideoQueryDTO { SortBy = PrayerContentLimits.SortByKind }).IsValid);
            Assert.Equal([ValidationMessages.SortByInvalid], validator.Validate(new ParishVideoQueryDTO { SortBy = "Subtitle" }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
