namespace CatholicConnect.Parish.Application.Tests.Services.DocumentLibrary
{
    /// <summary>
    /// Tests for <see cref="PdfWatermarker"/> and <see cref="PdfFallbackFontResolver"/> (phase DC4): a generated two-page PDF keeps its two pages and every
    /// page carries the watermark text (diagonal and footer) in a content stream with a transparency state; a tiny generated PNG becomes a valid one-page
    /// PDF of the image's size with the text; without the footer the text is drawn once per page; a faint watermark keeps a readable footer; a turned page (/Rotate) is drawn in the viewer's coordinates; a media type that is not a PDF or an image, or bytes that
    /// are not a PDF, throw; the fallback resolver answers the Segoe WP faces of the PDFsharp package.
    /// </summary>
    public class PdfWatermarkerTests
    {
        /// <summary>The watermark text of the tests.</summary>
        private const string Text = "Viewed by Mary Thomas · 15/12/2026 10:42 AM UTC";

        /// <summary>A 2 x 1 RGB PNG (one red and one blue pixel), generated once.</summary>
        private static readonly byte[] _png = BuildPng();

        /// <summary>The watermarker under test.</summary>
        private readonly PdfWatermarker _watermarker = new();

        /// <summary>Sets the PDFsharp fonts once for the test process, as the Parish API does at start-up.</summary>
        public PdfWatermarkerTests()
        {
            PdfWatermarker.ConfigureFonts();
        }

        /// <summary>The watermark of the tests.</summary>
        /// <param name="includeFooter">Whether the footer line is drawn.</param>
        /// <returns>The watermark.</returns>
        private static DocumentWatermarkDTO Watermark(bool includeFooter = true)
        {
            return new DocumentWatermarkDTO { Text = Text, Opacity = 0.25, IncludeFooter = includeFooter };
        }

        /// <summary>Builds a PDF of empty A4 pages with PDFsharp.</summary>
        /// <param name="pages">The number of pages.</param>
        /// <returns>The PDF bytes.</returns>
        private static byte[] BuildPdf(int pages)
        {
            using var document = new PdfDocument();
            for (int index = 0; index < pages; index++)
            {
                document.AddPage();
            }

            using var output = new MemoryStream();
            document.Save(output);
            return output.ToArray();
        }

        /// <summary>Builds a 2 x 1 RGB PNG: signature, IHDR, one zlib IDAT (filter 0 per row) and IEND, each chunk with its CRC-32.</summary>
        /// <returns>The PNG bytes.</returns>
        private static byte[] BuildPng()
        {
            using var raw = new MemoryStream();
            using (var zlib = new System.IO.Compression.ZLibStream(raw, System.IO.Compression.CompressionLevel.Optimal, true))
            {
                zlib.Write([0, 255, 0, 0, 0, 0, 255]);
            }

            using var png = new MemoryStream();
            png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
            WriteChunk(png, "IHDR", [0, 0, 0, 2, 0, 0, 0, 1, 8, 2, 0, 0, 0]);
            WriteChunk(png, "IDAT", raw.ToArray());
            WriteChunk(png, "IEND", []);
            return png.ToArray();
        }

        /// <summary>Writes one PNG chunk: the big-endian length, the type, the data and the CRC-32 of the type and the data.</summary>
        /// <param name="png">The PNG stream.</param>
        /// <param name="type">The chunk type.</param>
        /// <param name="data">The chunk data.</param>
        private static void WriteChunk(MemoryStream png, string type, byte[] data)
        {
            byte[] typeBytes = Encoding.ASCII.GetBytes(type);
            byte[] length = BitConverter.GetBytes(data.Length);
            byte[] body = [.. typeBytes, .. data];
            uint crc = 0xFFFFFFFF;
            foreach (byte value in body)
            {
                crc ^= value;
                for (int bit = 0; bit < 8; bit++)
                {
                    crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
                }
            }

            crc ^= 0xFFFFFFFF;
            byte[] crcBytes = BitConverter.GetBytes(crc);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(length);
                Array.Reverse(crcBytes);
            }

