namespace CatholicConnect.Event.API.Tests.Validators.PhotoGallery
{
    /// <summary>
    /// Tests for <see cref="EventPhotosDTOValidator"/>: type by extension and by content, size of each photo and of the whole upload, count and name length.
    /// </summary>
    public class EventPhotosDTOValidatorTests
    {
        private static readonly byte[] _png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A];
        private static readonly byte[] _jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00];

        private static FormFile File(string name, byte[] content, long? length = null)
        {
            return new FormFile(new MemoryStream(content), 0, length ?? content.Length, "files", name);
        }

        private static string[] Messages(params FormFile[] files)
        {
            return [.. new EventPhotosDTOValidator().Validate(new EventPhotosDTO { Files = [.. files] }).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Photos_PngAndJpeg_AreValid()
        {
            Assert.Empty(Messages(File("a.png", _png), File("b.JPG", _jpeg), File("c.jpeg", _jpeg)));
        }

        [Fact]
        public void Photos_NoFile_FailsWithPhotosRequired()
        {
            Assert.Equal([EventMessages.PhotosRequired], Messages());
        }

        [Fact]
        public void Photos_ElevenFiles_FailsWithPhotosTooMany()
        {
            var files = Enumerable.Range(0, 11).Select(index => File($"{index}.png", _png)).ToArray();

            Assert.Equal([EventMessages.PhotosTooMany], Messages(files));
        }

        [Fact]
        public void Photos_TenFiles_IsValid()
        {
            var files = Enumerable.Range(0, 10).Select(index => File($"{index}.png", _png)).ToArray();

            Assert.Empty(Messages(files));
        }

        [Fact]
        public void Photos_FileOver5Mb_FailsWithPhotoTooLarge()
        {
            Assert.Equal([EventMessages.PhotoTooLarge], Messages(File("a.png", _png, (5 * 1024 * 1024) + 1)));
        }

        [Fact]
        public void Photos_FileOfExactly5Mb_IsValid()
        {
            Assert.Empty(Messages(File("a.png", _png, 5 * 1024 * 1024)));
        }

        [Fact]
        public void Photos_TwoFilesOver9MbTogether_FailsWithUploadTooLarge()
        {
            Assert.Equal([EventMessages.PhotosUploadTooLarge], Messages(File("a.png", _png, 5 * 1024 * 1024), File("b.png", _png, (4 * 1024 * 1024) + 1)));
        }

        [Fact]
        public void Photos_NameOver100Characters_FailsWithNameTooLong()
        {
            Assert.Equal([EventMessages.EventImageNameTooLong], Messages(File(new string('n', 97) + ".png", _png)));
        }

        [Theory]
        [InlineData("a.gif")]
        [InlineData("a.svg")]
        [InlineData("a")]
        [InlineData("a.png.exe")]
        public void Photos_WrongExtension_FailsWithInvalidType(string name)
        {
            Assert.Equal([EventMessages.EventImageInvalidType], Messages(File(name, _png)));
        }

        [Fact]
        public void Photos_FakeSignature_FailsWithInvalidType()
        {
            Assert.Equal([EventMessages.EventImageInvalidType], Messages(File("a.png", "<svg onload=alert(1)>"u8.ToArray())));
        }

        [Fact]
        public void Photos_JpegContentWithPngExtension_FailsWithInvalidType()
        {
            Assert.Equal([EventMessages.EventImageInvalidType], Messages(File("a.png", _jpeg)));
        }
    }
}
