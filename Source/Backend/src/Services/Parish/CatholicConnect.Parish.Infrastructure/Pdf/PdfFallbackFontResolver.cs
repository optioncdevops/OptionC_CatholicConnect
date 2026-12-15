namespace CatholicConnect.Parish.Infrastructure.Pdf
{
    /// <summary>
    /// The fallback font resolver of PDFsharp for the watermark (phase DC4): PDFsharp asks it when the platform cannot resolve a font (any host that is not
    /// Windows, or a face Windows does not have). Every family is answered with the Segoe WP faces that ship inside the PDFsharp 6.2.4 package
    /// (PdfSharp.WPFonts, MIT), regular or bold, italic simulated; nothing is read from the disk. Set once by PdfWatermarker.ConfigureFonts.
    /// </summary>
    public sealed class PdfFallbackFontResolver: IFontResolver
    {
        /// <summary>The face name of the regular Segoe WP font.</summary>
        public const string RegularFace = "SegoeWP";

        /// <summary>The face name of the bold Segoe WP font.</summary>
        public const string BoldFace = "SegoeWP-Bold";

        /// <summary>
        /// Answers the Segoe WP face for any family.
        /// </summary>
        /// <param name="familyName">The family asked for (ignored: every family gets Segoe WP).</param>
        /// <param name="bold">Whether bold is asked for (the bold face).</param>
        /// <param name="italic">Whether italic is asked for (simulated by PDFsharp).</param>
        /// <returns>The face to use.</returns>
        public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic)
        {
            return new FontResolverInfo(bold ? BoldFace : RegularFace, false, italic);
        }

        /// <summary>
        /// Answers the font file of a face returned by ResolveTypeface.
        /// </summary>
        /// <param name="faceName">The face name.</param>
        /// <returns>The TrueType data of the face (the regular face for a name this resolver did not give).</returns>
        public byte[]? GetFont(string faceName)
        {
            return string.Equals(faceName, BoldFace, StringComparison.Ordinal) ? FontDataHelper.SegoeWPBold : FontDataHelper.SegoeWP;
        }
    }
}
