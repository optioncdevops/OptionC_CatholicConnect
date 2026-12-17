namespace CatholicConnect.Diocese.API.Tests.Validators.DioceseSetting
{
    /// <summary>
    /// Tests for <see cref="DioceseSettingDTOValidator"/>, <see cref="DioceseBannerDTOValidator"/>, <see cref="DioceseLogoDTOValidator"/> and
    /// <see cref="DioceseSignatureDTOValidator"/>: a valid form passes, every prefix is required (naming its field), holds only letters, digits and hyphens and is
    /// bounded only with automatic ids, the Google Calendar fields are bounded, the id has no space and the url is https, a banner must be a PNG or JPEG of at most 2 MB, and a logo or signature a PNG or JPEG of at most 1 MB.
    /// </summary>
    public class DioceseSettingValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static DioceseSettingDTO Automatic()
        {
            return new DioceseSettingDTO
            {
                IsAutoCode = true,
                VicariatePrefix = "VIC",
                ParishPrefix = "PAR",
                MissionParishPrefix = "MIS",
                StaffPrefix = "STF"
            };
        }

        private static string[] Messages(DioceseSettingDTO input)
        {
            return [.. new DioceseSettingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "image", name);
        }

        private static string[] BannerMessages(IFormFile? image)
        {
            return [.. new DioceseBannerDTOValidator().Validate(new DioceseBannerDTO { Image = image }).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] LogoMessages(IFormFile? image)
        {
            return [.. new DioceseLogoDTOValidator().Validate(new DioceseLogoDTO { Image = image }).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] SignatureMessages(IFormFile? image)
        {
            return [.. new DioceseSignatureDTOValidator().Validate(new DioceseSignatureDTO { Image = image }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Setting_AutomaticWithEveryPrefix_IsValid()
        {
            Assert.True(new DioceseSettingDTOValidator().Validate(Automatic()).IsValid);
        }

        [Fact]
        public void Setting_ManualWithoutAnyPrefix_IsValid()
        {
            Assert.True(new DioceseSettingDTOValidator().Validate(new DioceseSettingDTO { IsAutoCode = false }).IsValid);
        }

        [Fact]
        public void Setting_ManualIgnoresPrefixesThatAreTooLong()
        {
            Assert.True(new DioceseSettingDTOValidator().Validate(new DioceseSettingDTO { IsAutoCode = false, VicariatePrefix = new string('a', 40) }).IsValid);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Setting_AutomaticWithoutAPrefix_FailsWithTheRequiredMessageOfThatField(string? prefix)
        {
            var input = Automatic();
            input.ParishPrefix = prefix;

            Assert.Equal([AdministrationMessages.ParishPrefixRequired], Messages(input));
        }

        [Fact]
        public void Setting_EveryMissingPrefix_NamesItsField()
        {
            var input = new DioceseSettingDTO { IsAutoCode = true };

            Assert.Equal([AdministrationMessages.VicariatePrefixRequired, AdministrationMessages.ParishPrefixRequired, AdministrationMessages.MissionParishPrefixRequired, AdministrationMessages.StaffPrefixRequired], Messages(input));
        }

        [Theory]
        [InlineData("VIC-01")]
        [InlineData("abc123")]
        [InlineData("-")]
        public void Setting_PrefixOfLettersDigitsAndHyphens_IsValid(string prefix)
        {
            var input = Automatic();
            input.StaffPrefix = prefix;

            Assert.True(new DioceseSettingDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("VIC 01")]
        [InlineData("VIC_01")]
        [InlineData("VIC/")]
        [InlineData("VÍC")]
        public void Setting_PrefixWithAnotherCharacter_FailsWithTheInvalidMessageOfThatField(string prefix)
        {
            var input = Automatic();
            input.VicariatePrefix = prefix;
            input.ParishPrefix = prefix;
            input.MissionParishPrefix = prefix;
            input.StaffPrefix = prefix;

            Assert.Equal([AdministrationMessages.VicariatePrefixInvalid, AdministrationMessages.ParishPrefixInvalid, AdministrationMessages.MissionParishPrefixInvalid, AdministrationMessages.StaffPrefixInvalid], Messages(input));
        }

        [Fact]
        public void Setting_ManualIgnoresPrefixesWithOtherCharacters()
        {
            Assert.True(new DioceseSettingDTOValidator().Validate(new DioceseSettingDTO { IsAutoCode = false, VicariatePrefix = "V I C" }).IsValid);
        }

        [Fact]
        public void Setting_PrefixesAtTheColumnSize_AreValid()
        {
            var input = Automatic();
            input.VicariatePrefix = new string('a', DioceseSettingLimits.PrefixMaxLength);
            input.StaffPrefix = new string('b', DioceseSettingLimits.PrefixMaxLength);

            Assert.True(new DioceseSettingDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Setting_PrefixLongerThanTheColumn_FailsWithSettingPrefixTooLong()
        {
            var input = Automatic();
            input.MissionParishPrefix = new string('a', DioceseSettingLimits.PrefixMaxLength + 1);

            Assert.Equal([DioceseMessages.SettingPrefixTooLong], Messages(input));
        }

        [Fact]
        public void Setting_EveryMissingPrefixIsReported()
        {
            var input = new DioceseSettingDTO { IsAutoCode = true };

            Assert.Equal(4, Messages(input).Length);
        }

        [Fact]
        public void Setting_GoogleCalendarFieldsAtTheColumnSize_AreValid()
        {
            const string address = "https://calendar.google.com/";
            var input = new DioceseSettingDTO { GoogleCalendarId = new string('a', DioceseSettingLimits.GoogleCalendarIdMaxLength), GoogleCalendarUrl = address + new string('b', DioceseSettingLimits.GoogleCalendarUrlMaxLength - address.Length) };

            Assert.True(new DioceseSettingDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData("diocese@group.calendar.google.com")]
        [InlineData("c_abc123")]
        public void Setting_GoogleCalendarIdWithoutSpaces_IsValid(string id)
        {
            Assert.True(new DioceseSettingDTOValidator().Validate(new DioceseSettingDTO { GoogleCalendarId = id }).IsValid);
        }

        [Theory]
        [InlineData("my calendar")]
        [InlineData("diocese@group.calendar.google.com ")]
        public void Setting_GoogleCalendarIdWithASpace_FailsWithGoogleCalendarIdInvalid(string id)
        {
            Assert.Equal([AdministrationMessages.GoogleCalendarIdInvalid], Messages(new DioceseSettingDTO { GoogleCalendarId = id }));
        }

        [Fact]
        public void Setting_GoogleCalendarUrlHttps_IsValid()
        {
            Assert.True(new DioceseSettingDTOValidator().Validate(new DioceseSettingDTO { GoogleCalendarUrl = "https://calendar.google.com/calendar/embed?src=diocese" }).IsValid);
        }

        [Theory]
        [InlineData("http://calendar.google.com/calendar")]
        [InlineData("calendar.google.com")]
        [InlineData("ftp://calendar.google.com")]
        [InlineData("not a url")]
        public void Setting_GoogleCalendarUrlNotHttps_FailsWithGoogleCalendarUrlInvalid(string url)
        {
            Assert.Equal([AdministrationMessages.GoogleCalendarUrlInvalid], Messages(new DioceseSettingDTO { GoogleCalendarUrl = url }));
        }

        [Fact]
        public void Setting_EmptyGoogleCalendarFields_AreValid()
        {
            Assert.True(new DioceseSettingDTOValidator().Validate(new DioceseSettingDTO { GoogleCalendarId = string.Empty, GoogleCalendarUrl = string.Empty }).IsValid);
        }

        [Fact]
        public void Setting_GoogleCalendarFieldsLongerThanTheColumns_Fail()
        {
            var input = new DioceseSettingDTO { GoogleCalendarId = new string('a', DioceseSettingLimits.GoogleCalendarIdMaxLength + 1), GoogleCalendarUrl = new string('b', DioceseSettingLimits.GoogleCalendarUrlMaxLength + 1) };

            Assert.Equal([DioceseMessages.GoogleCalendarIdTooLong, DioceseMessages.GoogleCalendarUrlTooLong], Messages(input));
        }

        [Theory]
        [InlineData("banner.png")]
        [InlineData("Banner.PNG")]
        public void Banner_PngBySignatureAndExtension_IsValid(string name)
        {
            Assert.Empty(BannerMessages(File(_png, name)));
        }

        [Theory]
        [InlineData("banner.jpg")]
        [InlineData("banner.jpeg")]
        public void Banner_JpegBySignatureAndExtension_IsValid(string name)
        {
            Assert.Empty(BannerMessages(File(_jpeg, name)));
        }

        [Fact]
        public void Banner_Missing_FailsWithImageRequired()
        {
            Assert.Equal([DioceseMessages.ImageRequired], BannerMessages(null));
        }

        [Fact]
        public void Banner_Empty_FailsWithImageRequired()
        {
            Assert.Equal([DioceseMessages.ImageRequired], BannerMessages(File([], "banner.png")));
        }

        [Fact]
        public void Banner_LargerThanTwoMegabytes_FailsWithBannerTooLarge()
        {
            byte[] content = new byte[DioceseSettingLimits.BannerMaxBytes + 1];
            _png.CopyTo(content, 0);

            Assert.Equal([DioceseMessages.BannerTooLarge], BannerMessages(File(content, "banner.png")));
        }

        [Fact]
        public void Banner_BetweenOneAndTwoMegabytes_IsValid()
        {
            byte[] content = new byte[DioceseSettingLimits.LogoMaxBytes + 10];
            _png.CopyTo(content, 0);

            Assert.Empty(BannerMessages(File(content, "banner.png")));
        }

        [Theory]
        [InlineData("banner.gif")]
        [InlineData("banner.jpg")]
        [InlineData("banner")]
        public void Banner_PngContentWithAnotherExtension_FailsWithImageInvalidType(string name)
        {
            Assert.Equal([DioceseMessages.ImageInvalidType], BannerMessages(File(_png, name)));
        }

        [Fact]
        public void Banner_TextContentWithAPngExtension_FailsWithImageInvalidType()
        {
            Assert.Equal([DioceseMessages.ImageInvalidType], BannerMessages(File([0x3C, 0x73, 0x63, 0x72, 0x69, 0x70, 0x74, 0x3E], "banner.png")));
        }

        [Fact]
        public void Logo_PngAndJpeg_AreValid()
        {
            Assert.Empty(LogoMessages(File(_png, "logo.png")));
            Assert.Empty(LogoMessages(File(_jpeg, "logo.jpeg")));
        }

        [Fact]
        public void Logo_Missing_FailsWithImageRequired()
        {
            Assert.Equal([DioceseMessages.ImageRequired], LogoMessages(null));
        }

        [Fact]
        public void Logo_LargerThanOneMegabyte_FailsWithLogoTooLarge()
        {
            byte[] content = new byte[DioceseSettingLimits.LogoMaxBytes + 1];
            _png.CopyTo(content, 0);

            Assert.Equal([DioceseMessages.LogoTooLarge], LogoMessages(File(content, "logo.png")));
        }

        [Fact]
        public void Logo_ScriptWithAPngExtension_FailsWithImageInvalidType()
        {
            Assert.Equal([DioceseMessages.ImageInvalidType], LogoMessages(File([0x3C, 0x73, 0x76, 0x67, 0x3E], "logo.png")));
        }

        [Fact]
        public void Signature_PngAndJpeg_AreValid()
        {
            Assert.Empty(SignatureMessages(File(_png, "sign.png")));
            Assert.Empty(SignatureMessages(File(_jpeg, "sign.jpg")));
        }

        [Fact]
        public void Signature_LargerThanOneMegabyte_FailsWithLogoTooLarge()
        {
            byte[] content = new byte[DioceseSettingLimits.LogoMaxBytes + 1];
            _jpeg.CopyTo(content, 0);

            Assert.Equal([DioceseMessages.LogoTooLarge], SignatureMessages(File(content, "sign.jpg")));
        }

        [Fact]
        public void Signature_Missing_FailsWithImageRequired()
        {
            Assert.Equal([DioceseMessages.ImageRequired], SignatureMessages(null));
        }
    }
}
