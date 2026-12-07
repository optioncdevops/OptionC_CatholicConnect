namespace CatholicConnect.Core.Tests
{
    /// <summary>
    /// Tests for <see cref="FileLinkExtension.ServeFileLinkAsync"/>: a valid token for the same path answers the file inline, never cached; no token, a token for another path or a
    /// changed token answers 403 without reading a file; a file that is gone answers 404.
    /// </summary>
    public class FileLinkExtensionTests
    {
        private const string FilePath = "Seminary/Application/Documents/3/abc.pdf";
        private readonly FileLinkService _links = new(new Microsoft.AspNetCore.DataProtection.EphemeralDataProtectionProvider());
        private readonly OneFileHandler _files = new();

        [Fact]
        public async Task ServeFileLinkAsync_ValidToken_AnswersTheFileInlineAndUncached()
        {
            var link = _links.CreateLink(@"Seminary\Application\Documents\3\abc.pdf");
            var context = Request(link.Token);

            var result = await FileLinkExtension.ServeFileLinkAsync(context, FilePath, _links, _files);

            var file = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.FileContentHttpResult>(result);
            Assert.Equal("application/pdf", file.ContentType);
            Assert.Null(file.FileDownloadName);
            Assert.Equal(("Seminary/Application/Documents/3", "abc.pdf"), _files.LastRead);
            Assert.Equal("no-store, private", context.Response.Headers.CacheControl.ToString());
            Assert.Equal("nosniff", context.Response.Headers.XContentTypeOptions.ToString());
        }

        [Fact]
        public async Task ServeFileLinkAsync_NoToken_Answers403AndReadsNothing()
        {
            var result = await FileLinkExtension.ServeFileLinkAsync(Request(null), FilePath, _links, _files);

            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
            Assert.Null(_files.LastRead);
        }

        [Fact]
        public async Task ServeFileLinkAsync_TokenOfAnotherFile_Answers403AndReadsNothing()
        {
            var link = _links.CreateLink("Seminary/Application/Documents/3/abc.pdf");

            var result = await FileLinkExtension.ServeFileLinkAsync(Request(link.Token), "Seminary/Application/Documents/4/medical.pdf", _links, _files);

            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
            Assert.Null(_files.LastRead);
        }

        [Fact]
        public async Task ServeFileLinkAsync_ChangedToken_Answers403()
        {
            var link = _links.CreateLink("a/b.pdf");

            var result = await FileLinkExtension.ServeFileLinkAsync(Request(link.Token + "x"), "a/b.pdf", _links, _files);

            Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        }

        [Fact]
        public async Task ServeFileLinkAsync_FileGone_Answers404()
        {
            _files.Content = null;
            var link = _links.CreateLink("a/gone.png");

            var result = await FileLinkExtension.ServeFileLinkAsync(Request(link.Token), "a/gone.png", _links, _files);

            Assert.Equal(StatusCodes.Status404NotFound, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
        }

        /// <summary>
        /// Builds a request with the token in the query string, or none.
        /// </summary>
        /// <param name="token">The token, or null for none.</param>
        /// <returns>The request context.</returns>
        private static DefaultHttpContext Request(string? token)
        {
            var context = new DefaultHttpContext();
            if (token is not null)
            {
                context.Request.QueryString = QueryString.Create("token", token);
            }

            return context;
        }

        /// <summary>
        /// A file handler that answers one fixed file for any read and records the folder and name asked for; every other member is not used by the endpoint.
        /// </summary>
        private sealed class OneFileHandler: IFileHandlerService
        {
            /// <summary>Gets or sets the bytes every read answers; null for a missing file.</summary>
            public byte[]? Content { get; set; } = [0x25, 0x50, 0x44, 0x46];

            /// <summary>Gets the folder and name of the last read, or null when nothing was read.</summary>
            public (string Directory, string Name)? LastRead { get; private set; }

            /// <summary>Records the read and answers Content.</summary>
            /// <param name="directoryPath">The folder.</param>
            /// <param name="fileName">The file name.</param>
            /// <param name="cancellationToken">Not used.</param>
            /// <returns>Content.</returns>
            public Task<byte[]?> GetFileAsync(string directoryPath, string fileName, CancellationToken cancellationToken = default)
            {
                LastRead = (directoryPath, fileName);
                return Task.FromResult(Content);
            }

            /// <summary>Not used by the endpoint.</summary>
            /// <param name="file">Not used.</param>
            /// <param name="directoryPath">Not used.</param>
            /// <param name="fileName">Not used.</param>
            /// <param name="cancellationToken">Not used.</param>
            /// <returns>Never returns.</returns>
            public Task<string> SaveUniqueFileAsync(IFormFile file, string directoryPath, string? fileName = null, CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the endpoint.</summary>
            /// <param name="stream">Not used.</param>
            /// <param name="directoryPath">Not used.</param>
            /// <param name="fileName">Not used.</param>
            /// <param name="fileExtension">Not used.</param>
            /// <param name="cancellationToken">Not used.</param>
            /// <returns>Never returns.</returns>
            public Task<string> SaveUniqueFileAsync(Stream stream, string directoryPath, string? fileName, string fileExtension, CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the endpoint.</summary>
            /// <param name="file">Not used.</param>
            /// <param name="directoryPath">Not used.</param>
            /// <param name="cancellationToken">Not used.</param>
            /// <returns>Never returns.</returns>
            public Task<string> SaveFileWithOriginalNameAsync(IFormFile file, string directoryPath, CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the endpoint.</summary>
            /// <param name="file">Not used.</param>
            /// <param name="directoryPath">Not used.</param>
            /// <param name="fileName">Not used.</param>
            /// <param name="cancellationToken">Not used.</param>
            /// <returns>Never returns.</returns>
            public Task<string> SaveFileAsAsync(IFormFile file, string directoryPath, string fileName, CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the endpoint.</summary>
            /// <param name="file">Not used.</param>
            /// <param name="filePath">Not used.</param>
            /// <param name="cancellationToken">Not used.</param>
            /// <returns>Never returns.</returns>
            public Task<string> ReplaceFileAsync(IFormFile file, string filePath, CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the endpoint.</summary>
            /// <param name="filePath">Not used.</param>
            /// <returns>Never returns.</returns>
            public bool DeleteFile(string filePath)
            {
                throw new NotSupportedException();
            }

            /// <summary>Not used by the endpoint.</summary>
            /// <param name="sourcePath">Not used.</param>
            /// <param name="destinationDirectory">Not used.</param>
            /// <returns>Never returns.</returns>
            public string? MoveFile(string sourcePath, string destinationDirectory)
            {
                throw new NotSupportedException();
            }
        }
    }
}
