namespace CatholicConnect.Report.API.Tests.Reports.Functions
{
    /// <summary>
    /// Tests for <see cref="ArcTextFunction"/>: the name and operands the expression engine sees, a PNG picture of the size asked for a text, no picture
    /// for an empty text or a size that is not positive, and a text too long for the arc still drawn.
    /// </summary>
    public class ArcTextFunctionTests
    {
        private static readonly byte[] _pngSignature = [0x89, 0x50, 0x4E, 0x47];

        private readonly ArcTextFunction _function = new();

        [Fact]
        public void Name_IsArcTextWithFourOperands()
        {
            Assert.Equal("ArcText", _function.Name);
            Assert.True(_function.IsValidOperandCount(4));
            Assert.False(_function.IsValidOperandCount(3));
            Assert.Equal(typeof(byte[]), _function.ResultType());
        }

        [Fact]
        public void Evaluate_Text_ReturnsAPngOfTheCanvasSize()
        {
            byte[] png = Assert.IsType<byte[]>(_function.Evaluate("ST. JOHN THE BAPTIST CHURCH", 254, 90, 480));

            Assert.Equal(_pngSignature, png.Take(_pngSignature.Length));
            using var image = DevExpress.Drawing.DXImage.FromStream(new MemoryStream(png));
            Assert.Equal(688, image.Width);
            Assert.Equal(480, image.Height);
        }

        [Theory]
        [InlineData("", 254, 90, 480)]
        [InlineData("   ", 254, 90, 480)]
        [InlineData("PARISH", 0, 90, 480)]
        [InlineData("PARISH", 254, 0, 480)]
        [InlineData("PARISH", 254, 90, 0)]
        public void Evaluate_EmptyTextOrSizeNotPositive_ReturnsNull(string text, int radius, int fontSize, int height)
        {
            Assert.Null(_function.Evaluate(text, radius, fontSize, height));
        }

        [Fact]
        public void Evaluate_TextLongerThanTheArc_StillReturnsAPicture()
        {
            object? png = _function.Evaluate(new string('W', 120), 254, 90, 480);

            Assert.IsType<byte[]>(png);
        }
    }
}
