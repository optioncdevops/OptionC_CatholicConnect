namespace CatholicConnect.Parish.Infrastructure.Pdf
{
    /// <summary>
    /// IPdfWatermarker with PDFsharp 6.2.4 (MIT licence; the 6.5 line is AGPL and is not used). It opens the PDF (or a new one-page PDF holding the image)
    /// in memory, draws the text on every page in a light, semi-transparent grey (an XSolidBrush with an alpha: PDFsharp writes a /ca graphics state) and
    /// saves to a new array. Drawing text needs a font: ConfigureFonts sets the PDFsharp font settings once for the process at start-up. Stateless:
    /// registered once as a singleton.
    /// </summary>
    public sealed class PdfWatermarker: IPdfWatermarker
    {
        /// <summary>The font family of the watermark (a Windows core font; any other host gets the fallback face of PdfFallbackFontResolver).</summary>
        private const string FontFamily = "Arial";

        /// <summary>The font size the text is measured at before the diagonal size is worked out.</summary>
        private const double MeasureFontSize = 10;

        /// <summary>The share of the page diagonal the diagonal text spans.</summary>
        private const double DiagonalShare = 0.7;

        /// <summary>The smallest font size of the diagonal text.</summary>
        private const double MinDiagonalFontSize = 10;

        /// <summary>The largest font size of the diagonal text.</summary>
        private const double MaxDiagonalFontSize = 72;

        /// <summary>The font size of the footer line.</summary>
        private const double FooterFontSize = 7;

        /// <summary>The distance of the footer line from the foot of the page, in points.</summary>
        private const double FooterMargin = 8;

        /// <summary>The grey level of the text (red, green and blue alike).</summary>
        private const int GreyLevel = 96;

        /// <summary>The alpha of a fully opaque colour.</summary>
        private const int OpaqueAlpha = 255;

        /// <summary>Degrees in half a turn (radians to degrees).</summary>
        private const double HalfTurnDegrees = 180;

        /// <summary>The smallest opacity of the footer line, so the small text stays readable when the diagonal text is set faint.</summary>
        private const double FooterMinOpacity = 0.6;

        /// <summary>Degrees in a full turn (normalises the /Rotate value of a page).</summary>
        private const int FullTurnDegrees = 360;

        /// <summary>A page shown turned a quarter turn clockwise (/Rotate 90).</summary>
        private const int QuarterTurnDegrees = 90;

        /// <summary>A page shown upside down (/Rotate 180).</summary>
        private const int UpsideDownDegrees = 180;

        /// <summary>A page shown turned three quarters clockwise (/Rotate 270).</summary>
        private const int ThreeQuarterTurnDegrees = 270;

        /// <summary>Guards the one-time font set-up.</summary>
        private static readonly Lock _fontLock = new();

        /// <summary>Whether ConfigureFonts has run in this process.</summary>
        private static bool _fontsConfigured;

        /// <summary>
        /// Sets the PDFsharp font settings once for the process; a second call does nothing (PDFsharp allows the settings to be set only once, before the
        /// first font is used).
        /// </summary>
        /// <remarks>
        /// Purpose: Called by the Parish API at start-up (ServiceExtension, with the registration of IPdfWatermarker), never per request.
        /// Business Logic: Under Windows PDFsharp resolves the core fonts (Arial) from the Windows font folder (GlobalFontSettings.UseWindowsFontsUnderWindows);
        /// on any other host, or when a face is missing, PDFsharp asks the fallback resolver, PdfFallbackFontResolver, which answers the Segoe WP faces that
        /// ship inside the PDFsharp package (PdfSharp.WPFonts), so no font file is installed or embedded in the repository.
        /// </remarks>
        public static void ConfigureFonts()
        {
            lock (_fontLock)
            {
                if (_fontsConfigured)
                {
                    return;
                }

                GlobalFontSettings.UseWindowsFontsUnderWindows = true;
                GlobalFontSettings.FallbackFontResolver ??= new PdfFallbackFontResolver();
                _fontsConfigured = true;
            }
        }

        /// <summary>
        /// Draws the watermark on every page and returns the new PDF.
        /// </summary>
        /// <remarks>
        /// Purpose: The View Only preview of the Documents Center (phase DC4); a personalised PDF arrives already filled.
        /// Business Logic: A JPEG or PNG is drawn on a new page of the image's size in points; a PDF is opened for change. On each page the text is drawn
        /// centred, rotated along the diagonal from the lower left to the upper right, at the size that spans DiagonalShare of the diagonal (within
        /// MinDiagonalFontSize to MaxDiagonalFontSize), in bold grey with the given opacity; with IncludeFooter the same text is written small and centred
        /// above the foot of the page, at least FooterMinOpacity so it stays readable. A page with a /Rotate of 90, 180 or 270 is drawn in the coordinates the viewer sees (PDFsharp does not turn them), so the diagonal and the footer sit the same way on every page. The text uses the automatic font encoding (WinAnsi for Latin text, Unicode otherwise).
        /// Response Details: The watermarked PDF. Throws when the bytes are not a readable file of the media type, or the media type is not a PDF, JPEG or PNG.
        /// </remarks>
        /// <param name="content">The file: a PDF, a JPEG or a PNG.</param>
        /// <param name="contentType">The media type stored with the file.</param>
        /// <param name="watermark">The text, the opacity and the footer choice.</param>
        /// <returns>The watermarked PDF file.</returns>
        public byte[] Watermark(byte[] content, string contentType, DocumentWatermarkDTO watermark)
        {
            ArgumentNullException.ThrowIfNull(content);
            ArgumentNullException.ThrowIfNull(watermark);
            bool isImage = string.Equals(contentType, DocumentLimits.JpegContentType, StringComparison.OrdinalIgnoreCase) || string.Equals(contentType, DocumentLimits.PngContentType, StringComparison.OrdinalIgnoreCase);
            if (!isImage && !string.Equals(contentType, DocumentLimits.PdfContentType, StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException(contentType);
            }

            using var input = new MemoryStream(content, false);
            using var document = isImage ? new PdfDocument() : PdfReader.Open(input, PdfDocumentOpenMode.Modify);
            if (isImage)
            {
                using var image = XImage.FromStream(input);
                var imagePage = document.AddPage();
                imagePage.Width = XUnit.FromPoint(image.PointWidth);
                imagePage.Height = XUnit.FromPoint(image.PointHeight);
                using var imageGraphics = XGraphics.FromPdfPage(imagePage);
                imageGraphics.DrawImage(image, 0, 0, image.PointWidth, image.PointHeight);
            }

            var brush = new XSolidBrush(XColor.FromArgb((int)Math.Round(watermark.Opacity * OpaqueAlpha), GreyLevel, GreyLevel, GreyLevel));
            var footerBrush = new XSolidBrush(XColor.FromArgb((int)Math.Round(Math.Max(watermark.Opacity, FooterMinOpacity) * OpaqueAlpha), GreyLevel, GreyLevel, GreyLevel));
            var fontOptions = new XPdfFontOptions(PdfFontEncoding.Automatic);
            var footerFont = new XFont(FontFamily, FooterFontSize, XFontStyleEx.Regular, fontOptions);
            var probeFont = new XFont(FontFamily, MeasureFontSize, XFontStyleEx.Bold, fontOptions);
            foreach (var page in document.Pages)
            {
                using var graphics = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append);
                double width = graphics.PageSize.Width;
                double height = graphics.PageSize.Height;
                int rotate = ((page.Rotate % FullTurnDegrees) + FullTurnDegrees) % FullTurnDegrees;
                if (rotate == QuarterTurnDegrees)
                {
                    graphics.MultiplyTransform(new XMatrix(0, -1, 1, 0, 0, height));
                    (width, height) = (height, width);
                }
                else if (rotate == UpsideDownDegrees)
                {
                    graphics.MultiplyTransform(new XMatrix(-1, 0, 0, -1, width, height));
                }
                else if (rotate == ThreeQuarterTurnDegrees)
                {
                    graphics.MultiplyTransform(new XMatrix(0, 1, -1, 0, width, 0));
                    (width, height) = (height, width);
                }

                double diagonal = Math.Sqrt((width * width) + (height * height));
                double textWidth = Math.Max(graphics.MeasureString(watermark.Text, probeFont).Width, 1);
                double fontSize = Math.Clamp(MeasureFontSize * diagonal * DiagonalShare / textWidth, MinDiagonalFontSize, MaxDiagonalFontSize);
                var font = new XFont(FontFamily, fontSize, XFontStyleEx.Bold, fontOptions);
                var centre = new XPoint(width / 2, height / 2);
                var state = graphics.Save();
                graphics.RotateAtTransform(-Math.Atan2(height, width) * HalfTurnDegrees / Math.PI, centre);
                graphics.DrawString(watermark.Text, font, brush, centre, XStringFormats.Center);
                graphics.Restore(state);
                if (watermark.IncludeFooter)
                {
                    graphics.DrawString(watermark.Text, footerFont, footerBrush, new XPoint(width / 2, height - FooterMargin), XStringFormats.BottomCenter);
                }
            }

            using var output = new MemoryStream();
            document.Save(output);
            return output.ToArray();
        }
    }
}
