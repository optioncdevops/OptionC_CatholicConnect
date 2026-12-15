namespace CatholicConnect.Parish.Application.Constants
{
    /// <summary>
    /// The settings of the watermark of a View Only preview in the Documents Center (section DocumentWatermark, phase DC4, owner decision 2026-12-15): the
    /// served file carries the viewer's name and the time of the view, diagonally across every page and, with IncludeFooter, in a small footer line. With
    /// Enabled false a View Only preview is served as in phase DC3. The setting owns its own limits: an Opacity outside MinOpacity to MaxOpacity is clamped
    /// and a value that is not a number becomes DefaultOpacity, so the service and the watermarker use the value as it is.
    /// </summary>
    public class DocumentWatermarkSetting
    {
        /// <summary>The name of the configuration section.</summary>
        public const string SectionName = "DocumentWatermark";

        /// <summary>The lightest opacity of the watermark (0.15: still readable on a white page).</summary>
        public const double MinOpacity = 0.15;

        /// <summary>The darkest opacity of the watermark (0.5: the page under it stays readable).</summary>
        public const double MaxOpacity = 0.5;

        /// <summary>The opacity used when the configured value is not a number.</summary>
        public const double DefaultOpacity = 0.25;

        /// <summary>Gets or sets a value indicating whether a View Only preview is watermarked (default true).</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Gets or sets the opacity of the watermark text, clamped to MinOpacity to MaxOpacity (default DefaultOpacity).</summary>
        public double Opacity
        {
            get;
            set => field = double.IsNaN(value) ? DefaultOpacity : Math.Clamp(value, MinOpacity, MaxOpacity);
        } = DefaultOpacity;

        /// <summary>Gets or sets a value indicating whether the watermark text is also written in a small line at the foot of every page (default true).</summary>
        public bool IncludeFooter { get; set; } = true;
    }
}
