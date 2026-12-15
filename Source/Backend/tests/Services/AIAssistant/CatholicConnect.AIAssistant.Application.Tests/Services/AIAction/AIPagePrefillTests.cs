namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for <see cref="AIPagePrefill"/>: a table pasted into the chat is read by its header row into the values of the Add Parish form and the list of required fields still empty; a message that is not a table, asks
    /// for something else, belongs to the Parish portal or holds too many rows is left alone, a password column is never read, and the card holds one page for each row.
    /// </summary>
    public class AIPagePrefillTests
    {
        private const string Header = "Id\tName\tPatron\tDeanery Name\tEstablishment Date\tParish Priest\tAddress\tCity\tState\tZip Code\tMobile Number";

        private const string RowOne = "PH-4745\tPH All Saints Catholic Church\t\tTo Be Updated -\t01/01/1900\t\t8939 Montgomery Rd.\tCincinnati\tOhio\t45236-2129\t5137924600";

        private const string RowTwo = "PH-4746\tPH Annunciation Catholic Church\t\tTo Be Updated -\t01/01/1900\t\t3547 Clifton Ave\tCincinnati\tOhio\t45220-1709\t5138611295";

        private static readonly string[] _missingEnglish = ["Patron", "Email", "Administrator First Name", "Administrator Last Name", "Administrator Email", "Administrator Gender", "Administrator Password"];

        private static string Table(params string[] rows)
        {
            return string.Join('\n', [Header, .. rows]);
        }

        /// <summary>The owner's two parishes: the columns are read by their header, a placeholder or empty cell leaves the field empty, the date and the phone are normalised and the empty required fields are listed.</summary>
        [Fact]
        public void Parse_TheOwnersTwoParishes_GivesTwoRecordsWithTheirValuesAndTheEmptyFields()
        {
            var request = AIPagePrefill.Parse(AIChatLimits.DiocesePortal, Table(RowOne, RowTwo) + "\n\ncan you create this two parish", "en");

            Assert.NotNull(request);
            Assert.Equal("/add-parish", request.Route);
            Assert.Equal(["PH All Saints Catholic Church", "PH Annunciation Catholic Church"], request.Records.Select(record => record.Subject));
            var first = request.Records[0].Values;
            Assert.Equal("PH-4745", first["code"]);
            Assert.Equal("1900-01-01", first["establishedOn"]);
            Assert.Equal("8939 Montgomery Rd.", first["addressLine1"]);
            Assert.Equal("Cincinnati", first["city"]);
            Assert.Equal("Ohio", first["stateName"]);
            Assert.Equal("45236-2129", first["zipCode"]);
            Assert.Equal("5137924600", first["mobile"]);
            Assert.False(first.ContainsKey("vicariateName"));
            Assert.False(first.ContainsKey("patron"));
            Assert.False(first.ContainsKey("pastorName"));
            Assert.Equal(_missingEnglish, request.Records[0].Missing);
            Assert.Equal(_missingEnglish, request.Records[1].Missing);
        }

        /// <summary>A Spanish chat gets the Spanish labels of the empty fields; the country is not asked for when the state is given.</summary>
        [Fact]
        public void Parse_Spanish_GivesTheSpanishLabels()
        {
            var request = AIPagePrefill.Parse(AIChatLimits.DiocesePortal, "crear esta parroquia\n" + Table(RowOne), "es");

            Assert.NotNull(request);
            Assert.Contains("Contraseña Del Administrador", request.Records[0].Missing);
            Assert.Contains("Patrono", request.Records[0].Missing);
            Assert.DoesNotContain("País", request.Records[0].Missing);
        }

        /// <summary>Without a state the country is asked for too.</summary>
        [Fact]
        public void Parse_NoState_AsksForTheCountry()
        {
            var request = AIPagePrefill.Parse(AIChatLimits.DiocesePortal, "Name\tPatron\tCity\nSt Mary\tSt Mary\tDayton", "en");

            Assert.NotNull(request);
            Assert.Contains("Country", request.Records[0].Missing);
            Assert.Contains("State", request.Records[0].Missing);
        }

        /// <summary>A column named password is never read, a phone of ten digits keeps its digits only, and a date that is not a real date leaves the field empty and listed.</summary>
        [Fact]
        public void Parse_PasswordColumn_IsIgnored_AndOddValuesAreHandled()
        {
            string message = "Name\tPatron\tPassword\tMobile Number\tEstablishment Date\nSt Mary\tMary\tSecret#123\t(513) 792-4600\t31/31/2015";

            var request = AIPagePrefill.Parse(AIChatLimits.DiocesePortal, message, "en");

            Assert.NotNull(request);
            var record = request.Records[0];
            Assert.DoesNotContain("Secret#123", string.Join('|', record.Values.Values), StringComparison.Ordinal);
            Assert.False(record.Values.ContainsKey("password"));
            Assert.Equal("5137924600", record.Values["mobile"]);
            Assert.False(record.Values.ContainsKey("establishedOn"));
            Assert.Contains("Establishment Date", record.Missing);
        }

        /// <summary>A message that is not a readable table, belongs to the Parish portal, asks for something else or holds no named column is left alone.</summary>
        [Theory]
        [InlineData("diocese", "can you create two parishes", "en")]
        [InlineData("diocese", "Name\tPatron", "en")]
        [InlineData("diocese", "Foo\tBar\tBaz\nOne\tTwo\tThree", "en")]
        [InlineData("diocese", "which of these has a wrong zip code?\nName\tPatron\tCity\nSt Mary\tMary\tDayton", "en")]
        [InlineData("parish", "add these\nName\tPatron\tCity\nSt Mary\tMary\tDayton", "en")]
        [InlineData("diocese", "", "en")]
        [InlineData("diocese", null, "en")]
        public void Parse_OtherMessages_GiveNothing(string portal, string? message, string language)
        {
            Assert.Null(AIPagePrefill.Parse(portal, message, language));
        }

        /// <summary>More than ten rows are not prepared (the Import page is the way for a long table), and a row with no name is skipped.</summary>
        [Fact]
        public void Parse_TooManyRows_GiveNothing_AndARowWithNoNameIsSkipped()
        {
            string[] rows = Enumerable.Range(1, AIPagePrefill.MaxRecords + 1).Select(number => $"Parish {number.ToString(CultureInfo.InvariantCulture)}\tSt John\tDayton").ToArray();
            Assert.Null(AIPagePrefill.Parse(AIChatLimits.DiocesePortal, "Name\tPatron\tCity\n" + string.Join('\n', rows), "en"));

            var request = AIPagePrefill.Parse(AIChatLimits.DiocesePortal, "Name\tPatron\tCity\n\tSt John\tDayton\nSt Mary\tMary\tDayton", "en");
            Assert.NotNull(request);
            Assert.Equal("St Mary", Assert.Single(request.Records).Subject);
        }

        /// <summary>The card holds one page for each record, opening the add page with the record's values and empty fields; no add page on the given card, no card.</summary>
        [Fact]
        public void BuildCard_OnePagePerRecord_AndNoneWithoutTheAddPage()
        {
            var request = AIPagePrefill.Parse(AIChatLimits.DiocesePortal, Table(RowOne, RowTwo), "en")!;
            var addCard = new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = "Add Parish", Path = ["Main Menu", "Diocese", "Parish"], Route = "/add-parish" }] };

            var card = AIPagePrefill.BuildCard(addCard, request);

            Assert.NotNull(card);
            Assert.Equal(2, card.Pages.Count);
            Assert.All(card.Pages, page => Assert.Equal("/add-parish", page.Route));
            Assert.Equal("PH All Saints Catholic Church", card.Pages[0].Prefill!.Subject);
            Assert.Equal("Cincinnati", card.Pages[1].Prefill!.Values["city"]);
            Assert.Equal(_missingEnglish, card.Pages[1].Prefill!.Missing);
            Assert.Null(AIPagePrefill.BuildCard(null, request));
            Assert.Null(AIPagePrefill.BuildCard(new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = "Parish", Route = "/parishes" }] }, request));
        }

        /// <summary>The owner's message passes the safety screen: it is a table of organization data, not personal data or a secret.</summary>
        [Fact]
        public void TheOwnersMessage_PassesTheSafetyScreen()
        {
            var verdict = AIChatRuleEngine.ScreenUserMessage(Table(RowOne, RowTwo) + "\n\ncan you create this two parish", true);

            Assert.True(verdict.IsAllowed, verdict.RuleCode);
        }
    }
}
