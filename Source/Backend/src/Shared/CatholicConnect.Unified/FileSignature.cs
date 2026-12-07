namespace CatholicConnect.Unified
{
    /// <summary>
    /// Recognises an uploaded document by its first bytes (never by its name or the content type the browser sent): PDF, PNG and JPEG, the formats of URD 10.1 that every
    /// portal accepts for papers and certificates, and WebP for a portal that also accepts it (DetectDocumentOrWebp).
    /// </summary>
    public static class FileSignature
    {
        /// <summary>The number of bytes read to recognise a PDF, PNG or JPEG file.</summary>
        public const int HeaderLength = 8;

        /// <summary>The number of bytes read to recognise a WebP file ("RIFF", four size bytes, "WEBP").</summary>
        public const int WebpHeaderLength = 12;

        /// <summary>The offset of the "WEBP" bytes in a WebP file.</summary>
        public const int WebpMarkerOffset = 8;

        /// <summary>The content type of a WebP file.</summary>
        public const string WebpContentType = "image/webp";

        /// <summary>The content type of a PDF file.</summary>
        public const string PdfContentType = "application/pdf";

        /// <summary>The content type of a PNG file.</summary>
        public const string PngContentType = "image/png";

        /// <summary>The content type of a JPEG file.</summary>
        public const string JpegContentType = "image/jpeg";

        /// <summary>
        /// Gets the first bytes of a PDF file ("%PDF").
        /// </summary>
        public static ReadOnlySpan<byte> PdfMagic => [0x25, 0x50, 0x44, 0x46];

        /// <summary>
        /// Gets the first bytes of a PNG file.
        /// </summary>
        public static ReadOnlySpan<byte> PngMagic => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

        /// <summary>
        /// Gets the first bytes of a JPEG file.
        /// </summary>
        public static ReadOnlySpan<byte> JpegMagic => [0xFF, 0xD8, 0xFF];

        /// <summary>
        /// Gets the first bytes of a WebP file ("RIFF").
        /// </summary>
        public static ReadOnlySpan<byte> RiffMagic => [0x52, 0x49, 0x46, 0x46];

        /// <summary>
        /// Gets the bytes of a WebP file at WebpMarkerOffset ("WEBP").
        /// </summary>
        public static ReadOnlySpan<byte> WebpMarker => [0x57, 0x45, 0x42, 0x50];

        /// <summary>
        /// Gives the extension and the content type of a PDF, PNG or JPEG document from its first bytes.
        /// </summary>
        /// <param name="header">The first bytes of the file (HeaderLength bytes, or fewer for a short file).</param>
        /// <returns>The extension (with its dot) and the content type, or null when the bytes are none of the three.</returns>
        public static (string Extension, string ContentType)? DetectDocument(ReadOnlySpan<byte> header)
        {
            if (header.StartsWith(PdfMagic))
            {
                return (".pdf", PdfContentType);
            }

            if (header.StartsWith(PngMagic))
            {
                return (".png", PngContentType);
            }

            return header.StartsWith(JpegMagic) ? (".jpg", JpegContentType) : null;
        }

        /// <summary>
        /// Reads the first bytes of an uploaded file and gives its document type.
        /// </summary>
        /// <param name="file">The uploaded file.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The extension and the content type, or null when the file is no PDF, PNG or JPEG.</returns>
        public static async Task<(string Extension, string ContentType)?> DetectDocumentAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            return DetectDocument(await ReadHeaderAsync(file, HeaderLength, cancellationToken));
        }

        /// <summary>
        /// Gives the extension and the content type of a PDF, PNG, JPEG or WebP document from its first bytes.
        /// </summary>
        /// <param name="header">The first bytes of the file (WebpHeaderLength bytes, or fewer for a short file).</param>
        /// <returns>The extension (with its dot) and the content type, or null when the bytes are none of the four.</returns>
        public static (string Extension, string ContentType)? DetectDocumentOrWebp(ReadOnlySpan<byte> header)
        {
            if (header.Length >= WebpHeaderLength && header.StartsWith(RiffMagic) && header.Slice(WebpMarkerOffset, WebpMarker.Length).SequenceEqual(WebpMarker))
            {
                return (".webp", WebpContentType);
            }

            return DetectDocument(header);
        }

        /// <summary>
        /// Reads the first bytes of an uploaded file and gives its document type, WebP included.
        /// </summary>
        /// <param name="file">The uploaded file.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The extension and the content type, or null when the file is no PDF, PNG, JPEG or WebP.</returns>
        public static async Task<(string Extension, string ContentType)?> DetectDocumentOrWebpAsync(IFormFile file, CancellationToken cancellationToken = default)
        {
            return DetectDocumentOrWebp(await ReadHeaderAsync(file, WebpHeaderLength, cancellationToken));
        }

        /// <summary>
        /// Reads up to the given number of first bytes of an uploaded file.
        /// </summary>
        /// <param name="file">The uploaded file.</param>
        /// <param name="length">The most bytes to read.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The bytes read (fewer than the length for a short file).</returns>
        public static async Task<byte[]> ReadHeaderAsync(IFormFile file, int length, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(file);
            byte[] header = new byte[length];
            int read;
            using (var stream = file.OpenReadStream())
            {
                read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
            }

            return header[..read];
        }
    }
}
