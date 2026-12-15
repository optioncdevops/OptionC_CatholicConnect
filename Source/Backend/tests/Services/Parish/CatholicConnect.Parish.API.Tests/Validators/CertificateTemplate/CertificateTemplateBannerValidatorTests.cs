namespace CatholicConnect.Parish.API.Tests.Validators.CertificateTemplate
{
    /// <summary>
    /// Tests of the banner rule of <see cref="CertificateTemplateDetailsBaseDTOValidator"/>, through <see cref="CertificateTemplateUpdateDTOValidator"/> and
    /// <see cref="CertificateTemplateCreateDTOValidator"/> (the banner is chosen in the New, Copy and Edit forms): no banner and a PNG or JPEG banner are valid;
    /// an empty file, an image over 1 MB and an image whose signature or extension is not PNG or JPEG are refused with their messages.
    /// </summary>
    public class CertificateTemplateBannerValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "banner", name);
        }

        private static string[] Messages(int id, IFormFile? banner)
        {
            return [.. new CertificateTemplateUpdateDTOValidator().Validate(new CertificateTemplateUpdateDTO { Id = id, Name = "Parish Layout", Banner = banner }).Errors.Select(error => error.ErrorMessage)];
        }

        [Theory]
        [InlineData("banner.png")]
        [InlineData("Banner.PNG")]
        public void Validate_PngBySignatureAndExtension_IsValid(string name)
        {
            Assert.Empty(Messages(100001, File(_png, name)));
        }

        [Theory]
        [InlineData("banner.jpg")]
        [InlineData("banner.jpeg")]
        public void Validate_JpegBySignatureAndExtension_IsValid(string name)
        {
            Assert.Empty(Messages(100001, File(_jpeg, name)));
        }

        [Fact]
        public void Validate_NoTemplate_IsRefusedWithTheMessage()
        {
            Assert.Equal([ParishMessages.CertificateTemplateRequired], Messages(0, File(_png, "banner.png")));
        }

        [Fact]
        public void Validate_NoBanner_IsValid()
        {
            Assert.Empty(Messages(100001, null));
        }

        [Fact]
        public void Validate_EmptyFile_IsRefusedWithBannerRequired()
        {
            Assert.Equal([ParishMessages.CertificateBannerRequired], Messages(100001, File([], "banner.png")));
        }

        [Fact]
        public void Validate_CreateWithAnInvalidBanner_IsRefusedWithBannerInvalidType()
        {
            var input = new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Layout", Banner = File(_png, "banner.gif") };

            Assert.Equal([ParishMessages.CertificateBannerInvalidType], [.. new CertificateTemplateCreateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)]);
        }

        [Fact]
        public void Validate_LargerThanOneMegabyte_IsRefusedWithBannerTooLarge()
        {
            byte[] content = new byte[CertificateTemplateLimits.BannerMaxBytes + 1];
            _png.CopyTo(content, 0);

            Assert.Equal([ParishMessages.CertificateBannerTooLarge], Messages(100001, File(content, "banner.png")));
        }

        [Theory]
        [InlineData("banner.gif")]
        [InlineData("banner.jpg")]
        public void Validate_PngContentWithAnotherExtension_IsRefusedWithBannerInvalidType(string name)
        {
            Assert.Equal([ParishMessages.CertificateBannerInvalidType], Messages(100001, File(_png, name)));
        }

        [Fact]
        public void Validate_TextContentWithAPngExtension_IsRefusedWithBannerInvalidType()
        {
            Assert.Equal([ParishMessages.CertificateBannerInvalidType], Messages(100001, File([0x3C, 0x73, 0x63, 0x72, 0x69, 0x70, 0x74, 0x3E], "banner.png")));
        }
    }
}
