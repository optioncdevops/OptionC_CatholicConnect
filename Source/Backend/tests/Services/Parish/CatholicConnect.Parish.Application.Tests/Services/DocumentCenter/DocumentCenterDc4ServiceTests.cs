namespace CatholicConnect.Parish.Application.Tests.Services.DocumentCenter
{
    /// <summary>
    /// Tests for the phase DC4 behaviour of <see cref="DocumentCenterService"/> and of <see cref="DocumentWatermarkSetting"/>: the preview of a View Only
    /// document (or one whose access mode is not known yet) is watermarked with the token user's name and the server time and served as a PDF (an image
    /// too, a personalised PDF after it is filled); a View And Download preview, every download and a disabled setting are not watermarked; a watermark
    /// failure answers 500, is logged and records nothing; the setting clamps the opacity.
    /// </summary>
    public class DocumentCenterDc4ServiceTests
    {
        /// <summary>The first bytes of a PDF file.</summary>
        private static readonly byte[] _pdf = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x37];

        /// <summary>The fake repository.</summary>
        private readonly FakeDocumentCenterRepository _repository = new();

        /// <summary>The fake file store.</summary>
        private readonly FakeFileHandlerService _files = new();

        /// <summary>The fake PDF filler.</summary>
        private readonly FakePdfFormFiller _pdfFiller = new();

        /// <summary>The fake watermarker.</summary>
        private readonly FakePdfWatermarker _watermarker = new();

        /// <summary>The recording logger.</summary>
        private readonly MessageLogger<DocumentCenterService> _logger = new();

        /// <summary>Gets configured opacities with the value the setting keeps.</summary>
        public static TheoryData<double, double> Opacities { get; } = new()
        {
            { 0.3, 0.3 },
            { 0.15, 0.15 },
            { 0.5, 0.5 },
            { 0.01, DocumentWatermarkSetting.MinOpacity },
            { -1, DocumentWatermarkSetting.MinOpacity },
            { 0.9, DocumentWatermarkSetting.MaxOpacity },
            { double.NaN, DocumentWatermarkSetting.DefaultOpacity }
        };

        /// <summary>A parishioner of parish 12 named Mary Thomas.</summary>
        /// <param name="firstName">The first name in the token.</param>
        /// <param name="lastName">The last name in the token.</param>
        /// <param name="userName">The user name in the token.</param>
        /// <returns>The user context.</returns>
        private static UserContextData Mary(string firstName = "Mary", string lastName = "Thomas", string userName = "mary.thomas")
        {
            return new UserContextData { UserId = 7, ParishId = 12, RoleId = 10, UserDetails = [new UserDetails { UserId = 7, FirstName = firstName, LastName = lastName, UserName = userName, IsActive = true }] };
        }

        /// <summary>Creates the service over the fakes.</summary>
        /// <param name="setting">The watermark setting, or null for the defaults (enabled, opacity 0.25, footer).</param>
        /// <param name="user">The signed-in user, or null for Mary Thomas.</param>
        /// <returns>The service.</returns>
        private DocumentCenterService Service(DocumentWatermarkSetting? setting = null, UserContextData? user = null)
        {
            return new DocumentCenterService(_repository, _files, _pdfFiller, _watermarker, Options.Create(setting ?? new DocumentWatermarkSetting()), user ?? Mary(), _logger);
        }

        /// <summary>Stores the fake repository's file under the parish folder and sets its access mode and media type.</summary>
        /// <param name="accessMode">The access mode of the document.</param>
        /// <param name="contentType">The media type stored with the file.</param>
        private void StoreFile(byte accessMode, string contentType = DocumentLimits.PdfContentType)
        {
            _repository.File!.AccessMode = accessMode;
            _repository.File.ContentType = contentType;
            _files.Files[$"{Path.Combine(ParishFilePaths.DocumentFolder, "12")}/stored.pdf"] = _pdf;
        }

        /// <summary>The number of recorded previews and downloads.</summary>
        /// <returns>The number of RecordActivityAsync calls.</returns>
        private int Recorded()
        {
            return _repository.Calls.Count(call => call == nameof(IDocumentCenterRepository.RecordActivityAsync));
        }

        /// <summary>A View Only preview is watermarked with the token user's name and the UTC time, served as a PDF and recorded.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewDocumentAsync_ViewOnly_ServesTheWatermarkedPdf()
        {
            StoreFile(DocumentLimits.AccessModeViewOnly);

            var result = await Service().PreviewDocumentAsync(4, null);

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal((ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(FakePdfWatermarker.Watermarked, file.Content);
            Assert.Equal(DocumentLimits.PdfContentType, file.ContentType);
            Assert.True(string.IsNullOrEmpty(file.FileName));
            Assert.Equal(_pdf, _watermarker.ReceivedContent);
            var watermark = _watermarker.ReceivedWatermark!;
            Assert.StartsWith("Viewed by Mary Thomas · ", watermark.Text, StringComparison.Ordinal);
            Assert.EndsWith(" UTC", watermark.Text, StringComparison.Ordinal);
            Assert.Contains(ConversionHelper.FormatDate(DateTime.UtcNow), watermark.Text, StringComparison.Ordinal);
            Assert.Equal((DocumentWatermarkSetting.DefaultOpacity, true), (watermark.Opacity, watermark.IncludeFooter));
            Assert.Equal(1, Recorded());
        }

        /// <summary>A View Only image is sent to the watermarker with its own media type and served as a PDF.</summary>
        /// <param name="contentType">The media type of the image.</param>
        /// <returns>A task.</returns>
        [Theory]
        [InlineData(DocumentLimits.JpegContentType)]
        [InlineData(DocumentLimits.PngContentType)]
        public async Task PreviewDocumentAsync_ViewOnlyImage_ServesAPdf(string contentType)
        {
            StoreFile(DocumentLimits.AccessModeViewOnly, contentType);

            var result = await Service().PreviewDocumentAsync(4, null);

            Assert.Equal(DocumentLimits.PdfContentType, Assert.IsType<FileDownloadResult>(result.ResultData).ContentType);
            Assert.Equal(contentType, _watermarker.ReceivedContentType);
        }

        /// <summary>A personalised View Only PDF is filled first, then watermarked.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewDocumentAsync_ViewOnlyPersonalised_FillsThenWatermarks()
        {
            StoreFile(DocumentLimits.AccessModeViewOnly);
            _repository.File!.IsPersonalised = true;
            _repository.Personalisation = new DocumentPersonalisationResult
            {
                FieldMap = [new DocumentFieldMapResult { DocumentFileId = 9, FieldName = "name", DataKey = DocumentPersonalisationKeys.MemberFirstName }],
                Data = new DocumentPersonalDataResult { FirstName = "Mary" }
            };

            var result = await Service().PreviewDocumentAsync(4, null);

            Assert.Equal(FakePdfWatermarker.Watermarked, Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Equal(FakePdfFormFiller.Filled, _watermarker.ReceivedContent);
        }

        /// <summary>An access mode the procedure did not send (0, before script 923) is treated as View Only: the preview is watermarked.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewDocumentAsync_AccessModeUnknown_IsWatermarked()
        {
            StoreFile(0);

            var result = await Service().PreviewDocumentAsync(4, null);

            Assert.Equal(FakePdfWatermarker.Watermarked, Assert.IsType<FileDownloadResult>(result.ResultData).Content);
            Assert.Equal(1, _watermarker.Calls);
        }

        /// <summary>The viewer's name falls back to the user name, then to the user id, when the token has no first or last name.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewDocumentAsync_NoName_UsesTheUserNameThenTheId()
        {
            StoreFile(DocumentLimits.AccessModeViewOnly);

            await Service(user: Mary(" ", string.Empty)).PreviewDocumentAsync(4, null);
            string byUserName = _watermarker.ReceivedWatermark!.Text;
            await Service(user: Mary(string.Empty, string.Empty, string.Empty)).PreviewDocumentAsync(4, null);
            string byId = _watermarker.ReceivedWatermark!.Text;

            Assert.StartsWith("Viewed by mary.thomas · ", byUserName, StringComparison.Ordinal);
            Assert.StartsWith("Viewed by 7 · ", byId, StringComparison.Ordinal);
        }

        /// <summary>A View And Download preview and its download are served unchanged, with the stored media type.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewAndDownload_ViewAndDownload_AreNotWatermarked()
        {
            StoreFile(DocumentLimits.AccessModeViewAndDownload, DocumentLimits.PngContentType);
            var service = Service();

            var preview = Assert.IsType<FileDownloadResult>((await service.PreviewDocumentAsync(4, null)).ResultData);
            var download = Assert.IsType<FileDownloadResult>((await service.DownloadDocumentAsync(4, null)).ResultData);

            Assert.Equal((_pdf, DocumentLimits.PngContentType), (preview.Content, preview.ContentType));
            Assert.Equal((_pdf, DocumentLimits.PngContentType), (download.Content, download.ContentType));
            Assert.Equal(0, _watermarker.Calls);
        }

        /// <summary>With the setting disabled a View Only preview is served as in phase DC3.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewDocumentAsync_Disabled_IsNotWatermarked()
        {
            StoreFile(DocumentLimits.AccessModeViewOnly, DocumentLimits.JpegContentType);

            var result = await Service(new DocumentWatermarkSetting { Enabled = false }).PreviewDocumentAsync(4, null);

            var file = Assert.IsType<FileDownloadResult>(result.ResultData);
            Assert.Equal((_pdf, DocumentLimits.JpegContentType), (file.Content, file.ContentType));
            Assert.Equal(0, _watermarker.Calls);
        }

        /// <summary>The setting's footer choice and opacity reach the watermarker.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewDocumentAsync_PassesTheSetting()
        {
            StoreFile(DocumentLimits.AccessModeViewOnly);

            await Service(new DocumentWatermarkSetting { Opacity = 0.4, IncludeFooter = false }).PreviewDocumentAsync(4, null);

            Assert.Equal((0.4, false), (_watermarker.ReceivedWatermark!.Opacity, _watermarker.ReceivedWatermark.IncludeFooter));
        }

        /// <summary>A watermark failure answers 500 without the file, is logged as an error and records no preview.</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewDocumentAsync_WatermarkFails_Returns500Logged()
        {
            StoreFile(DocumentLimits.AccessModeViewOnly);
            _watermarker.Throws = true;

            var result = await Service().PreviewDocumentAsync(4, null);

            Assert.Equal((ErrorCodes.InternalServerError, ErrorMessages.InternalServerError), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
            Assert.Equal([ParishLogMessages.DocumentWatermarkFailed], _logger.Entries.Where(entry => entry.Level == LogLevel.Error).Select(entry => entry.Template ?? string.Empty));
            Assert.Equal(0, Recorded());
        }

        /// <summary>A View Only file missing from the folder is still not found (not a watermark failure).</summary>
        /// <returns>A task.</returns>
        [Fact]
        public async Task PreviewDocumentAsync_ViewOnlyFileMissing_Returns404()
        {
            _repository.File!.AccessMode = DocumentLimits.AccessModeViewOnly;

            var result = await Service().PreviewDocumentAsync(4, null);

            Assert.Equal((ErrorCodes.NotFound, ErrorMessages.NoRecordFound), (result.StatusCode, result.StatusMessage));
            Assert.Equal(0, _watermarker.Calls);
        }

        /// <summary>The setting keeps an opacity inside its range, clamps one outside it and replaces a value that is not a number.</summary>
        /// <param name="configured">The configured opacity.</param>
        /// <param name="expected">The opacity kept.</param>
        [Theory]
        [MemberData(nameof(Opacities))]
        public void DocumentWatermarkSetting_Opacity_IsClamped(double configured, double expected)
        {
            Assert.Equal(expected, new DocumentWatermarkSetting { Opacity = configured }.Opacity);
        }

        /// <summary>The setting defaults to enabled, opacity 0.25 and a footer line.</summary>
        [Fact]
        public void DocumentWatermarkSetting_Defaults()
        {
            var setting = new DocumentWatermarkSetting();

            Assert.Equal((true, 0.25, true), (setting.Enabled, setting.Opacity, setting.IncludeFooter));
        }
    }
}
