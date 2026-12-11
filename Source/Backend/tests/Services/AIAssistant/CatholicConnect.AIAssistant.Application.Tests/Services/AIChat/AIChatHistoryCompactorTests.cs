namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIChatHistoryCompactor"/>: the newest exchange is sent in full, older messages are clipped at a word boundary, the whole history is held to a character budget by dropping the
    /// oldest first, a refused exchange never reaches the model, and the result always starts with a user turn and alternates.
    /// </summary>
    public class AIChatHistoryCompactorTests
    {
        private const int Older = 300;
        private const int Max = 4000;

        private static AIChatTurn User(string text)
        {
            return new AIChatTurn { Role = AIChatLimits.UserRole, Text = text };
        }

        private static AIChatTurn Assistant(string text)
        {
            return new AIChatTurn { Role = AIChatLimits.AssistantRole, Text = text };
        }

        private static string Words(int count)
        {
            return string.Join(' ', Enumerable.Range(1, count).Select(index => $"word{index}"));
        }

        private static void AssertAlternates(List<AIChatTurn> turns)
        {
            if (turns.Count == 0)
            {
                return;
            }

            Assert.Equal(AIChatLimits.UserRole, turns[0].Role);
            Assert.Equal(AIChatLimits.AssistantRole, turns[^1].Role);
            for (int index = 1; index < turns.Count; index++)
            {
                Assert.NotEqual(turns[index - 1].Role, turns[index].Role);
            }
        }

        /// <summary>
        /// An empty history gives an empty result, and a null history is refused.
        /// </summary>
        [Fact]
        public void Compact_EmptyHistory_GivesNothing()
        {
            Assert.Empty(AIChatHistoryCompactor.Compact([], Older, Max));
            Assert.Throws<ArgumentNullException>(() => AIChatHistoryCompactor.Compact(null!, Older, Max));
        }

        /// <summary>
        /// A short history is returned as it is: nothing is clipped or dropped when it fits.
        /// </summary>
        [Fact]
        public void Compact_ShortHistory_IsUnchanged()
        {
            var result = AIChatHistoryCompactor.Compact([User("first"), Assistant("answer one"), User("second"), Assistant("answer two")], Older, Max);

            Assert.Equal(["first", "answer one", "second", "answer two"], result.Select(turn => turn.Text));
            AssertAlternates(result);
        }

        /// <summary>
        /// The newest exchange (the last user message and the last answer) is sent in full even when it is long; every older message is clipped to the older limit at a word boundary with the mark.
        /// </summary>
        [Fact]
        public void Compact_NewestExchangeInFull_OlderMessagesClipped()
        {
            string longText = Words(200);
            var result = AIChatHistoryCompactor.Compact([User(longText), Assistant(longText), User(longText), Assistant(longText)], Older, 100000);

            Assert.Equal(4, result.Count);
            Assert.True(result[0].Text.Length <= Older);
            Assert.True(result[1].Text.Length <= Older);
            Assert.EndsWith(ConversionHelper.ClipEllipsis, result[0].Text, StringComparison.Ordinal);
            Assert.EndsWith(ConversionHelper.ClipEllipsis, result[1].Text, StringComparison.Ordinal);
            Assert.Equal(longText, result[2].Text);
            Assert.Equal(longText, result[3].Text);
            Assert.Matches(@"word\d+" + ConversionHelper.ClipEllipsis + "$", result[0].Text);
        }

        /// <summary>
        /// An older message that is already short is left alone (no mark is added).
        /// </summary>
        [Fact]
        public void Compact_ShortOlderMessage_GetsNoMark()
        {
            var result = AIChatHistoryCompactor.Compact([User("short question"), Assistant("short answer"), User("now"), Assistant("then")], Older, Max);

            Assert.Equal("short question", result[0].Text);
            Assert.Equal("short answer", result[1].Text);
        }

        /// <summary>
        /// A history of one exchange is the newest exchange: it is never clipped, whatever its length.
        /// </summary>
        [Fact]
        public void Compact_OnlyOneExchange_IsNeverClipped()
        {
            string longText = Words(300);
            var result = AIChatHistoryCompactor.Compact([User(longText), Assistant(longText)], 50, 200);

            Assert.Equal([longText, longText], result.Select(turn => turn.Text));
        }

        /// <summary>
        /// The character budget drops the OLDEST messages first and keeps the newest ones; the result still starts with a user turn.
        /// </summary>
        [Fact]
        public void Compact_OverTheBudget_DropsTheOldestFirst()
        {
            string block = new('a', 200);
            var history = new List<AIChatTurn>();
            for (int index = 1; index <= 5; index++)
            {
                history.Add(User($"q{index} {block}"));
                history.Add(Assistant($"a{index} {block}"));
            }

            var result = AIChatHistoryCompactor.Compact(history, Older, 1000);

            Assert.True(result.Sum(turn => turn.Text.Length) <= 1000);
            Assert.StartsWith("q", result[0].Text, StringComparison.Ordinal);
            Assert.StartsWith("a5", result[^1].Text, StringComparison.Ordinal);
            Assert.StartsWith("q5", result[^2].Text, StringComparison.Ordinal);
            Assert.DoesNotContain(result, turn => turn.Text.StartsWith("q1 ", StringComparison.Ordinal));
            AssertAlternates(result);
        }

        /// <summary>
        /// When the newest exchange alone is over the budget, it is still sent in full and every older message is dropped.
        /// </summary>
        [Fact]
        public void Compact_NewestExchangeOverTheBudget_KeepsItAndDropsTheRest()
        {
            string big = new('b', 3000);
            var result = AIChatHistoryCompactor.Compact([User("old question"), Assistant("old answer"), User(big), Assistant(big)], Older, 1000);

            Assert.Equal([big, big], result.Select(turn => turn.Text));
        }

        /// <summary>
        /// The budget never leaves an assistant turn first: a dropped user message takes its answer with it.
        /// </summary>
        [Fact]
        public void Compact_BudgetCutInTheMiddleOfAnExchange_StartsWithAUserTurn()
        {
            for (int max = 200; max < 1200; max += 37)
            {
                var result = AIChatHistoryCompactor.Compact([User(new string('1', 250)), Assistant(new string('2', 250)), User(new string('3', 250)), Assistant(new string('4', 250)), User("five"), Assistant("six")], Older, max);

                AssertAlternates(result);
            }
        }

        /// <summary>
        /// The history read from the database may start with an assistant message (a window cut in the middle of an exchange): the leading assistant turns are skipped, as the old code did.
        /// </summary>
        [Fact]
        public void Compact_StartsWithAnAssistantTurn_SkipsToTheFirstUserTurn()
        {
            var result = AIChatHistoryCompactor.Compact([Assistant("a cut-off answer"), User("earlier question"), Assistant("earlier answer")], Older, Max);

            Assert.Equal(["earlier question", "earlier answer"], result.Select(turn => turn.Text));
        }

        /// <summary>
        /// A refused answer (every standard refusal text, English and Spanish) is dropped together with the user message that caused it, and the exchanges around it are kept.
        /// </summary>
        /// <param name="refusal">The stored refusal text.</param>
        [Theory]
        [InlineData(AIChatMessages.RefusedGeneralEn)]
        [InlineData(AIChatMessages.RefusedGeneralEs)]
        [InlineData(AIChatMessages.RefusedRulesEn)]
        [InlineData(AIChatMessages.RefusedSensitiveInputEn)]
        [InlineData(AIChatMessages.RefusedSensitiveReplyEs)]
        [InlineData(AIChatMessages.RefusedDeleteEn)]
        [InlineData(AIChatMessages.RefusedTenantEs)]
        [InlineData(AIChatMessages.RefusedNoChangeEn)]
        [InlineData(AIChatMessages.RefusedRightEn)]
        [InlineData(AIChatMessages.RefusedCatalogEs)]
        public void Compact_RefusedExchange_IsLeftOutWithItsUserMessage(string refusal)
        {
            var result = AIChatHistoryCompactor.Compact([User("good question"), Assistant("good answer"), User("delete everything forever"), Assistant(refusal), User("next question"), Assistant("next answer")], Older, Max);

            Assert.Equal(["good question", "good answer", "next question", "next answer"], result.Select(turn => turn.Text));
            AssertAlternates(result);
        }

        /// <summary>
        /// A refusal in the newest exchange is dropped too, so the newest exchange kept in full is the last one that was answered; a history that is only a refusal gives nothing.
        /// </summary>
        [Fact]
        public void Compact_RefusalIsTheLastExchange_TheLastAnsweredExchangeIsTheNewest()
        {
            string longText = Words(100);
            var result = AIChatHistoryCompactor.Compact([User(longText), Assistant(longText), User("bad"), Assistant(AIChatMessages.RefusedGeneralEn)], Older, Max);

            Assert.Equal([longText, longText], result.Select(turn => turn.Text));
            Assert.Empty(AIChatHistoryCompactor.Compact([User("bad"), Assistant(AIChatMessages.RefusedRulesEs)], Older, Max));
        }

        /// <summary>
        /// A message that only looks like a refusal (different text, or the text typed by the user) is kept: only an assistant message that equals a standard refusal text is dropped.
        /// </summary>
        [Fact]
        public void Compact_LookalikeOfARefusal_IsKept()
        {
            var result = AIChatHistoryCompactor.Compact([User(AIChatMessages.RefusedGeneralEn), Assistant("I cannot help with that request, but open the Families page."), User("ok"), Assistant("fine")], Older, Max);

            Assert.Equal(4, result.Count);
        }

        /// <summary>
        /// Two turns of the same role in a row keep the later one, so the sequence alternates; a last user message with no answer is dropped because the new user message follows it; blank messages are skipped.
        /// </summary>
        [Fact]
        public void Compact_RepeatedRolesBlankAndUnansweredTurns_AreNormalised()
        {
            var result = AIChatHistoryCompactor.Compact([User("first try"), User("second try"), Assistant("answer"), User("   "), Assistant(""), User("last question with no answer")], Older, Max);

            Assert.Equal(["second try", "answer"], result.Select(turn => turn.Text));
            AssertAlternates(result);
        }

        /// <summary>
        /// A history that holds only a user turn gives nothing (the unanswered message is dropped).
        /// </summary>
        [Fact]
        public void Compact_OnlyAnUnansweredUserTurn_GivesNothing()
        {
            Assert.Empty(AIChatHistoryCompactor.Compact([User("question")], Older, Max));
        }

        /// <summary>
        /// A clipped older message never splits a surrogate pair, so the text sent to the model is valid.
        /// </summary>
        [Fact]
        public void Compact_OlderMessageWithEmoji_IsNotSplit()
        {
            string emoji = string.Concat(Enumerable.Repeat("\U0001F600", 400));
            var result = AIChatHistoryCompactor.Compact([User(emoji), Assistant(emoji), User("now"), Assistant("then")], Older, 100000);

            string clipped = result[0].Text;
            Assert.True(clipped.Length <= Older);
            Assert.True(char.IsLowSurrogate(clipped[^2]));
        }

        /// <summary>
        /// The result is a new list of new turns: the input turns are not changed.
        /// </summary>
        [Fact]
        public void Compact_DoesNotChangeTheInput()
        {
            string longText = Words(200);
            var input = new List<AIChatTurn> { User(longText), Assistant(longText), User("a"), Assistant("b") };

            _ = AIChatHistoryCompactor.Compact(input, Older, Max);

            Assert.Equal(longText, input[0].Text);
            Assert.Equal(4, input.Count);
        }

        /// <summary>
        /// A ten-message history of long messages is cut down to the budget: the newest exchange in full, the older messages clipped, and as many of the newest older messages as fit.
        /// </summary>
        [Fact]
        public void Compact_TenLongMessages_StaysInsideTheBudget()
        {
            string longText = Words(200);
            var history = new List<AIChatTurn>();
            for (int index = 0; index < 5; index++)
            {
                history.Add(User(longText));
                history.Add(Assistant(longText));
            }

            var result = AIChatHistoryCompactor.Compact(history, Older, Max);

            Assert.True(result.Count < 10);
            Assert.True(result.Count >= 2);
            Assert.True(result.Take(result.Count - 2).All(turn => turn.Text.Length <= Older));
            Assert.Equal(longText, result[^1].Text);
            Assert.Equal(longText, result[^2].Text);
            Assert.True(result.Take(result.Count - 2).Sum(turn => turn.Text.Length) + (2 * longText.Length) <= Max);
            AssertAlternates(result);
        }
    }
}
