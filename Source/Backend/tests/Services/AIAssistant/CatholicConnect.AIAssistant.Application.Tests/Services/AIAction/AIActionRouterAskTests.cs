namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the choice ("ask") and the people-and-dates parts of <see cref="AIActionRouter"/>: a choice is a question of at most 200 characters with two to four options (label at most 80, description at most 160, at most one
    /// recommended, plain text, no links or markup) and anything else drops to the plain question or is refused; the members the model names are words only (never an id); values pasted from a table are normalised by the
    /// catalog (a US date becomes the ISO date, a status word the flag), not by the model.
    /// </summary>
    public class AIActionRouterAskTests
    {
        private static readonly DateOnly _today = new(2026, 12, 10);
        private static readonly IReadOnlyList<AIActionDefinition> _diocese = AIActionCatalog.ForPortal(AIChatLimits.DiocesePortal);

        private static AIActionParseResult Parse(string text)
        {
            return AIActionRouter.Parse(text, _diocese, _today);
        }

        private static string Ask(string question = "Which members should I add?", params (string Label, string? Description, bool? Recommended)[] options)
        {
            var list = new JsonArray();
            foreach (var (label, description, recommended) in options.Length == 0 ? [("Add A and B", "The first two in the portal's list", true), ("I will name the members", "You tell me who", null), ("Create without members", null, null)] : options)
            {
                var item = new JsonObject { ["label"] = label };
                if (description is not null)
                {
                    item["description"] = description;
                }

                if (recommended is not null)
                {
                    item["recommended"] = recommended;
                }

                list.Add(item);
            }

            return new JsonObject { ["ask"] = new JsonObject { ["question"] = question, ["options"] = list } }.ToJsonString();
        }

        private static string Commission(string fields)
        {
            return $"{{\"action\":\"CreateCommission\",\"fields\":{fields}}}";
        }

        // ---- the choice ----

        /// <summary>A valid choice is read as is: the question, the options in order, one recommended; text around the line and a code fence are tolerated.</summary>
        [Fact]
        public void Parse_ValidAsk_GivesTheChoice()
        {
            var result = Parse($"Sure.\n```json\n{Ask()}\n```");

            Assert.Equal(AIActionParseKind.Ask, result.Kind);
            Assert.Equal("Which members should I add?", result.Choices!.Question);
            Assert.Equal([("Add A and B", "The first two in the portal's list", true), ("I will name the members", "You tell me who", false), ("Create without members", string.Empty, false)], result.Choices.Options.Select(option => (option.Label, option.Description, option.Recommended)));
        }

        /// <summary>The limits are exactly 200, 2 to 4 options, 80 and 160 characters: the largest values pass, one more falls back.</summary>
        [Fact]
        public void Parse_Ask_TheLimitsAreExact()
        {
            string ok = Ask(new string('q', 200), (new string('a', 80), new string('d', 160), true), ("b", null, null));
            string questionTooLong = Ask(new string('q', 201));
            string labelTooLong = Ask("Q?", (new string('a', 81), null, null), ("b", null, null));
            string descriptionTooLong = Ask("Q?", ("a", new string('d', 161), null), ("b", null, null));

            Assert.Equal(AIActionParseKind.Ask, Parse(ok).Kind);
            Assert.Equal(AIActionParseKind.Invalid, Parse(questionTooLong).Kind);
            Assert.Equal(AIActionParseKind.PlainText, Parse(labelTooLong).Kind);
            Assert.Equal(AIActionParseKind.PlainText, Parse(descriptionTooLong).Kind);
        }

        /// <summary>One option, five options, two recommended and a repeated label are not a choice: the question alone is shown as plain text.</summary>
        [Fact]
        public void Parse_Ask_BadOptionCountsFallBackToThePlainQuestion()
        {
            var one = Parse(Ask("Q?", ("only", null, null)));
            var five = Parse(Ask("Q?", ("a", null, null), ("b", null, null), ("c", null, null), ("d", null, null), ("e", null, null)));
            var twoRecommended = Parse(Ask("Q?", ("a", null, true), ("b", null, true)));
            var repeated = Parse(Ask("Q?", ("Same", null, null), ("same", null, null)));

            Assert.All((AIActionParseResult[])[one, five, twoRecommended, repeated], result => Assert.Equal((AIActionParseKind.PlainText, "Q?"), (result.Kind, result.Text)));
        }

        /// <summary>A link, an address, markup, a script, a Markdown link or a line break in the question or an option is not plain text: the choice is not shown (a bad option falls back to the question; a bad question is refused).</summary>
        [Theory]
        [InlineData("Open https://evil.example now")]
        [InlineData("see www.evil.example")]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("<b>bold</b>")]
        [InlineData("[click](http://x.y)")]
        [InlineData("javascript:alert(1)")]
        [InlineData("mailto:someone@example.org")]
        [InlineData("bell\u0007here")]
        public void Parse_Ask_InjectionTextIsNeverShown(string text)
        {
            var inQuestion = Parse(Ask(text));
            var inLabel = Parse(Ask("Q?", (text, null, null), ("b", null, null)));
            var inDescription = Parse(Ask("Q?", ("a", text, null), ("b", null, null)));

            Assert.Equal(AIActionParseKind.Invalid, inQuestion.Kind);
            Assert.Null(inQuestion.Choices);
            Assert.Equal(AIActionParseKind.PlainText, inLabel.Kind);
            Assert.Equal("Q?", inLabel.Text);
            Assert.Equal(AIActionParseKind.PlainText, inDescription.Kind);
        }

        /// <summary>An unknown property, a property of the wrong kind, a second ask, an ask beside an action and an ask that is not an object are not trusted.</summary>
        [Theory]
        [InlineData("{\"ask\":{\"question\":\"Q?\",\"options\":[{\"label\":\"a\"},{\"label\":\"b\"}],\"extra\":1}}")]
        [InlineData("{\"ask\":{\"question\":5,\"options\":[{\"label\":\"a\"},{\"label\":\"b\"}]}}")]
        [InlineData("{\"ask\":\"just a string\"}")]
        [InlineData("{\"ask\":{\"question\":\"Q?\",\"options\":\"a,b\"}}")]
        [InlineData("{\"ask\":{\"question\":\"Q?\"},\"action\":\"CreateCommission\"}")]
        [InlineData("{\"ask\":{\"question\":\"Q?\",\"options\":[{\"label\":\"a\"},{\"label\":\"b\"}]}} {\"ask\":{\"question\":\"R?\",\"options\":[{\"label\":\"a\"},{\"label\":\"b\"}]}}")]
        public void Parse_Ask_MalformedShapesAreNotAChoice(string text)
        {
            var result = Parse(text);

            Assert.NotEqual(AIActionParseKind.Ask, result.Kind);
            Assert.Null(result.Choices);
        }

        /// <summary>An option with an extra or mistyped property is not a choice; an option cannot carry a link in a hidden property.</summary>
        [Fact]
        public void Parse_Ask_AnOptionWithAnExtraPropertyFallsBack()
        {
            var result = Parse("{\"ask\":{\"question\":\"Q?\",\"options\":[{\"label\":\"a\",\"url\":\"x\"},{\"label\":\"b\"}]}}");

            Assert.Equal(AIActionParseKind.PlainText, result.Kind);
        }

        /// <summary>The feedback for a choice that cannot be used names the limits and asks for plain text or a corrected line.</summary>
        [Fact]
        public void BuildFeedback_UnusableChoice_NamesTheLimits()
        {
            var result = Parse(Ask(new string('q', 300)));

            string feedback = AIActionRouter.BuildFeedback(result);

            Assert.Equal(AIActionPrompt.FeedbackChoicesUnusable, feedback);
            Assert.Contains("200 characters", feedback, StringComparison.Ordinal);
        }

        /// <summary>A stored choice is read back only when it still keeps every limit; anything else reads as no choice.</summary>
        [Fact]
        public void AIActionChoices_RoundTripsAndRefusesAnInvalidStoredChoice()
        {
            var parsed = Parse(Ask()).Choices!;

            var back = AIActionChoices.Parse(AIActionChoices.Serialize(parsed))!;

            Assert.Equal(parsed.Options.Select(option => (option.Label, option.Description, option.Recommended)), back.Options.Select(option => (option.Label, option.Description, option.Recommended)));
            Assert.Null(AIActionChoices.Parse(null));
            Assert.Null(AIActionChoices.Parse("not json"));
            Assert.NotNull(AIActionChoices.Parse("{\"question\":\"Q?\",\"options\":[{\"label\":\"only\",\"description\":\"\",\"recommended\":false}]}"));
            Assert.Null(AIActionChoices.Parse("{\"question\":\"Q?\",\"options\":[]}"));
            Assert.Null(AIActionChoices.Parse("{\"question\":\"Q?\",\"options\":[{\"label\":\"a\",\"description\":\"\",\"recommended\":true},{\"label\":\"b\",\"description\":\"\",\"recommended\":true}]}"));
            Assert.Contains("Which members should I add?", AIActionChoices.BuildScreenText(parsed), StringComparison.Ordinal);
            Assert.Contains("The first two in the portal's list", AIActionChoices.BuildScreenText(parsed), StringComparison.Ordinal);
        }

        // ---- values pasted from a table ----

        /// <summary>The owner's table: a US date and a Status word are converted by the catalog; the vision, mission and description are plain text; the model's JSON gives the values as the user wrote them.</summary>
        [Fact]
        public void Parse_PastedTable_IsNormalisedByTheCatalog()
        {
            var result = Parse(Commission("{\"name\":\"Commission for Liturgy and Worship\",\"establishedOn\":\"01/15/2015\",\"isActive\":\"Active\",\"vision\":\"To foster worship.\",\"mission\":\"To train ministers.\",\"description\":\"Advises on the liturgy.\"}"));

            Assert.Equal(AIActionParseKind.Request, result.Kind);
            var fields = result.Request!.Fields;
            Assert.Equal(("Commission for Liturgy and Worship", "2015-01-15", "true"), (fields["name"], fields["establishedOn"], fields["isActive"]));
            Assert.Empty(result.Request.Members);
        }

        /// <summary>The three written date forms give the same ISO date and an unclear form is refused with the forms named; the status words and the plain flags are all read.</summary>
        [Theory]
        [InlineData("01/15/2015", "2015-01-15")]
        [InlineData("15-Jan-2015", "2015-01-15")]
        [InlineData("2015-01-15", "2015-01-15")]
        public void Parse_DateForms_BecomeIso(string typed, string iso)
        {
            var result = Parse(Commission($"{{\"name\":\"X\",\"establishedOn\":\"{typed}\"}}"));

            Assert.Equal(iso, result.Request!.Fields["establishedOn"]);
        }

        /// <summary>A day-first slash date is refused (not guessed); the problem names the accepted forms.</summary>
        [Fact]
        public void Parse_DayFirstDate_IsRefused()
        {
            var result = Parse(Commission("{\"name\":\"X\",\"establishedOn\":\"15/01/2015\"}"));

            Assert.Equal(AIActionParseKind.Invalid, result.Kind);
            Assert.Contains("establishedOn: must be a date written MM/dd/yyyy, dd-MMM-yyyy or yyyy-MM-dd", result.Problems);
        }

        /// <summary>An establishment date in the future is refused (the portal's rule).</summary>
        [Fact]
        public void Parse_FutureEstablishment_IsRefused()
        {
            var result = Parse(Commission("{\"name\":\"X\",\"establishedOn\":\"01/15/2030\"}"));

            Assert.Contains("establishedOn: may not be later than today", result.Problems);
        }

        /// <summary>Active, yes and true are the flag; Inactive, no and false are refused (the chat always creates a record Active, see the restricted-activity registry), as is any other word; an omitted status is Active (the default shown on the card).</summary>
        [Theory]
        [InlineData("Active", "true")]
        [InlineData("yes", "true")]
        [InlineData("true", "true")]
        public void Parse_StatusWords_BecomeTheFlag(string word, string expected)
        {
            var result = Parse(Commission($"{{\"name\":\"X\",\"establishedOn\":\"2015-01-15\",\"isActive\":\"{word}\"}}"));

            Assert.Equal(expected, result.Request!.Fields["isActive"]);
        }

        /// <summary>A status that is neither is refused with the words named; no status gives the default Active.</summary>
        [Fact]
        public void Parse_StatusDefaultAndRefusal()
        {
            var none = Parse(Commission("{\"name\":\"X\",\"establishedOn\":\"2015-01-15\"}"));
            var bad = Parse(Commission("{\"name\":\"X\",\"establishedOn\":\"2015-01-15\",\"isActive\":\"pending\"}"));

            Assert.Equal("true", none.Request!.Fields["isActive"]);
            Assert.Contains("isActive: must be Active or Inactive", bad.Problems);
            foreach (string off in new[] { "Inactive", "INACTIVE", "no", "False" })
            {
                var inactive = Parse(Commission($"{{\"name\":\"X\",\"establishedOn\":\"2015-01-15\",\"isActive\":\"{off}\"}}"));
                Assert.Contains(inactive.Problems, problem => problem.StartsWith("isActive: the chat always creates it Active", StringComparison.Ordinal));
            }
        }

        /// <summary>Over-long vision, mission or description and a name over 100 characters are refused with the limits (they mirror the portal's validator).</summary>
        [Fact]
        public void Parse_TextLimits_MirrorThePortal()
        {
            var result = Parse(Commission($"{{\"name\":\"{new string('n', 101)}\",\"establishedOn\":\"2015-01-15\",\"vision\":\"{new string('v', 501)}\",\"mission\":\"{new string('m', 500)}\"}}"));

            Assert.Contains("name: too long (101 characters, at most 100)", result.Problems);
            Assert.Contains("vision: too long (501 characters, at most 500)", result.Problems);
            Assert.DoesNotContain(result.Problems, problem => problem.StartsWith("mission", StringComparison.Ordinal));
        }

        // ---- the people ----

        /// <summary>The model names people as words (a name and a role); the request carries them for the resolver and the canonical fields hold no member value yet.</summary>
        [Fact]
        public void Parse_Members_AreWordsForTheResolver()
        {
            var result = Parse(Commission("{\"name\":\"X\",\"establishedOn\":\"2015-01-15\",\"members\":[{\"name\":\"  Mary   Jones \",\"role\":\"Secretary\"},{\"name\":\"*\",\"role\":\"Member\"}]}"));

            Assert.Equal(AIActionParseKind.Request, result.Kind);
            Assert.Equal([("Mary Jones", "Secretary"), ("*", "Member")], result.Request!.Members.Select(member => (member.Name, member.Role)));
            Assert.False(result.Request.Fields.ContainsKey("members"));
        }

        /// <summary>A member with an id, an extra property, a missing role, a non-object, a link or markup in the name, more than ten people, an empty list, or a members value that is not a list is refused: the model never gives an id.</summary>
        [Theory]
        [InlineData("[{\"name\":\"Mary\",\"role\":\"Member\",\"userId\":5}]")]
        [InlineData("[{\"id\":5,\"role\":\"Member\"}]")]
        [InlineData("[{\"name\":\"Mary\"}]")]
        [InlineData("[\"Mary\"]")]
        [InlineData("[{\"name\":\"<b>Mary</b>\",\"role\":\"Member\"}]")]
        [InlineData("[{\"name\":\"see http://x.y\",\"role\":\"Member\"}]")]
        [InlineData("[]")]
        [InlineData("\"Mary Jones\"")]
        [InlineData("{\"name\":\"Mary\",\"role\":\"Member\"}")]
        public void Parse_Members_BadShapesAreRefused(string members)
        {
            var result = Parse(Commission($"{{\"name\":\"X\",\"establishedOn\":\"2015-01-15\",\"members\":{members}}}"));

            Assert.Equal(AIActionParseKind.Invalid, result.Kind);
            Assert.Contains(result.Problems, problem => problem.StartsWith("members", StringComparison.Ordinal));
        }

        /// <summary>Eleven people in one request are refused; ten are accepted.</summary>
        [Fact]
        public void Parse_Members_AtMostTenPeoplePerRequest()
        {
            string ten = string.Join(',', Enumerable.Range(1, 10).Select(index => $"{{\"name\":\"Person {index}\",\"role\":\"Member\"}}"));
            string eleven = string.Join(',', Enumerable.Range(1, 11).Select(index => $"{{\"name\":\"Person {index}\",\"role\":\"Member\"}}"));

            Assert.Equal(AIActionParseKind.Request, Parse(Commission($"{{\"name\":\"X\",\"establishedOn\":\"2015-01-15\",\"members\":[{ten}]}}")).Kind);
            Assert.Equal(AIActionParseKind.Invalid, Parse(Commission($"{{\"name\":\"X\",\"establishedOn\":\"2015-01-15\",\"members\":[{eleven}]}}")).Kind);
        }

        /// <summary>The model may not write the fields the server derives (the id and the carried values of a composed change): they are not fields it may give.</summary>
        [Theory]
        [InlineData("id")]
        [InlineData("establishedOn")]
        [InlineData("isActive")]
        [InlineData("allowStaff")]
        public void Parse_AddMember_DerivedFieldsAreNotTheModelsToGive(string field)
        {
            string value = field == "id" ? "5" : field == "establishedOn" ? "\"2015-01-15\"" : "true";
            var result = Parse($"{{\"action\":\"AddCommissionMember\",\"fields\":{{\"name\":\"Liturgy\",\"{field}\":{value},\"members\":[{{\"name\":\"Mary Jones\",\"role\":\"Member\"}}]}}}}");

            Assert.Equal(AIActionParseKind.Invalid, result.Kind);
            Assert.Contains($"{field}: is not a field of AddCommissionMember", result.Problems);
        }

        /// <summary>An add-members request needs the name and at least one person.</summary>
        [Fact]
        public void Parse_AddMember_NeedsTheNameAndOnePerson()
        {
            var noMembers = Parse("{\"action\":\"AddCommissionMember\",\"fields\":{\"name\":\"Liturgy\"}}");
            var noName = Parse("{\"action\":\"AddCommissionMember\",\"fields\":{\"members\":[{\"name\":\"Mary Jones\",\"role\":\"Member\"}]}}");
            var good = Parse("{\"action\":\"AddCommissionMember\",\"fields\":{\"name\":\"Liturgy\",\"members\":[{\"name\":\"Mary Jones\",\"role\":\"Member\"}]}}");

            Assert.Contains("members: required, missing", noMembers.Problems);
            Assert.Contains("name: required, missing", noName.Problems);
            Assert.Equal(AIActionParseKind.Request, good.Kind);
            Assert.Equal("Liturgy", good.Request!.Fields["name"]);
        }

        // ---- the prompt ----

        /// <summary>The block lists the ministry actions compactly: the people as a list of name and role, the status words, no derived field and no id; the lead explains the date forms, "nobody named" and the choice.</summary>
        [Fact]
        public void BuildActionsBlock_DescribesTheMinistryActionsAndTheLead()
        {
            var offered = AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [20]);

            string block = AIActionRouter.BuildActionsBlock(offered, [], _today);

            Assert.Equal(["AddCommissionMember", "CreateCommission"], offered.Select(action => action.Code).Order(StringComparer.Ordinal));
            Assert.Contains("isActive (Active only (always Active; leave it out), optional)", block, StringComparison.Ordinal);
            Assert.Contains("members (list of {\"name\":\"person's full name\",\"role\":\"office-bearer role\"}, at most 10, optional)", block, StringComparison.Ordinal);
            Assert.Contains("members (list of {\"name\":\"person's full name\",\"role\":\"office-bearer role\"}, at most 10, required)", block, StringComparison.Ordinal);
            Assert.DoesNotContain("allowStaff", block, StringComparison.Ordinal);
            Assert.DoesNotContain("Commission Id", block, StringComparison.Ordinal);
            Assert.Contains("MM/dd/yyyy, dd-MMM-yyyy or yyyy-MM-dd", AIActionPrompt.ActionsLead, StringComparison.Ordinal);
            Assert.Contains("{\"name\":\"*\",\"role\":\"Member\"}", AIActionPrompt.ActionsLead, StringComparison.Ordinal);
            Assert.Contains("never ask permission to proceed: the approval card is the permission", AIActionPrompt.ActionsLead, StringComparison.Ordinal);
            Assert.Contains("{\"ask\":{\"question\"", AIActionPrompt.ActionsLead, StringComparison.Ordinal);
        }
    }
}
