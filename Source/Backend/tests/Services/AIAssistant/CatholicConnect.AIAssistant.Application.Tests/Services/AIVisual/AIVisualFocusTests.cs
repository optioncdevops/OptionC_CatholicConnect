namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIVisual
{
    /// <summary>
    /// Tests for <see cref="AIVisualFocus"/>: a question that names figures keeps only those (English and Spanish, singular and plural, the longest wording wins, the exact label the tool returned is preferred), and a
    /// question that asks for the whole picture or names no figure keeps the full card.
    /// </summary>
    public class AIVisualFocusTests
    {
        private static readonly string[] _dioceseLabels = ["Parishes", "Mission parishes", "Vicariates", "Pastors", "Staff", "Religious men", "Religious women", "Seminarians", "Institutes", "Ministry bodies", "Programs", "Families in the parishes", "Members in the parishes"];

        private static readonly string[] _parishLabels = ["Families", "Members", "Councils", "Associations", "Communities", "Institutions"];

        /// <summary>One figure named in the question is the only figure found, in English or Spanish, singular or plural.</summary>
        /// <param name="question">The question.</param>
        /// <param name="expected">The label of the figure.</param>
        [Theory]
        [InlineData("How many parishes are in the diocese?", "Parishes")]
        [InlineData("how many parish do we have", "Parishes")]
        [InlineData("How many pastors?", "Pastors")]
        [InlineData("and the pastor count", "Pastors")]
        [InlineData("How many vicariates are there?", "Vicariates")]
        [InlineData("how many institutes", "Institutes")]
        [InlineData("How many seminarians do we have?", "Seminarians")]
        [InlineData("¿Cuántas parroquias hay en la diócesis?", "Parishes")]
        [InlineData("Cuantos párrocos tenemos", "Pastors")]
        [InlineData("cuantos vicariatos hay", "Vicariates")]
        [InlineData("How many mission parishes are there?", "Mission parishes")]
        [InlineData("How many staff members do we have?", "Staff")]
        public void FindFigures_OneFigure(string question, string expected)
        {
            Assert.Equal([expected], AIVisualFocus.FindFigures(question, _dioceseLabels));
        }

        /// <summary>Several figures named in the question are all found, in the order of the question.</summary>
        [Fact]
        public void FindFigures_SeveralFigures_InTheOrderOfTheQuestion()
        {
            Assert.Equal(["Pastors", "Parishes"], AIVisualFocus.FindFigures("How many pastors and parishes do we have?", _dioceseLabels));
        }

        /// <summary>"Families" names the figure the tool returned: "Families in the parishes" on the Diocese portal, "Families" on the Parish portal; the long label also wins over the "parishes" inside it.</summary>
        [Fact]
        public void FindFigures_FamiliesAndMembers_PreferTheExactLabelTheToolReturned()
        {
            Assert.Equal(["Families in the parishes"], AIVisualFocus.FindFigures("How many families are there?", _dioceseLabels));
            Assert.Equal(["Families in the parishes"], AIVisualFocus.FindFigures("How many families are in the parishes?", _dioceseLabels));
            Assert.Equal(["Members in the parishes"], AIVisualFocus.FindFigures("How many members?", _dioceseLabels));
            Assert.Equal(["Families"], AIVisualFocus.FindFigures("How many families are in the parish?", _parishLabels));
            Assert.Equal(["Members"], AIVisualFocus.FindFigures("How many members does the parish have?", _parishLabels));
            Assert.Equal(["Families"], AIVisualFocus.FindFigures("How many families", ["Families", "Families in the parishes"]));
        }

        /// <summary>A figure inside a longer wording of another figure ("parishes" in "mission parishes", "staff" with "members") is not named on its own.</summary>
        [Fact]
        public void FindFigures_LongerWording_Wins()
        {
            Assert.DoesNotContain("Parishes", AIVisualFocus.FindFigures("how many mission parishes", _dioceseLabels));
            Assert.DoesNotContain("Members in the parishes", AIVisualFocus.FindFigures("how many staff members", _dioceseLabels));
            Assert.DoesNotContain("Parishes", AIVisualFocus.FindFigures("how many members are in the parishes", _dioceseLabels));
        }

        /// <summary>A question that asks for the whole picture, or a chart, or names no figure gives no focus (the full card).</summary>
        /// <param name="question">The question.</param>
        [Theory]
        [InlineData("Give me an overview of the parishes")]
        [InlineData("summary of pastors and parishes")]
        [InlineData("Show the dashboard")]
        [InlineData("diocese statistics")]
        [InlineData("parishes at a glance")]
        [InlineData("breakdown of the parishes")]
        [InlineData("distribution of pastors")]
        [InlineData("show a chart of the parishes")]
        [InlineData("Dame un resumen de las parroquias")]
        [InlineData("grafico de parroquias")]
        [InlineData("tell me about the diocese")]
        [InlineData("")]
        [InlineData(null)]
        public void FindFigures_WholePictureOrNoFigure_IsEmpty(string? question)
        {
            Assert.Empty(AIVisualFocus.FindFigures(question, _dioceseLabels));
        }

        /// <summary>The words that ask for the whole picture are read in English and Spanish, with a chart request always among them.</summary>
        [Fact]
        public void WantsFullCard_ReadsTheWords()
        {
            Assert.True(AIVisualFocus.WantsFullCard("How is the diocese doing, at a glance?"));
            Assert.True(AIVisualFocus.WantsFullCard("Muéstrame las estadísticas"));
            Assert.True(AIVisualFocus.WantsFullCard("graph the parishes"));
            Assert.False(AIVisualFocus.WantsFullCard("How many parishes are in the diocese?"));
            Assert.False(AIVisualFocus.WantsFullCard(null));
        }

        /// <summary>A label that is not in the catalog is ignored, and only the labels given are candidates (a figure the role may not read is never named).</summary>
        [Fact]
        public void FindFigures_OnlyTheLabelsGiven()
        {
            Assert.Empty(AIVisualFocus.FindFigures("How many parishes?", ["Pastors", "Not a figure"]));
            Assert.Equal(["Pastors"], AIVisualFocus.FindFigures("How many parishes and pastors?", ["Pastors", "Not a figure"]));
        }
    }
}
