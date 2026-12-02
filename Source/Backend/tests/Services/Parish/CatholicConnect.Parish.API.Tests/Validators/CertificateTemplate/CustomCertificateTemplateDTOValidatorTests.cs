namespace CatholicConnect.Parish.API.Tests.Validators.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CustomCertificateTemplateDTOValidator"/>: a named template of a known sacrament with a PNG or JPEG image is valid; an unknown
    /// sacrament, a missing or too long name, a too long description, and a missing, too large or wrong-type image are refused with their messages.
    /// </summary>
    public class CustomCertificateTemplateDTOValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];

        private static FormFile File(byte[] content, string name, long? length = null)
        {
            return new FormFile(new MemoryStream(content), 0, length ?? content.Length, "image", name);
        }

        private static CustomCertificateTemplateDTO Valid(IFormFile? image = null)
        {
            return new CustomCertificateTemplateDTO { SacramentType = 1, Name = "Classic", Description = "A classic layout.", Image = image ?? File(_png, "classic.png") };
        }

        private static string[] Messages(CustomCertificateTemplateDTO input)
        {
            return [.. new CustomCertificateTemplateDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Validate_PngImage_IsValid()
        {
            Assert.Empty(Messages(Valid()));
        }

        [Fact]
        public void Validate_JpegImageWithoutDescription_IsValid()
        {
            var input = Valid(File(_jpeg, "classic.JPG"));
            input.Description = null;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Validate_UnknownSacrament_IsRefusedWithTheMessage()
        {
            var input = Valid();
            input.SacramentType = 5;

            Assert.Contains(ParishMessages.CertificateSacramentInvalid, Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Validate_NoName_IsRefusedWithTheMessage(string name)
        {
            var input = Valid();
            input.Name = name;

            Assert.Equal([ParishMessages.CertificateTemplateNameRequired], Messages(input));
        }

        [Fact]
        public void Validate_NameTooLong_IsRefusedWithTheMessage()
        {
            var input = Valid();
            input.Name = new string('a', CertificateTemplateLimits.NameMaxLength + 1);

            Assert.Equal([ParishMessages.CertificateTemplateNameTooLong], Messages(input));
        }

        [Fact]
        public void Validate_DescriptionTooLong_IsRefusedWithTheMessage()
        {
            var input = Valid();
            input.Description = new string('a', CertificateTemplateLimits.DescriptionMaxLength + 1);

            Assert.Equal([ParishMessages.CertificateTemplateDescriptionTooLong], Messages(input));
        }

        [Fact]
        public void Validate_NoImage_IsRefusedWithTheMessage()
        {
            var input = Valid();
            input.Image = null;

            Assert.Equal([ParishMessages.CertificateTemplateImageRequired], Messages(input));
        }

        [Fact]
        public void Validate_EmptyImage_IsRefusedWithTheMessage()
        {
            Assert.Equal([ParishMessages.CertificateTemplateImageRequired], Messages(Valid(File([], "classic.png"))));
        }

        [Fact]
        public void Validate_ImageTooLarge_IsRefusedWithTheMessage()
        {
            Assert.Equal([ParishMessages.CertificateTemplateImageTooLarge], Messages(Valid(File(_png, "classic.png", CertificateTemplateLimits.ImageMaxBytes + 1L))));
        }

        [Theory]
        [InlineData("classic.gif")]
        [InlineData("classic.jpg")]
        public void Validate_ImageOfAnotherType_IsRefusedWithTheMessage(string name)
        {
            Assert.Equal([ParishMessages.CertificateTemplateImageInvalidType], Messages(Valid(File(_png, name))));
        }
    }
}
