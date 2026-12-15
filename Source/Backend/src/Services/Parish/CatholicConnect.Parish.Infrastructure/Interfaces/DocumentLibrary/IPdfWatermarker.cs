namespace CatholicConnect.Parish.Infrastructure.Interfaces.DocumentLibrary
{
    /// <summary>
    /// The one place that stamps a watermark on a file served by the Documents Center (phase DC4, the preview of a View Only document). Everything happens
    /// in memory: nothing is written to the file folder. Implemented with PDFsharp (MIT) by PdfWatermarker, next to IPdfFormFiller.
    /// </summary>
    public interface IPdfWatermarker
    {
        /// <summary>
        /// Draws the watermark text diagonally across every page of a PDF (and, when asked, in a small footer line) and returns the new PDF; a JPEG or PNG
        /// image is first placed on one PDF page of the image's size, so the answer is always a PDF.
        /// </summary>
        /// <param name="content">The file: a PDF, a JPEG or a PNG.</param>
        /// <param name="contentType">The media type stored with the file (DocumentLimits.PdfContentType, JpegContentType or PngContentType).</param>
        /// <param name="watermark">The text, the opacity and the footer choice.</param>
        /// <returns>The watermarked PDF file. Throws when the bytes cannot be read as the given type or another media type is given (the caller decides).</returns>
        byte[] Watermark(byte[] content, string contentType, DocumentWatermarkDTO watermark);
    }
}