            png.Write(length);
            png.Write(body);
            png.Write(crcBytes);
        }

        /// <summary>The text of every content stream of a page (decoded, as Latin-1).</summary>
        /// <param name="page">The page.</param>
        /// <returns>The content text.</returns>
        private static string ContentOf(PdfPage page)
        {
            var text = new StringBuilder();
            for (int index = 0; index < page.Contents.Elements.Count; index++)
            {
                var stream = page.Contents.Elements.GetDictionary(index)?.Stream;
                if (stream is not null)
                {
                    text.Append(Encoding.Latin1.GetString(stream.UnfilteredValue));
                }
            }

            return text.ToString();
        }

        /// <summary>The number of times a text occurs in another.</summary>
        /// <param name="text">The text searched.</param>
        /// <param name="part">The text counted.</param>
        /// <returns>The count.</returns>
        private static int CountOf(string text, string part)
        {
            int count = 0;
            for (int index = text.IndexOf(part, StringComparison.Ordinal); index >= 0; index = text.IndexOf(part, index + part.Length, StringComparison.Ordinal))
            {
                count++;
            }

            return count;
        }

        /// <summary>A two-page PDF keeps its pages and each page carries the text twice (diagonal and footer) with a transparency state.</summary>
        [Fact]
        public void Watermark_Pdf_KeepsThePagesAndDrawsTheText()
        {
            byte[] result = _watermarker.Watermark(BuildPdf(2), DocumentLimits.PdfContentType, Watermark());

            using var document = PdfReader.Open(new MemoryStream(result), PdfDocumentOpenMode.Import);
            Assert.Equal(2, document.PageCount);
            Assert.All(document.Pages.Cast<PdfPage>(), page =>
            {
                string content = ContentOf(page);
                Assert.Equal(2, CountOf(content, "Viewed by Mary Thomas"));
                Assert.Contains(" cm", content, StringComparison.Ordinal);
            });
            Assert.Contains("/ca", Encoding.Latin1.GetString(result), StringComparison.Ordinal);
        }

        /// <summary>
        /// A page shown turned (/Rotate 90, 180, 270 or -90) keeps its turn and its text, and the drawing is turned with it: the content carries the
        /// quarter-turn or half-turn matrix that puts the watermark in the coordinates the viewer sees (PDFsharp may write a zero as -0); an upright page carries none.
        /// </summary>
        /// <param name="rotate">The /Rotate value of the page.</param>
        /// <param name="turnMatrix">The start of the turn matrix expected in the content, or empty when none is expected.</param>
        [Theory]
        [InlineData(0, "")]
        [InlineData(90, "0 1 -1 0 ")]
        [InlineData(180, "-1 0 0 -1 ")]
        [InlineData(270, "0 -1 1 0 ")]
        [InlineData(-90, "0 -1 1 0 ")]
        public void Watermark_RotatedPage_DrawsInTheViewersCoordinates(int rotate, string turnMatrix)
        {
            ArgumentNullException.ThrowIfNull(turnMatrix);
            byte[] pdf;
            using (var source = new PdfDocument())
            {
                source.AddPage().Rotate = rotate;
                using var buffer = new MemoryStream();
                source.Save(buffer);
                pdf = buffer.ToArray();
            }

            byte[] result = _watermarker.Watermark(pdf, DocumentLimits.PdfContentType, Watermark());

            using var document = PdfReader.Open(new MemoryStream(result), PdfDocumentOpenMode.Import);
            var page = document.Pages[0];
            Assert.Equal(rotate, page.Rotate);
            string content = ContentOf(page);
            Assert.Equal(2, CountOf(content, "Viewed by Mary Thomas"));
            string[] turns = ["0 1 -1 0 ", "-1 0 0 -1 ", "0 -1 1 0 "];
            string[] found = [.. content.Split('\n').Select(line => (" " + line.Trim()).Replace(" -0 ", " 0 ", StringComparison.Ordinal).Replace(" -0 ", " 0 ", StringComparison.Ordinal).TrimStart()).Where(line => line.EndsWith(" cm", StringComparison.Ordinal) && turns.Any(turn => line.StartsWith(turn, StringComparison.Ordinal)))];
            if (turnMatrix.Length == 0)
            {
                Assert.Empty(found);
            }
            else
            {
                Assert.Contains(found, line => line.StartsWith(turnMatrix, StringComparison.Ordinal));
            }
        }

