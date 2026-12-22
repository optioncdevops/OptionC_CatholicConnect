namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for the rich-text conversions of <see cref="ConversionHelper"/> (owner decision P67): the allow-list of tags, attributes and link schemes, the
    /// removal of scripts, event attributes, styles and javascript: links, and the "holds text" rule of the required fields.
    /// </summary>
    public class ConversionHelperRichTextTests
    {
        [Theory]
        [InlineData("<b>bold</b>")]
        [InlineData("Title</p>")]
        [InlineData("<img src=x onerror=alert(1)>")]
        [InlineData("a < br/>")]
        [InlineData("Hidden <!-- note -->")]
        public void HasMarkup_TagOrComment_IsTrue(string text)
        {
            Assert.True(ConversionHelper.HasMarkup(text));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Grades < 5 & > 2")]
        [InlineData("Mass at 9 <> 10")]
        [InlineData("é ñ 中文 😀")]
        public void HasMarkup_PlainText_IsFalse(string? text)
        {
            Assert.False(ConversionHelper.HasMarkup(text));
        }

        [Fact]
        public void ToSafeRichText_AllowedFormatting_IsKept()
        {
            const string html = "<h2>Mass</h2><p>At <strong>nine</strong>, <em>bring</em> <u>a</u> friend.</p><ul><li>One</li></ul><ol><li>Two</li></ol><blockquote>Peace</blockquote><p>Line<br>break</p>";

            Assert.Equal(html, ConversionHelper.ToSafeRichText(html));
        }

        [Fact]
        public void ToSafeRichText_ScriptAndItsContent_AreRemoved()
        {
            Assert.Equal("<p>Hello</p>", ConversionHelper.ToSafeRichText("<p>Hello<script>alert('x')</script></p>"));
        }

        [Fact]
        public void ToSafeRichText_EventStyleAndClassAttributes_AreRemoved()
        {
            Assert.Equal("<p>Hello</p>", ConversionHelper.ToSafeRichText("<p onclick=\"steal()\" style=\"color:red\" class=\"big\">Hello</p>"));
        }

        [Fact]
        public void ToSafeRichText_HttpsLink_KeepsItsAddress()
        {
            Assert.Equal("<a href=\"https://example.org/parish\">Site</a>", ConversionHelper.ToSafeRichText("<a href=\"https://example.org/parish\" target=\"_blank\">Site</a>"));
        }

        [Theory]
        [InlineData("<a href=\"javascript:alert(1)\">Click</a>")]
        [InlineData("<a href=\"data:text/html;base64,PHNjcmlwdD4=\">Click</a>")]
        public void ToSafeRichText_UnsafeLinkScheme_LosesItsAddress(string html)
        {
            string? safe = ConversionHelper.ToSafeRichText(html);

            Assert.Equal("<a>Click</a>", safe);
        }

        [Theory]
        [InlineData("<img src=\"x\" onerror=\"alert(1)\"><p>Text</p>", "<p>Text</p>")]
        [InlineData("<iframe src=\"https://evil\"></iframe><p>Text</p>", "<p>Text</p>")]
        [InlineData("<table><tr><td>Cell</td></tr></table>", "Cell")]
        [InlineData("<div><span>Kept text</span></div>", "Kept text")]
        public void ToSafeRichText_TagOutsideTheAllowList_IsRemoved(string html, string expected)
        {
            Assert.Equal(expected, ConversionHelper.ToSafeRichText(html));
        }

        [Fact]
        public void ToSafeRichText_PlainText_IsKeptEncoded()
        {
            Assert.Equal("3 &lt; 5 &amp; fine", ConversionHelper.ToSafeRichText("3 < 5 & fine"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("<p><br></p>")]
        [InlineData("<p>&nbsp;</p>")]
        [InlineData("<script>alert('x')</script>")]
        public void ToSafeRichText_NoTextLeft_ReturnsNull(string? html)
        {
            Assert.Null(ConversionHelper.ToSafeRichText(html));
        }

        [Theory]
        [InlineData("<p>Hi</p>", true)]
        [InlineData("Plain", true)]
        [InlineData("<p><br></p>", false)]
        [InlineData("<p>&nbsp;</p>", false)]
        [InlineData(null, false)]
        [InlineData(" ", false)]
        public void RichTextHasText_Html_TellsWhetherTextIsLeft(string? html, bool expected)
        {
            Assert.Equal(expected, ConversionHelper.RichTextHasText(html));
        }

        [Theory]
        [InlineData("<p>Peace  be</p><p>with&nbsp;you</p>", "Peace be with you")]
        [InlineData("Plain text", "Plain text")]
        [InlineData("<p><br></p>", "")]
        [InlineData(null, "")]
        public void RichTextToText_Html_ReturnsTheVisibleTextOnOneLine(string? html, string expected)
        {
            Assert.Equal(expected, ConversionHelper.RichTextToText(html));
        }

        [Fact]
        public void RichTextSanitizer_AllowLists_AreTheEditorTools()
        {
            Assert.Equal(["p", "br", "h1", "h2", "h3", "strong", "b", "em", "i", "u", "ul", "ol", "li", "blockquote", "a"], ConversionHelper.RichTextTags);
            Assert.Equal(["href"], ConversionHelper.RichTextAttributes);
            Assert.Equal(["http", "https", "mailto"], ConversionHelper.RichTextSchemes);
        }

        [Theory]
        [InlineData(null, "")]
        [InlineData("", "")]
        [InlineData("   \n  ", "")]
        [InlineData("One line", "<p>One line</p>")]
        [InlineData("  First  \n\n\n Second \r\nThird", "<p>First</p><p>Second</p><p>Third</p>")]
        [InlineData("A & B <b>bold</b>", "<p>A &amp; B &lt;b&gt;bold&lt;/b&gt;</p>")]
        [InlineData("<script>alert('x')</script>", "<p>&lt;script&gt;alert(&#39;x&#39;)&lt;/script&gt;</p>")]
        public void PlainTextToRichText_Text_BecomesEncodedParagraphs(string? text, string expected)
        {
            Assert.Equal(expected, ConversionHelper.PlainTextToRichText(text));
        }

        [Fact]
        public void PlainTextToRichText_Result_SurvivesTheSanitiserUnchanged()
        {
            string html = ConversionHelper.PlainTextToRichText("Mass at 5 pm\n<img src=x onerror=alert(1)>\njavascript:alert(1)");

            Assert.Equal(html, ConversionHelper.ToSafeRichText(html));
            Assert.DoesNotContain("<img", html, StringComparison.Ordinal);
        }

        [Fact]
        public void RichTextLength_CountsTheTextWithoutTagsAndEntitiesAsOneCharacter()
        {
            Assert.Equal(0, ConversionHelper.RichTextLength(null));
            Assert.Equal(0, ConversionHelper.RichTextLength(string.Empty));
            Assert.Equal(4, ConversionHelper.RichTextLength("<p><strong>a</strong> &lt;&amp;</p>"));
        }
    }
}
