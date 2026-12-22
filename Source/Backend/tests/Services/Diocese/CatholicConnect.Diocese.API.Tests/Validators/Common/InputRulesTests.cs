namespace CatholicConnect.Diocese.API.Tests.Validators.Common
{
    /// <summary>
    /// Tests for <see cref="InputRules"/>: the shared checks of a phone number, a city name, a website address and HTML in plain text.
    /// </summary>
    public class InputRulesTests
    {
        /// <summary>
        /// A number that can exist in the North American numbering plan passes, whatever its formatting, with or without the country code 1.
        /// </summary>
        /// <param name="value">The typed number.</param>
        [Theory]
        [InlineData("(415) 555-2671")]
        [InlineData("415-555-2671")]
        [InlineData("415.555.2671")]
        [InlineData("4155552671")]
        [InlineData("+1 415-555-2671")]
        [InlineData("1 (415) 555-2671")]
        [InlineData("(212) 555-0100")]
        public void IsUsPhoneNumber_PossibleNumber_IsTrue(string value)
        {
            Assert.True(InputRules.IsUsPhoneNumber(value));
        }

        /// <summary>
        /// An impossible number is refused: all zeros, an area code or exchange that starts with 0 or 1, a service code, a wrong length, letters or another country's code.
        /// </summary>
        /// <param name="value">The typed number.</param>
        [Theory]
        [InlineData("(000) 000-0000")]
        [InlineData("(123) 456-7890")]
        [InlineData("(415) 055-2671")]
        [InlineData("(415) 155-2671")]
        [InlineData("(911) 555-2671")]
        [InlineData("(415) 911-2671")]
        [InlineData("(415) 555-267")]
        [InlineData("(415) 555-26712")]
        [InlineData("1")]
        [InlineData("1234567890123456")]
        [InlineData("(415) 555-CALL")]
        [InlineData("+44 20 7946 0958")]
        public void IsUsPhoneNumber_ImpossibleNumber_IsFalse(string value)
        {
            Assert.False(InputRules.IsUsPhoneNumber(value));
        }

        /// <summary>
        /// An empty phone number passes: the required rule of the field decides whether it may be empty.
        /// </summary>
        /// <param name="value">The typed number.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void IsUsPhoneNumber_Empty_IsTrue(string? value)
        {
            Assert.True(InputRules.IsUsPhoneNumber(value));
        }

        /// <summary>
        /// A city made of letters, spaces, periods, apostrophes and hyphens passes, accented letters included.
        /// </summary>
        /// <param name="value">The typed city.</param>
        [Theory]
        [InlineData("Cincinnati")]
        [InlineData("St. Louis")]
        [InlineData("O'Fallon")]
        [InlineData("Winston-Salem")]
        [InlineData("San José")]
        [InlineData("  Fort Worth  ")]
        public void IsCityName_CityName_IsTrue(string value)
        {
            Assert.True(InputRules.IsCityName(value));
        }

        /// <summary>
        /// A city with digits or symbols, or one that does not start with a letter, is refused.
        /// </summary>
        /// <param name="value">The typed city.</param>
        [Theory]
        [InlineData("12345 @#$")]
        [InlineData("Paris 2")]
        [InlineData("-Dayton")]
        [InlineData(".Dayton")]
        [InlineData("Dayton!")]
        [InlineData("<b>Dayton</b>")]
        public void IsCityName_NotACityName_IsFalse(string value)
        {
            Assert.False(InputRules.IsCityName(value));
        }

        /// <summary>
        /// A name made of letters, spaces, periods, apostrophes and hyphens passes, accented letters included, and so does an empty one.
        /// </summary>
        /// <param name="value">The typed name.</param>
        [Theory]
        [InlineData("Archdiocese of Cincinnati")]
        [InlineData("St. Mary's")]
        [InlineData("Fort Wayne-South Bend")]
        [InlineData("San José")]
        [InlineData("  Diocese of Albany  ")]
        [InlineData("")]
        [InlineData(null)]
        public void IsNameText_Name_IsTrue(string? value)
        {
            Assert.True(InputRules.IsNameText(value));
        }

        /// <summary>
        /// A name with digits, symbols or a tag, or one that does not start with a letter, is refused.
        /// </summary>
        /// <param name="value">The typed name.</param>
        [Theory]
        [InlineData("Ð#$#%$#^%%$&^#########$%&^*&(#####")]
        [InlineData("<b>Diocese</b>")]
        [InlineData("Diocese 2")]
        [InlineData("Diocese & Sons")]
        [InlineData("Diocese (Annex)")]
        [InlineData("-Diocese")]
        [InlineData(".Diocese")]
        public void IsNameText_NotAName_IsFalse(string value)
        {
            Assert.False(InputRules.IsNameText(value));
        }

        /// <summary>
        /// A zip code that can exist passes, and so does an empty one or a text that is not a zip code at all (the format rule of the form answers that).
        /// </summary>
        /// <param name="value">The typed zip code.</param>
        [Theory]
        [InlineData("45202")]
        [InlineData("45202-1234")]
        [InlineData("00501")]
        [InlineData("10000-0001")]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("ABCDE")]
        public void IsPossibleZipCode_PossibleZip_IsTrue(string? value)
        {
            Assert.True(InputRules.IsPossibleZipCode(value));
        }

        /// <summary>
        /// Five zeros, or a ZIP+4 whose add-on is four zeros, cannot exist and is refused.
        /// </summary>
        /// <param name="value">The typed zip code.</param>
        [Theory]
        [InlineData("00000")]
        [InlineData("00000-0000")]
        [InlineData("00000-1234")]
        [InlineData("45202-0000")]
        [InlineData(" 00000 ")]
        public void IsPossibleZipCode_ImpossibleZip_IsFalse(string value)
        {
            Assert.False(InputRules.IsPossibleZipCode(value));
        }

        /// <summary>
        /// An id or code of letters, digits, periods, underscores and hyphens passes, and so does an empty one.
        /// </summary>
        /// <param name="value">The typed id.</param>
        [Theory]
        [InlineData("CL-001")]
        [InlineData("test-1")]
        [InlineData("DN_12.A")]
        [InlineData("12345")]
        [InlineData("")]
        [InlineData(null)]
        public void IsCodeText_Code_IsTrue(string? value)
        {
            Assert.True(InputRules.IsCodeText(value));
        }

        /// <summary>
        /// An id with a tag, a space or a symbol, or one that starts with a symbol, is refused.
        /// </summary>
        /// <param name="value">The typed id.</param>
        [Theory]
        [InlineData("<br>")]
        [InlineData("DN 12")]
        [InlineData("DN@1")]
        [InlineData("DN#1")]
        [InlineData("-DN1")]
        [InlineData(".DN1")]
        [InlineData("_DN1")]
        public void IsCodeText_NotACode_IsFalse(string value)
        {
            Assert.False(InputRules.IsCodeText(value));
        }

        /// <summary>
        /// A full website address passes.
        /// </summary>
        /// <param name="value">The typed address.</param>
        [Theory]
        [InlineData("https://www.example.org")]
        [InlineData("http://example.com/about?x=1#top")]
        [InlineData("HTTPS://Example.ORG:8443/path")]
        [InlineData("https://sub.domain.example.co.uk/")]
        public void IsWebsiteAddress_FullAddress_IsTrue(string value)
        {
            Assert.True(InputRules.IsWebsiteAddress(value));
        }

        /// <summary>
        /// An address without a real domain, without the scheme, or with another scheme is refused.
        /// </summary>
        /// <param name="value">The typed address.</param>
        [Theory]
        [InlineData("http://x")]
        [InlineData("https://localhost")]
        [InlineData("https://example")]
        [InlineData("https://example.c")]
        [InlineData("https://.example.org")]
        [InlineData("https://exa mple.org")]
        [InlineData("www.example.org")]
        [InlineData("ftp://example.org")]
        [InlineData("javascript:alert(1)")]
        public void IsWebsiteAddress_NotAFullAddress_IsFalse(string value)
        {
            Assert.False(InputRules.IsWebsiteAddress(value));
        }

        /// <summary>
        /// Text with a tag, comment or declaration is found.
        /// </summary>
        /// <param name="value">The typed text.</param>
        [Theory]
        [InlineData("<b>Diocese</b>")]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("Name < b >")]
        [InlineData("<!-- note -->")]
        [InlineData("</div>")]
        [InlineData("<img src=x onerror=alert(1)>")]
        public void ContainsHtmlTag_Tag_IsTrue(string value)
        {
            Assert.True(InputRules.ContainsHtmlTag(value));
        }

        /// <summary>
        /// Plain text passes, a less-than sign that starts no tag included.
        /// </summary>
        /// <param name="value">The typed text.</param>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Archdiocese of Cincinnati")]
        [InlineData("5 < 6 and 7 > 3")]
        [InlineData("Tom & Jerry")]
        public void ContainsHtmlTag_PlainText_IsFalse(string? value)
        {
            Assert.False(InputRules.ContainsHtmlTag(value));
        }
    }
}