        /// <summary>At a faint opacity (0.25) the footer is drawn at least at 0.6 so it stays readable: the PDF carries both transparency values.</summary>
        [Fact]
        public void Watermark_FaintOpacity_KeepsTheFooterReadable()
        {
            string pdf = Encoding.Latin1.GetString(_watermarker.Watermark(BuildPdf(1), DocumentLimits.PdfContentType, Watermark()));

            Assert.Matches(@"/ca 0\.2\d*", pdf);
            Assert.Matches(@"/ca 0\.6\d*", pdf);
        }

        /// <summary>Without the footer the text is drawn once per page.</summary>
        [Fact]
        public void Watermark_NoFooter_DrawsTheTextOnce()
        {
            byte[] result = _watermarker.Watermark(BuildPdf(1), DocumentLimits.PdfContentType, Watermark(includeFooter: false));

            using var document = PdfReader.Open(new MemoryStream(result), PdfDocumentOpenMode.Import);
            Assert.Equal(1, CountOf(ContentOf(document.Pages[0]), "Viewed by Mary Thomas"));
        }

        /// <summary>A PNG becomes a valid one-page PDF of the image's size with the image and the text.</summary>
        [Fact]
        public void Watermark_Png_BecomesAOnePagePdf()
        {
            byte[] result = _watermarker.Watermark(_png, DocumentLimits.PngContentType, Watermark());

            Assert.Equal("%PDF", Encoding.ASCII.GetString(result, 0, 4));
            using var document = PdfReader.Open(new MemoryStream(result), PdfDocumentOpenMode.Import);
            Assert.Equal(1, document.PageCount);
            var page = document.Pages[0];
            Assert.True(page.Width.Point > 0 && page.Height.Point > 0);
            Assert.Equal(2 * page.Height.Point, page.Width.Point, 3);
            string content = ContentOf(page);
            Assert.Contains("Do", content, StringComparison.Ordinal);
            Assert.Contains("Viewed by Mary Thomas", content, StringComparison.Ordinal);
        }

        /// <summary>A media type that is not a PDF or an image throws; bytes that are not a PDF throw.</summary>
        [Fact]
        public void Watermark_UnsupportedOrUnreadable_Throws()
        {
            Assert.Throws<NotSupportedException>(() => _watermarker.Watermark(BuildPdf(1), DocumentLimits.DocxContentType, Watermark()));
            Assert.ThrowsAny<Exception>(() => _watermarker.Watermark(Encoding.ASCII.GetBytes("not a pdf at all"), DocumentLimits.PdfContentType, Watermark()));
        }

        /// <summary>The fallback resolver answers the regular or bold Segoe WP face and its font data.</summary>
        [Fact]
        public void FallbackFontResolver_AnswersTheSegoeWpFaces()
        {
            var resolver = new PdfFallbackFontResolver();

            Assert.Equal(PdfFallbackFontResolver.RegularFace, resolver.ResolveTypeface("Arial", false, false)!.FaceName);
            Assert.Equal(PdfFallbackFontResolver.BoldFace, resolver.ResolveTypeface("Any", true, true)!.FaceName);
            Assert.NotEmpty(resolver.GetFont(PdfFallbackFontResolver.RegularFace)!);
            Assert.NotEmpty(resolver.GetFont(PdfFallbackFontResolver.BoldFace)!);
        }
    }
}
