namespace CatholicConnect.Event.Application.Tests.Services.Badge
{
    /// <summary>
    /// Tests for <see cref="BadgeHtmlBuilder"/> (decision P6-9): one badge per person, every placeholder occurrence replaced, every value HTML-encoded (no markup or
    /// placeholder injection), line breaks kept, no script, the colour, size and alignment taken only from validated values, and the background only as a PNG or JPEG
    /// data URI.
    /// </summary>
    public class BadgeHtmlBuilderTests
    {
        private static BadgePrintData Data(string body = "[NAME]", params BadgePrintPersonResult[] people)
        {
            return new BadgePrintData
            {
                Header = new BadgePrintHeaderResult { EventName = "Parish Feast", Location = "Main Hall", BodyText = body, TextColor = "#1A2B3C", FontSize = 24, Alignment = BadgeLimits.AlignmentCenter },
                People = people.Length > 0 ? [.. people] : [new BadgePrintPersonResult { Key = "A1", Name = "Mary Jones", Role = "Participant" }]
            };
        }

        [Fact]
        public void BuildDocument_EveryPlaceholder_IsReplacedEveryTime()
        {
            string html = new BadgeHtmlBuilder().BuildDocument(Data("[NAME] [NAME]\n[EVENTNAME] at [LOCATION] - [USERROLE]"), null);

            Assert.Contains("Mary Jones Mary Jones<br />Parish Feast at Main Hall - Participant", html, StringComparison.Ordinal);
            Assert.DoesNotContain("[NAME]", html, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildDocument_PlaceholderInAnyCase_IsReplaced()
        {
            string html = new BadgeHtmlBuilder().BuildDocument(Data("[name] - [Userrole] at [EventName]"), null);

            Assert.Contains("Mary Jones - Participant at Parish Feast", html, StringComparison.Ordinal);
            Assert.DoesNotContain("[name]", html, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildDocument_OneBadgePerPerson_InTheGivenOrder()
        {
            string html = new BadgeHtmlBuilder().BuildDocument(Data("[NAME]", new BadgePrintPersonResult { Name = "Ann" }, new BadgePrintPersonResult { Name = "Bob" }, new BadgePrintPersonResult { Name = "Cy" }), null);

            Assert.Equal(3, html.Split("<div class=\"badge\">").Length - 1);
            Assert.True(html.IndexOf("Ann", StringComparison.Ordinal) < html.IndexOf("Bob", StringComparison.Ordinal));
            Assert.True(html.IndexOf("Bob", StringComparison.Ordinal) < html.IndexOf("Cy", StringComparison.Ordinal));
        }

        [Fact]
        public void BuildDocument_MarkupInValuesAndText_IsEncodedAndHasNoScript()
        {
            var data = Data("<b>[NAME]</b>", new BadgePrintPersonResult { Name = "<script>alert(1)</script>", Role = "\"Speaker\"" });
            data.Header.EventName = "<img src=x onerror=alert(1)>";

            string html = new BadgeHtmlBuilder().BuildDocument(data, null);

            Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
            Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html, StringComparison.Ordinal);
            Assert.Contains("default-src 'none'", html, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildDocument_PlaceholderInsideAValue_IsNotReplacedAgain()
        {
            var data = Data("[NAME] [USERROLE]", new BadgePrintPersonResult { Name = "[USERROLE]", Role = "Participant" });

            string html = new BadgeHtmlBuilder().BuildDocument(data, null);

            Assert.Contains("[USERROLE] Participant", html, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildDocument_ValidStyle_IsUsed()
        {
            var data = Data();
            data.Header.Alignment = BadgeLimits.AlignmentRight;

            string html = new BadgeHtmlBuilder().BuildDocument(data, null);

            Assert.Contains("color:#1A2B3C;font-size:24pt;text-align:right;align-items:flex-end;", html, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildDocument_InvalidStyle_FallsBackToSafeValues()
        {
            var data = Data();
            data.Header.TextColor = "red;background:url(http://x)";
            data.Header.FontSize = 400;
            data.Header.Alignment = 9;

            string html = new BadgeHtmlBuilder().BuildDocument(data, null);

            Assert.Contains($"color:{BadgeLimits.DefaultColor};font-size:{BadgeLimits.FontSizeMax}pt;text-align:center;", html, StringComparison.Ordinal);
            Assert.DoesNotContain("http://x", html, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildDocument_PngBackground_IsADataUri()
        {
            byte[] png = [0x89, 0x50, 0x4E, 0x47];

            string html = new BadgeHtmlBuilder().BuildDocument(Data(), new FileDownloadResult { Content = png, ContentType = EventFilePaths.PngContentType });

            Assert.Contains($"background-image:url(data:image/png;base64,{Convert.ToBase64String(png)})", html, StringComparison.Ordinal);
        }

        [Fact]
        public void BuildDocument_BackgroundOfAnotherType_IsLeftOut()
        {
            string html = new BadgeHtmlBuilder().BuildDocument(Data(), new FileDownloadResult { Content = "<svg/>"u8.ToArray(), ContentType = "image/svg+xml" });

            Assert.DoesNotContain("background-image", html, StringComparison.Ordinal);
        }
    }
}
