namespace CatholicConnect.Parish.API.Tests.Validators.ParishSetting
{
    /// <summary>
    /// Tests for <see cref="ParishSettingDTOValidator"/> and <see cref="BannerDTOValidator"/>: a valid form passes, every prefix is required and bounded only
    /// with automatic ids, and a banner must be a PNG or JPEG of at most 2 MB.
    /// </summary>
    public class ParishSettingValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static ParishSettingDTO Automatic()
        {
            return new ParishSettingDTO
            {
                IsAutomaticCode = true,
                FamilyCodePrefix = "SM/FC/",
                MemberCodePrefix = "SM/MC/",
                StaffCodePrefix = "SM/SC/",
                BaptismCodePrefix = "BAP",
                EucharistCodePrefix = "EUC",
                ConfirmationCodePrefix = "CF",
                MatrimonyCodePrefix = "MA",
                AnointingCodePrefix = "AOS",
                BereavementCodePrefix = "BER",
                IsMemberRegistrationEnabled = true
            };
        }

        private static string[] Messages(ParishSettingDTO input)
        {
            return [.. new ParishSettingDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "image", name);
        }

        private static string[] BannerMessages(IFormFile? image)
        {
            return [.. new BannerDTOValidator().Validate(new BannerDTO { Image = image }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Setting_AutomaticWithEveryPrefix_IsValid()
        {
            Assert.True(new ParishSettingDTOValidator().Validate(Automatic()).IsValid);
        }

        [Fact]
        public void Setting_ManualWithoutAnyPrefix_IsValid()
        {
            Assert.True(new ParishSettingDTOValidator().Validate(new ParishSettingDTO { IsAutomaticCode = false }).IsValid);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Setting_AutomaticWithoutAProfilePrefix_FailsWithProfilePrefixRequired(string? prefix)
        {
            var input = Automatic();
            input.MemberCodePrefix = prefix;

            Assert.Equal([ParishMessages.ProfilePrefixRequired], Messages(input));
        }

        [Fact]
        public void Setting_AutomaticWithoutARegisterPrefix_FailsWithRegisterPrefixRequired()
        {
            var input = Automatic();
            input.MatrimonyCodePrefix = null;

            Assert.Equal([ParishMessages.RegisterPrefixRequired], Messages(input));
        }

        [Fact]
        public void Setting_PrefixesAtTheColumnSize_AreValid()
        {
            var input = Automatic();
            input.FamilyCodePrefix = new string('a', 15);
            input.BaptismCodePrefix = new string('b', 5);

            Assert.True(new ParishSettingDTOValidator().Validate(input).IsValid);
        }

        [Fact]
        public void Setting_ProfilePrefixLongerThanTheColumn_FailsWithProfilePrefixTooLong()
        {
            var input = Automatic();
            input.StaffCodePrefix = new string('a', 16);

            Assert.Equal([ParishMessages.ProfilePrefixTooLong], Messages(input));
        }

        [Fact]
        public void Setting_RegisterPrefixLongerThanTheColumn_FailsWithRegisterPrefixTooLong()
        {
            var input = Automatic();
            input.EucharistCodePrefix = new string('a', 6);

            Assert.Equal([ParishMessages.RegisterPrefixTooLong], Messages(input));
        }

        [Fact]
        public void Setting_EveryMissingPrefixIsReported()
        {
            var input = new ParishSettingDTO { IsAutomaticCode = true };

            Assert.Equal(9, Messages(input).Length);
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
        public void Banner_Missing_FailsWithBannerRequired()
        {
            Assert.Equal([ParishMessages.BannerRequired], BannerMessages(null));
        }

        [Fact]
        public void Banner_Empty_FailsWithBannerRequired()
        {
            Assert.Equal([ParishMessages.BannerRequired], BannerMessages(File([], "banner.png")));
        }

        [Fact]
        public void Banner_LargerThanTwoMegabytes_FailsWithBannerTooLarge()
        {
            byte[] content = new byte[ParishSettingLimits.BannerMaxBytes + 1];
            _png.CopyTo(content, 0);

            Assert.Equal([ParishMessages.BannerTooLarge], BannerMessages(File(content, "banner.png")));
        }

        [Theory]
        [InlineData("banner.gif")]
        [InlineData("banner.jpg")]
        [InlineData("banner")]
        public void Banner_PngContentWithAnotherExtension_FailsWithBannerInvalidType(string name)
        {
            Assert.Equal([ParishMessages.BannerInvalidType], BannerMessages(File(_png, name)));
        }

        [Fact]
        public void Banner_TextContentWithAPngExtension_FailsWithBannerInvalidType()
        {
            Assert.Equal([ParishMessages.BannerInvalidType], BannerMessages(File([0x3C, 0x73, 0x63, 0x72, 0x69, 0x70, 0x74, 0x3E], "banner.png")));
        }
    }
}
