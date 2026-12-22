namespace CatholicConnect.Diocese.API.Tests.Validators.News
{
    /// <summary>
    /// Tests for the Diocese-only News validators (<see cref="DioceseNewsDTOValidator"/>, <see cref="DioceseNewsUpdateDTOValidator"/>): a title with HTML markup is refused on add and update, and a
    /// new news item that would already be expired is refused on add only. The shared rules are covered by the DPCommon tests; these tests check only the Diocese messages.
    /// </summary>
    public class DioceseNewsValidatorTests
    {
        private static readonly UserContextData _diocese = new() { UserId = 5, DioceseId = 1, ParishId = 0, RoleId = 1 };

        /// <summary>
        /// Builds a form whose title and dates pass the Diocese rules.
        /// </summary>
        /// <returns>The form.</returns>
        private static T Form<T>() where T : NewsDTO, new()
        {
            var now = DateTimeOffset.UtcNow;
            return new T { Title = "Title", PublishAt = now, ExpiresAt = now.AddDays(1) };
        }

        /// <summary>
        /// Validates an add form with the Diocese validator.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The error messages.</returns>
        private static List<string> AddErrors(NewsDTO input)
        {
            return [.. new DioceseNewsDTOValidator(_diocese).Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>
        /// Validates an edit form with the Diocese validator.
        /// </summary>
        /// <param name="input">The form.</param>
        /// <returns>The error messages.</returns>
        private static List<string> UpdateErrors(NewsUpdateDTO input)
        {
            return [.. new DioceseNewsUpdateDTOValidator(_diocese).Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Add_PlainTitleAndFutureExpiry_HasNoDioceseError()
        {
            var errors = AddErrors(Form<NewsDTO>());
            Assert.DoesNotContain(DioceseMessages.TitleHasMarkup, errors);
            Assert.DoesNotContain(DioceseMessages.ExpiresAtInPast, errors);
        }

        [Theory]
        [InlineData("<b>Title</b>")]
        [InlineData("Title <script>alert(1)</script>")]
        [InlineData("<!-- x -->Title")]
        public void Add_TitleWithMarkup_IsRefused(string title)
        {
            var input = Form<NewsDTO>();
            input.Title = title;
            Assert.Contains(DioceseMessages.TitleHasMarkup, AddErrors(input));
        }

        [Fact]
        public void Add_TitleWithLessThanSign_IsAccepted()
        {
            var input = Form<NewsDTO>();
            input.Title = "Ages 5 < 10 & Up";
            Assert.DoesNotContain(DioceseMessages.TitleHasMarkup, AddErrors(input));
        }

        [Fact]
        public void Add_ExpiryInThePast_IsRefused()
        {
            var input = Form<NewsDTO>();
            input.PublishAt = DateTimeOffset.UtcNow.AddDays(-10);
            input.ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1);
            Assert.Contains(DioceseMessages.ExpiresAtInPast, AddErrors(input));
        }

        [Fact]
        public void Add_NoExpiry_IsAccepted()
        {
            var input = Form<NewsDTO>();
            input.ExpiresAt = null;
            Assert.DoesNotContain(DioceseMessages.ExpiresAtInPast, AddErrors(input));
        }

        [Fact]
        public void Update_TitleWithMarkup_IsRefused()
        {
            var input = Form<NewsUpdateDTO>();
            input.Title = "<i>Title</i>";
            Assert.Contains(DioceseMessages.TitleHasMarkup, UpdateErrors(input));
        }

        [Fact]
        public void Update_ExpiryInThePast_IsNotRefused()
        {
            var input = Form<NewsUpdateDTO>();
            input.PublishAt = DateTimeOffset.UtcNow.AddDays(-10);
            input.ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1);
            Assert.DoesNotContain(DioceseMessages.ExpiresAtInPast, UpdateErrors(input));
        }
    }
}