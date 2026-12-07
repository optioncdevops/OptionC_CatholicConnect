namespace CatholicConnect.Diocese.API.Tests.Validators.Parish
{
    /// <summary>
    /// Tests for <see cref="ParishLogoDTOValidator"/>: a PNG or JPEG of a parish passes, and each failing rule (missing or empty image, wrong type, no parish, larger
    /// than 1 MB) gives its catalog message.
    /// </summary>
    public class ParishLogoDTOValidatorTests
    {
        /// <summary>A small PNG body.</summary>
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        /// <summary>A small JPEG body.</summary>
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        /// <summary>Validates a logo upload.</summary>
        /// <param name="image">The image, or null.</param>
        /// <param name="id">The parish.</param>
        /// <returns>The messages of the failing rules.</returns>
        private static string[] Messages(IFormFile? image, int id = 5)
        {
            return [.. new ParishLogoDTOValidator().Validate(new ParishLogoDTO { Id = id, Image = image }).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>Builds an uploaded file.</summary>
        /// <param name="content">The bytes.</param>
        /// <param name="name">The client file name.</param>
        /// <returns>The file.</returns>
        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "image", name);
        }

        [Fact]
        public void Logo_Png_IsValid()
        {
            Assert.Empty(Messages(File(_png, "logo.PNG")));
        }

        [Theory]
        [InlineData("logo.jpg")]
        [InlineData("logo.jpeg")]
        public void Logo_Jpeg_IsValid(string name)
        {
            Assert.Empty(Messages(File(_jpeg, name)));
        }

        [Fact]
        public void Logo_Missing_FailsWithImageRequired()
        {
            Assert.Equal([DioceseMessages.ImageRequired], Messages(null));
        }

        [Fact]
        public void Logo_Empty_FailsWithImageRequired()
        {
            Assert.Equal([DioceseMessages.ImageRequired], Messages(File([], "logo.png")));
        }

        [Theory]
        [InlineData("logo.gif")]
        [InlineData("logo.jpg")]
        public void Logo_SignatureAndExtensionDiffer_FailsWithImageInvalidType(string name)
        {
            Assert.Equal([DioceseMessages.ImageInvalidType], Messages(File(_png, name)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Logo_NoParish_FailsWithParishIdRequired(int id)
        {
            Assert.Equal([DioceseMessages.ParishIdRequired], Messages(File(_png, "logo.png"), id));
        }

        [Fact]
        public void Logo_TooLarge_FailsWithLogoTooLarge()
        {
            byte[] content = new byte[ParishLimits.LogoMaxBytes + 1];
            _png.CopyTo(content, 0);

            Assert.Equal([DioceseMessages.LogoTooLarge], Messages(File(content, "logo.png")));
        }

        [Fact]
        public void Logo_ExactlyTheLimit_IsValid()
        {
            byte[] content = new byte[ParishLimits.LogoMaxBytes];
            _png.CopyTo(content, 0);

            Assert.Empty(Messages(File(content, "logo.png")));
        }
    }
}
