namespace CatholicConnect.DPCommon.Application.Tests.Validators.UserSignature
{
    /// <summary>
    /// Tests for <see cref="UserSignatureImageDTOValidator"/> and <see cref="UserSignatureDTOValidator"/>: a PNG or JPEG by its signature and extension passes, and
    /// each failing rule (missing, empty, larger than 1 MB, wrong type, no account) gives its catalog message.
    /// </summary>
    public class UserSignatureValidatorTests
    {
        /// <summary>A small PNG body.</summary>
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];

        /// <summary>A small JPEG body.</summary>
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];

        /// <summary>Validates an own signature upload.</summary>
        /// <param name="image">The image, or null.</param>
        /// <returns>The messages of the failing rules.</returns>
        private static string[] ImageMessages(IFormFile? image)
        {
            return [.. new UserSignatureImageDTOValidator().Validate(new UserSignatureImageDTO { Image = image }).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>Validates a Staff form signature upload.</summary>
        /// <param name="image">The image, or null.</param>
        /// <param name="id">The account.</param>
        /// <returns>The messages of the failing rules.</returns>
        private static string[] Messages(IFormFile? image, int id = 4)
        {
            return [.. new UserSignatureDTOValidator().Validate(new UserSignatureDTO { Id = id, Image = image }).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>Builds an uploaded file.</summary>
        /// <param name="content">The bytes.</param>
        /// <param name="name">The client file name.</param>
        /// <returns>The file.</returns>
        private static FormFile File(byte[] content, string name)
        {
            return new FormFile(new MemoryStream(content), 0, content.Length, "image", name);
        }

        [Theory]
        [InlineData("sign.png")]
        [InlineData("Sign.PNG")]
        public void Image_PngBySignatureAndExtension_IsValid(string name)
        {
            Assert.Empty(ImageMessages(File(_png, name)));
        }

        [Theory]
        [InlineData("sign.jpg")]
        [InlineData("sign.JPEG")]
        public void Image_JpegBySignatureAndExtension_IsValid(string name)
        {
            Assert.Empty(ImageMessages(File(_jpeg, name)));
        }

        [Fact]
        public void Image_Missing_FailsWithSignatureRequired()
        {
            Assert.Equal([DPCommonMessages.SignatureRequired], ImageMessages(null));
        }

        [Fact]
        public void Image_Empty_FailsWithSignatureRequired()
        {
            Assert.Equal([DPCommonMessages.SignatureRequired], ImageMessages(File([], "sign.png")));
        }

        [Fact]
        public void Image_TooLarge_FailsWithSignatureTooLarge()
        {
            byte[] content = new byte[UserSignatureLimits.ImageMaxBytes + 1];
            _png.CopyTo(content, 0);

            Assert.Equal([DPCommonMessages.SignatureTooLarge], ImageMessages(File(content, "sign.png")));
        }

        [Fact]
        public void Image_ExactlyTheLimit_IsValid()
        {
            byte[] content = new byte[UserSignatureLimits.ImageMaxBytes];
            _png.CopyTo(content, 0);

            Assert.Empty(ImageMessages(File(content, "sign.png")));
        }

        [Theory]
        [InlineData("sign.jpg")]
        [InlineData("sign.gif")]
        [InlineData("sign")]
        public void Image_PngSignatureWithOtherExtension_FailsWithSignatureInvalidType(string name)
        {
            Assert.Equal([DPCommonMessages.SignatureInvalidType], ImageMessages(File(_png, name)));
        }

        [Fact]
        public void Image_JpegSignatureWithPngExtension_FailsWithSignatureInvalidType()
        {
            Assert.Equal([DPCommonMessages.SignatureInvalidType], ImageMessages(File(_jpeg, "sign.png")));
        }

        [Fact]
        public void Image_TextContent_FailsWithSignatureInvalidType()
        {
            Assert.Equal([DPCommonMessages.SignatureInvalidType], ImageMessages(File(Encoding.UTF8.GetBytes("not an image"), "sign.png")));
        }

        [Fact]
        public void Staff_ValidUpload_IsValid()
        {
            Assert.Empty(Messages(File(_png, "sign.png")));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Staff_NoAccount_FailsWithSignatureUserInvalid(int id)
        {
            Assert.Equal([DPCommonMessages.SignatureUserInvalid], Messages(File(_png, "sign.png"), id));
        }

        [Fact]
        public void Staff_NoImage_IncludesTheImageRules()
        {
            Assert.Equal([DPCommonMessages.SignatureRequired], Messages(null));
        }
    }
}
