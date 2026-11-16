namespace CatholicConnect.Event.API.Tests.Validators.EventFile
{
    /// <summary>
    /// Tests for the image and logo upload validators: type by extension and by content, size, count and name length.
    /// </summary>
    public class EventFileValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];

        private static FormFile File(string name, byte[] content, long? length = null)
        {
            return new FormFile(new MemoryStream(content), 0, length ?? content.Length, "files", name);
        }

        private static string[] Messages(params FormFile[] files)
        {
            return [.. new EventImagesDTOValidator().Validate(new EventImagesDTO { Files = [.. files] }).Errors.Select(error => error.ErrorMessage)];
        }

        private static string[] LogoMessages(FormFile? file)
        {
            return [.. new EventLogoDTOValidator().Validate(new EventLogoDTO { File = file }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Images_PngAndJpeg_AreValid()
        {
            Assert.Empty(Messages(File("a.png", _png), File("b.JPG", _jpeg), File("c.jpeg", _jpeg)));
        }

        [Fact]
        public void Images_NoFile_FailsWithImagesRequired()
        {
            Assert.Equal([EventMessages.EventImagesRequired], Messages());
        }

        [Fact]
        public void Images_ElevenFiles_FailsWithImagesTooMany()
        {
            var files = Enumerable.Range(0, 11).Select(index => File($"{index}.png", _png)).ToArray();

            Assert.Equal([EventMessages.EventImagesTooMany], Messages(files));
        }

        [Fact]
        public void Images_TenFiles_IsValid()
        {
            var files = Enumerable.Range(0, 10).Select(index => File($"{index}.png", _png)).ToArray();

            Assert.Empty(Messages(files));
        }

        [Fact]
        public void Images_FileOver2Mb_FailsWithImageTooLarge()
        {
            Assert.Equal([EventMessages.EventImageTooLarge], Messages(File("a.png", _png, (2 * 1024 * 1024) + 1)));
        }

        [Fact]
        public void Images_FileOfExactly2Mb_IsValid()
        {
            Assert.Empty(Messages(File("a.png", _png, 2 * 1024 * 1024)));
        }

        [Fact]
        public void Images_NameOver100Characters_FailsWithNameTooLong()
        {
            Assert.Equal([EventMessages.EventImageNameTooLong], Messages(File(new string('n', 97) + ".png", _png)));
        }

        [Theory]
        [InlineData("a.gif")]
        [InlineData("a.exe")]
        [InlineData("a")]
        [InlineData("a.png.exe")]
        public void Images_WrongExtension_FailsWithInvalidType(string name)
        {
            Assert.Equal([EventMessages.EventImageInvalidType], Messages(File(name, _png)));
        }

        [Fact]
        public void Images_FakeSignature_FailsWithInvalidType()
        {
            Assert.Equal([EventMessages.EventImageInvalidType], Messages(File("a.png", "<html>not an image</html>"u8.ToArray())));
        }

        [Fact]
        public void Images_PngContentWithJpegExtension_FailsWithInvalidType()
        {
            Assert.Equal([EventMessages.EventImageInvalidType], Messages(File("a.jpg", _png)));
        }

        [Fact]
        public void Images_EmptyFile_FailsWithInvalidType()
        {
            Assert.Equal([EventMessages.EventImageInvalidType], Messages(File("a.png", [])));
        }

        [Fact]
        public void Logo_Png_IsValid()
        {
            Assert.Empty(LogoMessages(File("logo.png", _png)));
        }

        [Fact]
        public void Logo_Missing_FailsWithLogoRequired()
        {
            Assert.Equal([EventMessages.EventLogoRequired], LogoMessages(null));
        }

        [Fact]
        public void Logo_Over1Mb_FailsWithLogoTooLarge()
        {
            Assert.Equal([EventMessages.EventLogoTooLarge], LogoMessages(File("logo.png", _png, (1024 * 1024) + 1)));
        }

        [Fact]
        public void Logo_NameOver100Characters_FailsWithNameTooLong()
        {
            Assert.Equal([EventMessages.EventImageNameTooLong], LogoMessages(File(new string('n', 97) + ".png", _png)));
        }

        [Fact]
        public void Logo_FakeSignatureOrWrongExtension_FailsWithInvalidType()
        {
            Assert.Equal([EventMessages.EventImageInvalidType], LogoMessages(File("logo.png", "GIF89a"u8.ToArray())));
            Assert.Equal([EventMessages.EventImageInvalidType], LogoMessages(File("logo.bmp", _png)));
        }
    }
}
