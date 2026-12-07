namespace CatholicConnect.Event.Application.Services.Participant
{
    /// <summary>
    /// Draws the image of the built-in captcha as an SVG made only of shapes: each character is a small bitmap font (5 x 7 squares) turned into one path, rotated, moved and
    /// coloured at random, and crossed by noise lines and dots. The SVG holds no text element, so the answer cannot be read from the markup.
    /// </summary>
    public static class CaptchaImage
    {
        private const int Cell = 5;
        private const int Pitch = 40;
        private const int Margin = 12;
        private const int Width = 224;
        private const int Height = 72;
        private const int GlyphColumns = 5;
        private const int GlyphRows = 7;
        private const int NoiseLines = 5;
        private const int NoiseDots = 30;

        private static readonly string[] _palette = ["#1d4ed8", "#b91c1c", "#15803d", "#7c3aed", "#c2410c", "#0f766e", "#334155"];

        private static readonly Dictionary<char, string[]> _font = new()
        {
            ['2'] = [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"],
            ['3'] = ["####.", "....#", "....#", ".###.", "....#", "....#", "####."],
            ['4'] = ["...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#."],
            ['6'] = ["..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###."],
            ['7'] = ["#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..."],
            ['8'] = [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."],
            ['9'] = [".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.."],
            ['A'] = [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
            ['C'] = [".###.", "#...#", "#....", "#....", "#....", "#...#", ".###."],
            ['E'] = ["#####", "#....", "#....", "####.", "#....", "#....", "#####"],
            ['F'] = ["#####", "#....", "#....", "####.", "#....", "#....", "#...."],
            ['H'] = ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
            ['J'] = ["..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.."],
            ['K'] = ["#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#"],
            ['L'] = ["#....", "#....", "#....", "#....", "#....", "#....", "#####"],
            ['M'] = ["#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#"],
            ['N'] = ["#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#"],
            ['P'] = ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."],
            ['R'] = ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"],
            ['T'] = ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
            ['U'] = ["#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
            ['X'] = ["#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#"],
            ['Y'] = ["#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.."]
        };

        /// <summary>
        /// Draws the code as a data address (data:image/svg+xml;base64,...).
        /// </summary>
        /// <param name="code">The characters to draw; every one must be a character of ParticipantLimits.CaptchaCharacters.</param>
        /// <returns>The image as a data address.</returns>
        public static string Render(string code)
        {
            ArgumentException.ThrowIfNullOrEmpty(code);
            var svg = new StringBuilder();
            svg.Append(FormattableString.Invariant($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Width} {Height}\" width=\"{Width}\" height=\"{Height}\"><rect width=\"{Width}\" height=\"{Height}\" fill=\"#f1f5f9\"/>"));
            for (int index = 0; index < code.Length; index++)
            {
                string[] rows = _font[code[index]];
                int left = Margin + (index * Pitch) + RandomNumberGenerator.GetInt32(-3, 4);
                int top = ((Height - (GlyphRows * Cell)) / 2) + RandomNumberGenerator.GetInt32(-6, 7);
                int angle = RandomNumberGenerator.GetInt32(-16, 17);
                var path = new StringBuilder();
                for (int row = 0; row < GlyphRows; row++)
                {
                    for (int column = 0; column < GlyphColumns; column++)
                    {
                        if (rows[row][column] == '#')
                        {
                            path.Append(FormattableString.Invariant($"M{left + (column * Cell) + RandomNumberGenerator.GetInt32(-1, 2)} {top + (row * Cell) + RandomNumberGenerator.GetInt32(-1, 2)}h{Cell}v{Cell}h-{Cell}z"));
                        }
                    }
                }

                svg.Append(FormattableString.Invariant($"<g transform=\"rotate({angle} {left + (GlyphColumns * Cell / 2)} {top + (GlyphRows * Cell / 2)})\"><path fill=\"{_palette[RandomNumberGenerator.GetInt32(_palette.Length)]}\" d=\"{path}\"/></g>"));
            }

            for (int line = 0; line < NoiseLines; line++)
            {
                svg.Append(FormattableString.Invariant($"<line x1=\"{RandomNumberGenerator.GetInt32(Width)}\" y1=\"{RandomNumberGenerator.GetInt32(Height)}\" x2=\"{RandomNumberGenerator.GetInt32(Width)}\" y2=\"{RandomNumberGenerator.GetInt32(Height)}\" stroke=\"{_palette[RandomNumberGenerator.GetInt32(_palette.Length)]}\" stroke-width=\"2\" opacity=\"0.65\"/>"));
            }

            for (int dot = 0; dot < NoiseDots; dot++)
            {
                svg.Append(FormattableString.Invariant($"<circle cx=\"{RandomNumberGenerator.GetInt32(Width)}\" cy=\"{RandomNumberGenerator.GetInt32(Height)}\" r=\"1.5\" fill=\"{_palette[RandomNumberGenerator.GetInt32(_palette.Length)]}\" opacity=\"0.7\"/>"));
            }

            svg.Append("</svg>");
            return "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg.ToString()));
        }
    }
}
