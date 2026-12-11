namespace CatholicConnect.Parish.Infrastructure.Models.Output.Prayer
{
    /// <summary>
    /// One mystery of the Rosary.
    /// </summary>
    public class RosaryMysteryResult
    {
        /// <summary>Gets or sets the set (1 Joyful, 2 Sorrowful, 3 Glorious, 4 Luminous).</summary>
        public int SetNo { get; set; }

        /// <summary>Gets or sets the name of the set.</summary>
        public string SetName { get; set; } = string.Empty;

        /// <summary>Gets or sets the position in the set (1 to 5).</summary>
        public int Position { get; set; }

        /// <summary>Gets or sets the title of the mystery.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the fruit of the mystery.</summary>
        public string Fruit { get; set; } = string.Empty;
    }

    /// <summary>
    /// One prayer of the Rosary.
    /// </summary>
    public class RosaryPrayerResult
    {
        /// <summary>Gets or sets the code of the prayer (SignOfTheCross, ApostlesCreed, OurFather, HailMary, GloryBe, FatimaPrayer, HailHolyQueen, ClosingPrayer).</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>Gets or sets the title of the prayer.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the text of the prayer.</summary>
        public string Body { get; set; } = string.Empty;
    }

    /// <summary>
    /// The content of the Rosary guide: every mystery and every prayer.
    /// </summary>
    public class RosaryResult
    {
        /// <summary>Gets or sets the twenty mysteries, by set and position.</summary>
        public List<RosaryMysteryResult> Mysteries { get; set; } = [];

        /// <summary>Gets or sets the prayers of the beads.</summary>
        public List<RosaryPrayerResult> Prayers { get; set; } = [];
    }
}
