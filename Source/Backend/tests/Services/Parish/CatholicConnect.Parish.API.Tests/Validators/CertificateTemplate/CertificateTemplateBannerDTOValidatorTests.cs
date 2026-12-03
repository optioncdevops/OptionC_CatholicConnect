namespace CatholicConnect.Parish.API.Tests.Validators.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateBannerDTOValidator"/>: a PNG or JPEG banner of a template is valid; no template, no image, an image over 1 MB
    /// and an image whose signature or extension is not PNG or JPEG are refused with their messages.
    /// </summary>
    public class CertificateTemplateBannerDTOValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "banner", name);
        }

        private static string[] Messages(int id, IFormFile? banner)
        {
            return [.. new CertificateTemplateBannerDTOValidator().Validate(new CertificateTemplateBannerDTO { Id = id, Banner = banner }).Errors.Select(error => error.ErrorMessage)];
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
        public void Validate_NoImage_IsRefusedWithBannerRequired()
        {
            Assert.Equal([ParishMessages.CertificateBannerRequired], Messages(100001, null));
            Assert.Equal([ParishMessages.CertificateBannerRequired], Messages(100001, File([], "banner.png")));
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
