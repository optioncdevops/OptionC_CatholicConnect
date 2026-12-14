namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIVisual
{
    /// <summary>
    /// Tests for <see cref="AIVisualRequest"/>: a chart is asked for only by a whole word of the closed English and Spanish list, found by the server in the user's own message.
    /// </summary>
    public class AIVisualRequestTests
    {
        /// <summary>The words that ask for a chart, in either language, with or without the accent and in any case, are found.</summary>
        [Theory]
        [InlineData("Show me a chart of the diocese")]
        [InlineData("can you graph the birthdays?")]
        [InlineData("BAR CHARTS please")]
        [InlineData("Give me a diagram of the parish")]
        [InlineData("visualize the events of this month")]
        [InlineData("muéstrame un gráfico de la diócesis")]
        [InlineData("quiero una grafica de los cumpleaños")]
        [InlineData("un diagrama de los eventos")]
        [InlineData("visualiza los eventos")]
        public void WantsChart_AskingWords_ReturnsTrue(string text)
        {
            Assert.True(AIVisualRequest.WantsChart(text));
        }

        /// <summary>A message with no such word, a word that only contains one, and an empty message do not ask for a chart.</summary>
        [Theory]
        [InlineData("how many parishes are there")]
        [InlineData("who has a birthday this month")]
        [InlineData("the autograph of the bishop")]
        [InlineData("a paragraph about the parish")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void WantsChart_OtherText_ReturnsFalse(string? text)
        {
            Assert.False(AIVisualRequest.WantsChart(text));
        }
    }
}
