namespace CatholicConnect.Parish.Application.Tests.Services.Prayer
{
    /// <summary>
    /// Hand-written HTTP handler for the feed tests: answers one fixed body or one fixed status, and records the address asked for.
    /// </summary>
    public sealed class StubReadingPageHandler(string body, HttpStatusCode status): HttpMessageHandler
    {
        /// <summary>Gets the address of the last request.</summary>
        public Uri? LastAddress { get; private set; }

        /// <summary>Answers the fixed response.</summary>
        /// <param name="request">The request.</param>
        /// <param name="cancellationToken">Ignored.</param>
        /// <returns>The fixed response.</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            LastAddress = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    /// <summary>
    /// Tests for <see cref="UsccbReadingFeed"/>: the page of the day is cut into a title and the sections of the Mass, and a page or a website that is not as expected gives null and a log entry.
    /// </summary>
    public class UsccbReadingFeedTests
    {
        private const string Page = """
            <div class="b-lectionary"><h2>Friday of the Second Week of Advent</h2></div>
            <div class="wr-block"><div class="innerblock"><h3 class="name">Reading 1</h3><div class="address"><a href="x">Isaiah 48:17-19</a></div></div>
            <div class="content-body"><p>Thus says the LORD, your redeemer,<br />the Holy One of Israel:</p><p>I, the LORD, your God,</p></div></div>
            <div class="wr-block"><div class="innerblock"><h3 class="name">Responsorial Psalm</h3><div class="address"><a href="x">Psalm 1:1-2, 3, 4 and 6</a></div></div>
            <div class="content-body"><p>R. (Jn 8:12) Whoever follows you, O Lord, will have the light of life.</p><p>Blessed indeed is the man</p></div></div>
            <div class="wr-block"><div class="innerblock"><h3 class="name">Alleluia</h3><div class="address"><a href="x">Luke 3:4, 6</a></div></div>
            <div class="content-body"><p>R. Alleluia, alleluia.</p><p>Prepare the way of the Lord.</p></div></div>
            <div class="wr-block"><div class="innerblock"><h3 class="name">Gospel</h3><div class="address"><a href="x">Matthew 11:16-19</a></div></div>
            <div class="content-body"><p>Jesus said to the crowds:<br />&ldquo;To what shall I compare this generation?&rdquo;</p></div></div>
            """;

        private readonly RecordingLogger<UsccbReadingFeed> _logger = new();

        /// <summary>Builds the feed over a stub handler.</summary>
        /// <param name="handler">The stub.</param>
        /// <returns>The feed.</returns>
        private UsccbReadingFeed Build(StubReadingPageHandler handler)
        {
            return new UsccbReadingFeed(new HttpClient(handler), Options.Create(new ReadingFeedSetting { BaseUrl = "https://bible.example.test/readings/", Translation = "Test translation" }), _logger);
        }

        /// <summary>A normal page gives the title, the address of the day and the sections in Mass order with one verse per line.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Fetch_ParsesTheTitleAndTheSections()
        {
            var handler = new StubReadingPageHandler(Page, HttpStatusCode.OK);

            var day = await Build(handler).FetchAsync("2026-12-11");

            Assert.NotNull(day);
            Assert.Equal("https://bible.example.test/readings/121126.cfm", handler.LastAddress?.ToString());
            Assert.Equal("Friday of the Second Week of Advent", day.Title);
            Assert.Equal("Test translation", day.Translation);
            Assert.Equal([1, 2, 4, 5], day.Sections.Select(section => section.Kind));
            var first = day.Sections[0];
            Assert.Equal("Isaiah 48:17-19", first.Reference);
            Assert.Equal("Thus says the LORD, your redeemer,\nthe Holy One of Israel:\nI, the LORD, your God,", first.Text);
        }

        /// <summary>The psalm response becomes the summary and is not repeated in the text; the acclamation loses its "R." marker.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Fetch_TakesThePsalmResponseOutOfTheText()
        {
            var day = await Build(new StubReadingPageHandler(Page, HttpStatusCode.OK)).FetchAsync("2026-12-11");

            Assert.NotNull(day);
            var psalm = day.Sections.Single(section => section.Kind == (int)ReadingKind.Psalm);
            Assert.Equal("Whoever follows you, O Lord, will have the light of life.", psalm.Summary);
            Assert.Equal("Blessed indeed is the man", psalm.Text);
            Assert.Equal("Alleluia, alleluia.\nPrepare the way of the Lord.", day.Sections.Single(section => section.Kind == (int)ReadingKind.Acclamation).Text);
            Assert.StartsWith("Jesus said to the crowds:\n", day.Sections.Single(section => section.Kind == (int)ReadingKind.Gospel).Text, StringComparison.Ordinal);
        }

        /// <summary>A page without a Gospel is refused and logged.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Fetch_WhenThePageHasNoGospel_AnswersNullAndLogs()
        {
            string withoutGospel = Page[..Page.IndexOf("<div class=\"wr-block\"><div class=\"innerblock\"><h3 class=\"name\">Gospel", StringComparison.Ordinal)];

            var day = await Build(new StubReadingPageHandler(withoutGospel, HttpStatusCode.OK)).FetchAsync("2026-12-11");

            Assert.Null(day);
            Assert.Single(_logger.Entries);
        }

        /// <summary>A website error answers null and is logged, never thrown.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Fetch_WhenTheWebsiteFails_AnswersNullAndLogs()
        {
            var day = await Build(new StubReadingPageHandler("down", HttpStatusCode.ServiceUnavailable)).FetchAsync("2026-12-11");

            Assert.Null(day);
            Assert.Single(_logger.Entries);
        }

        /// <summary>A date that is not yyyy-MM-dd gives null without any request.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task Fetch_WithABadDate_AnswersNullWithoutARequest()
        {
            var handler = new StubReadingPageHandler(Page, HttpStatusCode.OK);

            var day = await Build(handler).FetchAsync("11/12/2026");

            Assert.Null(day);
            Assert.Null(handler.LastAddress);
        }
    }
}
