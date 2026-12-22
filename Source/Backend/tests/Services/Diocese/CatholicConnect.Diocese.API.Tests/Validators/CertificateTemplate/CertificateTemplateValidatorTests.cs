namespace CatholicConnect.Diocese.API.Tests.Validators.CertificateTemplate
{
    /// <summary>
    /// Tests for the validators of the diocese Report Settings page (<see cref="CertificateTemplateCreateDTOValidator"/>, <see cref="CertificateTemplateUpdateDTOValidator"/>
    /// and <see cref="CertificateTemplateForAllParishesDTOValidator"/>): a valid input passes, the name and description are bounded, the sacrament is one of
    /// the four, a template to copy is positive, the banner is optional but, when sent, a non-empty PNG or JPEG (signature and extension) of at most 1 MB.
    /// </summary>
    public class CertificateTemplateValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "banner", name);
        }

        private static string[] CreateMessages(CertificateTemplateCreateDTO input)
        {
            return [.. new CertificateTemplateCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] UpdateMessages(CertificateTemplateUpdateDTO input)
        {
            return [.. new CertificateTemplateUpdateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Create_ValidWithoutBanner_Passes()
        {
            Assert.Empty(CreateMessages(new CertificateTemplateCreateDTO { SacramentType = 4, Name = "Ours", Description = "Text" }));
        }

        [Theory]
        [InlineData("banner.png", true)]
        [InlineData("banner.PNG", true)]
        [InlineData("banner.jpg", false)]
        [InlineData("banner.jpeg", false)]
        public void Create_BannerTypeIsCheckedBySignatureAndExtension(string name, bool isPng)
        {
            byte[] content = isPng ? _png : _jpeg;

            Assert.Empty(CreateMessages(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = File(content, name) }));
        }

        [Theory]
        [InlineData("banner.jpg")]
        [InlineData("banner.gif")]
        public void Create_PngContentWithAnotherExtension_IsRefused(string name)
        {
            Assert.Equal([DioceseMessages.CertificateBannerInvalidType], CreateMessages(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = File(_png, name) }));
        }

        [Fact]
        public void Create_EmptyBanner_IsRefused()
        {
            Assert.Equal([DioceseMessages.CertificateBannerRequired], CreateMessages(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = File([], "b.png") }));
            Assert.Equal("The Banner Image Is Empty.", DioceseMessages.CertificateBannerRequired);
        }

        [Fact]
        public void Create_BannerLargerThanOneMegabyte_IsRefused()
        {
            byte[] content = new byte[CertificateTemplateLimits.BannerMaxBytes + 1];
            _png.CopyTo(content, 0);

            Assert.Equal([DioceseMessages.CertificateBannerTooLarge], CreateMessages(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", Banner = File(content, "b.png") }));
        }

        [Fact]
        public void Create_NoSacrament_IsRefusedAsRequired()
        {
            Assert.Equal([ReportSettingMessages.CertificateSacramentRequired], CreateMessages(new CertificateTemplateCreateDTO { SacramentType = 0, Name = "Ours" }));
            Assert.Equal("Sacrament Is Required.", ReportSettingMessages.CertificateSacramentRequired);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(5)]
        public void Create_SacramentOutOfRange_IsRefused(int sacrament)
        {
            Assert.Equal([DioceseMessages.CertificateSacramentInvalid], CreateMessages(new CertificateTemplateCreateDTO { SacramentType = sacrament, Name = "Ours" }));
        }

        [Fact]
        public void Create_SourceTemplateNotPositive_IsRefused()
        {
            Assert.Equal([DioceseMessages.CertificateTemplateSourceRequired], CreateMessages(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Ours", SourceTemplateId = 0 }));
        }

        [Fact]
        public void Create_NameMissing_IsRefused()
        {
            Assert.Equal([DioceseMessages.CertificateTemplateNameRequired], CreateMessages(new CertificateTemplateCreateDTO { SacramentType = 1, Name = string.Empty }));
        }

        [Fact]
        public void Create_NameAndDescriptionTooLong_AreRefused()
        {
            string[] messages = CreateMessages(new CertificateTemplateCreateDTO { SacramentType = 1, Name = new string('a', CertificateTemplateLimits.NameMaxLength + 1), Description = new string('a', CertificateTemplateLimits.DescriptionMaxLength + 1) });

            Assert.Equal([DioceseMessages.CertificateTemplateNameTooLong, DioceseMessages.CertificateTemplateDescriptionTooLong], messages);
        }

        [Fact]
        public void Update_ValidWithRemoveBanner_Passes()
        {
            Assert.Empty(UpdateMessages(new CertificateTemplateUpdateDTO { Id = 100005, Name = "Ours", RemoveBanner = true }));
        }

        [Fact]
        public void Update_IdMissing_IsRefused()
        {
            Assert.Equal([DioceseMessages.CertificateTemplateRequired], UpdateMessages(new CertificateTemplateUpdateDTO { Name = "Ours" }));
        }

        [Fact]
        public void Update_InvalidBanner_IsRefused()
        {
            Assert.Equal([DioceseMessages.CertificateBannerInvalidType], UpdateMessages(new CertificateTemplateUpdateDTO { Id = 1, Name = "Ours", Banner = File([1, 2, 3, 4], "b.png") }));
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(3, true)]
        public void ForAllParishes_TemplateMustBePositive(int templateId, bool valid)
        {
            var result = new CertificateTemplateForAllParishesDTOValidator().Validate(new CertificateTemplateForAllParishesDTO { TemplateId = templateId });

            Assert.Equal(valid, result.IsValid);
        }

        [Theory]
        [InlineData("Text <b>bold</b>")]
        [InlineData("Text<img src=x onerror=alert(1)>")]
        public void Name_WithMarkup_FailsWithHasMarkup(string value)
        {
            var input = new CertificateTemplateCreateDTO { SacramentType = 4, Name = "Ours", Description = "Text" };
            input.Name = value;

            string[] messages = [.. new CertificateTemplateCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(DioceseMessages.CertificateTemplateNameHasMarkup, messages);
        }
    }
}
