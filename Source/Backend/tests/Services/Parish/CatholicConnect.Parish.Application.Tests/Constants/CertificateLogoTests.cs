namespace CatholicConnect.Parish.Application.Tests.Constants
{
    /// <summary>
    /// Tests for <see cref="CertificateLogo.AttachPastorSignatureAsync"/>: the parish priest's signature is read from Users/Signatures into the certificate header
    /// with its media type, a header without a signature stays empty and succeeds, a named but missing file leaves it empty and reports false, and null arguments
    /// throw.
    /// </summary>
    public class CertificateLogoTests
    {
        /// <summary>The file handler fake.</summary>
        private readonly Services.FakeFileHandlerService _files = new();

        [Fact]
        public async Task AttachPastorSignatureAsync_NoSignatureNamed_LeavesTheHeaderEmptyAndReturnsTrue()
        {
            var parish = new CertificateParishResult();

            bool attached = await _files.AttachPastorSignatureAsync(parish);

            Assert.True(attached);
            Assert.Null(parish.PastorSignature);
            Assert.Null(parish.PastorSignatureContentType);
        }

        [Theory]
        [InlineData("sign.png")]
        [InlineData("SIGN.PNG")]
        public async Task AttachPastorSignatureAsync_PngStored_AttachesItAsPng(string name)
        {
            _files.Files[$"{DPCommonFilePaths.UserSignatureFolder}/{name}"] = [1, 2, 3];
            var parish = new CertificateParishResult { PastorSignatureFileName = name };

            bool attached = await _files.AttachPastorSignatureAsync(parish);

            Assert.True(attached);
            Assert.Equal([1, 2, 3], parish.PastorSignature);
            Assert.Equal(ParishFilePaths.PngContentType, parish.PastorSignatureContentType);
        }

        [Theory]
        [InlineData("sign.jpg")]
        [InlineData("sign.jpeg")]
        public async Task AttachPastorSignatureAsync_JpegStored_AttachesItAsJpeg(string name)
        {
            _files.Files[$"{DPCommonFilePaths.UserSignatureFolder}/{name}"] = [9];
            var parish = new CertificateParishResult { PastorSignatureFileName = name };

            bool attached = await _files.AttachPastorSignatureAsync(parish);

            Assert.True(attached);
            Assert.Equal([9], parish.PastorSignature);
            Assert.Equal(ParishFilePaths.JpegContentType, parish.PastorSignatureContentType);
        }

        [Fact]
        public async Task AttachPastorSignatureAsync_FileMissing_LeavesTheHeaderEmptyAndReturnsFalse()
        {
            var parish = new CertificateParishResult { PastorSignatureFileName = "gone.png", PastorSignature = [7], PastorSignatureContentType = "image/png" };

            bool attached = await _files.AttachPastorSignatureAsync(parish);

            Assert.False(attached);
            Assert.Null(parish.PastorSignature);
            Assert.Null(parish.PastorSignatureContentType);
        }

        [Fact]
        public async Task AttachPastorSignatureAsync_FileInTheLogoFolderOnly_IsNotUsed()
        {
            _files.Files[$"{ParishFilePaths.LogoFolder}/sign.png"] = [1];
            var parish = new CertificateParishResult { PastorSignatureFileName = "sign.png" };

            bool attached = await _files.AttachPastorSignatureAsync(parish);

            Assert.False(attached);
            Assert.Null(parish.PastorSignature);
        }

        [Fact]
        public async Task AttachPastorSignatureAsync_NullArguments_Throw()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => CertificateLogo.AttachPastorSignatureAsync(null!, new CertificateParishResult()));
            await Assert.ThrowsAsync<ArgumentNullException>(() => _files.AttachPastorSignatureAsync(null!));
        }
    }
}
