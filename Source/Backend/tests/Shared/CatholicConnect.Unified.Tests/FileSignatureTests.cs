namespace CatholicConnect.Unified.Tests
{
    /// <summary>
    /// Tests for <see cref="FileSignature"/>: a PDF, PNG or JPEG is recognised from its first bytes whatever its name, anything else (or a short file) is not, and an uploaded file is read
    /// the same way.
    /// </summary>
    public class FileSignatureTests
    {
        [Theory]
        [InlineData(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31 }, ".pdf", FileSignature.PdfContentType)]
        [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, ".png", FileSignature.PngContentType)]
        [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, ".jpg", FileSignature.JpegContentType)]
        public void DetectDocument_KnownHeader_ReturnsItsType(byte[] header, string extension, string contentType)
        {
            Assert.Equal((extension, contentType), FileSignature.DetectDocument(header));
        }

        [Theory]
        [InlineData(new byte[] { 0x4D, 0x5A, 0x90, 0x00 })]
        [InlineData(new byte[] { 0x89, 0x50, 0x4E })]
        [InlineData(new byte[] { })]
        public void DetectDocument_OtherOrShortHeader_ReturnsNull(byte[] header)
        {
            Assert.Null(FileSignature.DetectDocument(header));
        }

        [Fact]
        public async Task DetectDocumentAsync_PdfNamedAsImage_IsAPdf()
        {
            byte[] content = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37, 0x0A];
            var file = new FormFile(new MemoryStream(content), 0, content.Length, "file", "photo.png");

            var type = await FileSignature.DetectDocumentAsync(file);

            Assert.Equal(".pdf", type?.Extension);
        }
    }
}
