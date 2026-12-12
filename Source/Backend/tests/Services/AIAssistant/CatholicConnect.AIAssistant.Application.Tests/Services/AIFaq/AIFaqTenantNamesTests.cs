namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFaq
{
    /// <summary>
    /// Tests for <see cref="AIFaqTenantNames"/>, the pure rules that find an organization name in a text: both sides are normalized the same way (case, punctuation, accents, the enye, apostrophes, white space, the
    /// words St, St., Saint, Santa and San as one word), a name must have at least four characters, and a name counts only as whole words.
    /// </summary>
    public class AIFaqTenantNamesTests
    {
        /// <summary>
        /// Case, punctuation, accents, apostrophes and white space do not matter, the enye reads as n, and every form of "saint" is one word.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="expected">The normalized form.</param>
        [Theory]
        [InlineData("St. Mary's Parish", "saint marys parish")]
        [InlineData("ST MARY'S   PARISH", "saint marys parish")]
        [InlineData("Saint Mary’s Parish", "saint marys parish")]
        [InlineData("Santa María Parish", "saint maria parish")]
        [InlineData("San José, Mission", "saint jose mission")]
        [InlineData("St.Anne", "saint anne")]
        [InlineData("Diócesis de Peña", "diocesis de pena")]
        [InlineData("  Holy   Cross  ", "holy cross")]
        [InlineData("", "")]
        [InlineData("???", "")]
        public void NormalizeName_BothSidesReadTheSameWay(string text, string expected)
        {
            Assert.Equal(expected, AIFaqTenantNames.NormalizeName(text));
        }

        /// <summary>
        /// A null text normalizes to an empty text.
        /// </summary>
        [Fact]
        public void NormalizeName_Null_IsEmpty()
        {
            Assert.Equal(string.Empty, AIFaqTenantNames.NormalizeName(null));
        }

        /// <summary>
        /// The list drops a name shorter than four characters after normalization (St and Ann would match ordinary words), keeps each name once, longest first, written with a space on each side.
        /// </summary>
        [Fact]
        public void BuildList_DropsShortNamesAndDuplicates()
        {
            var list = AIFaqTenantNames.BuildList(["St", "Ann", "Holy Cross", "HOLY CROSS", "St. Mary's Parish", "Saint Marys Parish", "Rome"]);

            Assert.Equal([" saint marys parish ", " holy cross ", " rome "], list);
        }

        /// <summary>
        /// A name is found whatever its spelling in the text (St. or Saint, with or without the apostrophe, any case), as whole words only; a text without it, and a blank text, hold none.
        /// </summary>
        /// <param name="text">The text searched.</param>
        /// <param name="expected">True when the name is found.</param>
        [Theory]
        [InlineData("Ask Saint Marys Parish how they do it.", true)]
        [InlineData("ask st. mary's parish about it", true)]
        [InlineData("ASK ST MARYS PARISH", true)]
        [InlineData("Ask the parish how they do it.", false)]
        [InlineData("Ask Saint Marys Parishioners.", false)]
        [InlineData("Ask Saint Mary.", false)]
        [InlineData("   ", false)]
        public void ContainsAny_FindsTheNameWhateverTheSpelling(string text, bool expected)
        {
            var list = AIFaqTenantNames.BuildList(["St. Mary's Parish"]);

            Assert.Equal(expected, AIFaqTenantNames.ContainsAny(text, list));
        }

        /// <summary>
        /// A short organization name is never searched (it would match ordinary words), and a name that is only a form of saint is not either, an empty list finds nothing, and a null text finds nothing.
        /// </summary>
        [Fact]
        public void ContainsAny_ShortNamesEmptyListAndNullText_FindNothing()
        {
            Assert.False(AIFaqTenantNames.ContainsAny("Ask Ann for help", AIFaqTenantNames.BuildList(["Ann"])));
            Assert.False(AIFaqTenantNames.ContainsAny("Ask Saint Ann for help", AIFaqTenantNames.BuildList(["St"])));
            Assert.True(AIFaqTenantNames.ContainsAny("Ask Saint Ann for help", AIFaqTenantNames.BuildList(["St Ann"])));
            Assert.False(AIFaqTenantNames.ContainsAny("Ask Holy Cross", []));
            Assert.False(AIFaqTenantNames.ContainsAny(null, AIFaqTenantNames.BuildList(["Holy Cross"])));
            Assert.Throws<ArgumentNullException>(() => AIFaqTenantNames.ContainsAny("x", null!));
            Assert.Throws<ArgumentNullException>(() => AIFaqTenantNames.BuildList(null!));
        }

        /// <summary>
        /// An accent on one side only still finds the name (Peña and Pena).
        /// </summary>
        [Fact]
        public void ContainsAny_AccentOnOneSideOnly_StillFindsTheName()
        {
            Assert.True(AIFaqTenantNames.ContainsAny("Contact Pena Mission", AIFaqTenantNames.BuildList(["Peña Mission"])));
            Assert.True(AIFaqTenantNames.ContainsAny("Contact Peña Mission", AIFaqTenantNames.BuildList(["Pena Mission"])));
        }
    }
}
