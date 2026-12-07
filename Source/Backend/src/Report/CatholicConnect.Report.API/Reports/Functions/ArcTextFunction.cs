namespace CatholicConnect.Report.API.Reports.Functions
{
    /// <summary>
    /// The report expression function ArcText(Text, Radius, FontSize, Height): draws the text along the top of a circle and returns it as a transparent
    /// PNG, for an XRPictureBox bound to ImageSource (a seal that carries the parish name round its ring, as on the Baptism Certificate). The canvas is
    /// 2 * (Radius + FontSize) pixels wide and Height pixels high; the centre of the circle is at its horizontal middle, Radius + FontSize from its top.
    /// The letters stand on the circle of Radius (their foot towards the centre), centred on the top. A text longer than MaxSpanDegrees of the circle is
    /// drawn smaller so it still fits. Registered once at start-up by ServiceExtension.AddReportingSetup.
    /// </summary>
    public sealed class ArcTextFunction: ICustomFunctionOperatorBrowsable
    {
        /// <summary>The name the function has in a report expression.</summary>
        public const string FunctionName = "ArcText";

        /// <summary>The widest arc the text may cover, in degrees; a longer text is drawn smaller.</summary>
        public const float MaxSpanDegrees = 200F;

        /// <summary>The gap added after each letter, as a share of the font size (the seal lettering is spaced out).</summary>
        public const float LetterSpacing = 0.03F;

        /// <summary>The share of a measured single-letter width that is the letter itself (a measurement adds padding on both sides).</summary>
        public const float GlyphWidthShare = 0.78F;

        /// <summary>The font of the letters.</summary>
        public const string FontFamily = "Georgia";

        /// <summary>Gets the colour of the letters (the navy of the certificate ink).</summary>
        public static Color InkColor { get; } = Color.FromArgb(14, 26, 72);

        /// <summary>Gets the name the function has in a report expression.</summary>
        public string Name => FunctionName;

        /// <summary>Gets the number of operands the function needs: Text, Radius, FontSize and Height.</summary>
        public int MinOperandCount => 4;

        /// <summary>Gets the number of operands the function takes: Text, Radius, FontSize and Height.</summary>
        public int MaxOperandCount => 4;

        /// <summary>Gets the text the expression editor shows for the function.</summary>
        public string Description => "ArcText(Text, Radius, FontSize, Height)\r\nDraws the text along the top of a circle (Radius and FontSize in pixels) on a transparent picture 2 * (Radius + FontSize) wide and Height high, for a picture box.";

        /// <summary>Gets the group the expression editor lists the function in.</summary>
        public FunctionCategory Category => FunctionCategory.Text;

        /// <summary>
        /// Tells the expression engine that the function returns the bytes of a PNG picture.
        /// </summary>
        /// <param name="operands">The types of the operands (not used).</param>
        /// <returns>The type byte[].</returns>
        public Type ResultType(params Type[] operands)
        {
            return typeof(byte[]);
        }

        /// <summary>
        /// Accepts exactly four operands.
        /// </summary>
        /// <param name="count">The number of operands.</param>
        /// <returns>True for four operands.</returns>
        public bool IsValidOperandCount(int count)
        {
            return count == MinOperandCount;
        }

        /// <summary>
        /// Accepts any operand type: the text is read as text and the sizes as numbers.
        /// </summary>
        /// <param name="operandIndex">The position of the operand.</param>
        /// <param name="operandCount">The number of operands.</param>
        /// <param name="type">The type of the operand.</param>
        /// <returns>Always true.</returns>
        public bool IsValidOperandType(int operandIndex, int operandCount, Type type)
        {
            return true;
        }

        /// <summary>
        /// Draws the text along the top of the circle.
        /// </summary>
        /// <remarks>
        /// Each letter is measured, the whole width is laid on the circle of Radius centred on the top (shrunk to MaxSpanDegrees when it is longer),
        /// and each letter is drawn rotated to the angle of its middle, its foot on the circle.
        /// </remarks>
        /// <param name="operands">Text, Radius, FontSize and Height.</param>
        /// <returns>The PNG bytes, or null when the text is empty or a size is not positive.</returns>
        public object? Evaluate(params object[] operands)
        {
            ArgumentNullException.ThrowIfNull(operands);
            string text = operands.Length > 0 ? ConversionHelper.ToText(operands[0]).Trim() : string.Empty;
            float radius = operands.Length > 1 ? ConversionHelper.ToInt32(operands[1]) : 0F;
            float fontSize = operands.Length > 2 ? ConversionHelper.ToInt32(operands[2]) : 0F;
            int height = operands.Length > 3 ? ConversionHelper.ToInt32(operands[3]) : 0;
            if (string.IsNullOrEmpty(text) || radius <= 0F || fontSize <= 0F || height <= 0)
            {
                return null;
            }

            int width = (int)Math.Ceiling(2F * (radius + fontSize));
            float centreX = width / 2F;
            float centreY = radius + fontSize;
            using var bitmap = new DXBitmap(width, height);
            using var graphics = DXGraphics.FromImage(bitmap);
            graphics.Clear(Color.Transparent);
            graphics.SmoothingMode = DXSmoothingMode.AntiAlias;
            graphics.TextRenderingHint = DXTextRenderingHint.AntiAlias;
            var format = new DXStringFormat { Alignment = DXStringAlignment.Center, LineAlignment = DXStringAlignment.Far };
            using var brush = new DXSolidBrush(InkColor);

            float size = fontSize;
            var font = new DXFont(FontFamily, size, DXFontStyle.Bold, DXGraphicsUnit.Pixel);
            float[] widths = [.. text.Select(letter => (graphics.MeasureString(letter.ToString(), font, float.MaxValue, format).Width * GlyphWidthShare) + (size * LetterSpacing))];
            float span = widths.Sum() / radius * 180F / MathF.PI;
            if (span > MaxSpanDegrees)
            {
                float scale = MaxSpanDegrees / span;
                size *= scale;
                font = new DXFont(FontFamily, size, DXFontStyle.Bold, DXGraphicsUnit.Pixel);
                widths = [.. widths.Select(letterWidth => letterWidth * scale)];
                span = MaxSpanDegrees;
            }

            float travelled = 0F;
            for (int index = 0; index < text.Length; index++)
            {
                float angle = (-span / 2F) + ((travelled + (widths[index] / 2F)) / radius * 180F / MathF.PI);
                graphics.ResetTransform();
                graphics.TranslateTransform(centreX, centreY);
                graphics.RotateTransform(angle);
                graphics.DrawString(text[index].ToString(), font, brush, new PointF(0F, -radius), format);
                travelled += widths[index];
            }

            using var stream = new MemoryStream();
            bitmap.Save(stream, DXImageFormat.Png);
            return stream.ToArray();
        }
    }
}
