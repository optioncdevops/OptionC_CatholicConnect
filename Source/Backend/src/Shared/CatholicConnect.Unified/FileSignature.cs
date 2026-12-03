namespace CatholicConnect.Unified
{
    /// <summary>
    /// Recognises an uploaded document by its first bytes (never by its name or the content type the browser sent): PDF, PNG and JPEG, the formats of URD 10.1 that every
    /// portal accepts for papers and certificates.
    /// </summary>
    public static class FileSignature
    {
        /// <summary>The number of bytes read to recognise a file.</summary>
        public const int HeaderLength = 8;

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
            ArgumentNullException.ThrowIfNull(file);
            byte[] header = new byte[HeaderLength];
            int read;
            using (var stream = file.OpenReadStream())
            {
                read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
            }

            return DetectDocument(header.AsSpan(0, read));
        }
    }
}
