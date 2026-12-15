namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIChatTexts"/>: the language a user is answered in and the English or Spanish wording of the fixed texts.
    /// </summary>
    public class AIChatTextsTests
    {
        /// <summary>
        /// The user's language wins, the account default is used when the user's is empty or automatic, and anything unknown is English.
        /// </summary>
        /// <param name="user">The user's language.</param>
        /// <param name="account">The account default.</param>
        /// <param name="expected">The language of the fixed texts.</param>
        [Theory]
        [InlineData("es", "en", "es")]
        [InlineData("en", "es", "en")]
        [InlineData("ES", null, "es")]
        [InlineData(null, "es", "es")]
        [InlineData("", "es", "es")]
        [InlineData("auto", "es", "es")]
        [InlineData("auto", "auto", "en")]
        [InlineData(null, null, "en")]
        [InlineData("fr", "es", "en")]
        [InlineData(" es ", null, "es")]
        public void ResolveLanguage_UserAndAccount_GiveEnglishOrSpanish(string? user, string? account, string expected)
        {
            Assert.Equal(expected, AIChatTexts.ResolveLanguage(user, account));
        }

        /// <summary>
        /// The texts of the reasons map to the right sentence in both languages (the limit and no budget share the limit text).
        /// </summary>
        /// <param name="reason">The reason code.</param>
        /// <param name="english">The English text.</param>
        /// <param name="spanish">The Spanish text.</param>
        [Theory]
        [InlineData(AIAssistantReason.NoAccount, AIChatMessages.NotEnabledEn, AIChatMessages.NotEnabledEs)]
        [InlineData(AIAssistantReason.Disabled, AIChatMessages.NotEnabledEn, AIChatMessages.NotEnabledEs)]
        [InlineData(AIAssistantReason.UserNotAllowed, AIChatMessages.UserNotAllowedEn, AIChatMessages.UserNotAllowedEs)]
        [InlineData(AIAssistantReason.NoKey, AIChatMessages.KeyUnavailableEn, AIChatMessages.KeyUnavailableEs)]
        [InlineData(AIAssistantReason.KeyInvalid, AIChatMessages.KeyUnavailableEn, AIChatMessages.KeyUnavailableEs)]
        [InlineData(AIAssistantReason.LimitReached, AIChatMessages.LimitReachedEn, AIChatMessages.LimitReachedEs)]
        [InlineData(AIAssistantReason.NoModel, AIChatMessages.NotAvailableEn, AIChatMessages.NotAvailableEs)]
        [InlineData(AIAssistantReason.Ok, AIChatMessages.NotAvailableEn, AIChatMessages.NotAvailableEs)]
        public void GetForReason_Reason_GivesTheSentenceInBothLanguages(AIAssistantReason reason, string english, string spanish)
        {
            Assert.Equal(english, AIChatTexts.GetForReason((int)reason, AIChatMessages.English));
            Assert.Equal(spanish, AIChatTexts.GetForReason((int)reason, AIChatMessages.Spanish));
            Assert.Equal(english, AIChatTexts.GetForReason((int)reason, "fr"));
        }

        /// <summary>
        /// A value that is not a reason gets the "not available" text.
        /// </summary>
        [Fact]
        public void GetForReason_UnknownReason_IsNotAvailable()
        {
            Assert.Equal(AIChatMessages.NotAvailableEn, AIChatTexts.GetForReason(77, "en"));
        }

        /// <summary>
        /// Every fixed text is a sentence that ends with a full stop and starts with a capital letter (sentence case).
        /// </summary>
        [Fact]
        public void Texts_AreSentenceCaseSentences()
        {
            foreach (var text in Enum.GetValues<AIChatText>())
            {
                foreach (string language in new[] { AIChatMessages.English, AIChatMessages.Spanish })
                {
                    string sentence = AIChatTexts.Get(text, language);

                    Assert.EndsWith(".", sentence, StringComparison.Ordinal);
                    Assert.True(char.IsUpper(sentence[0]), sentence);
                }
            }
        }

        /// <summary>
        /// The language of a text written before the user is known (a rate limit refusal) follows the first language of the Accept-Language header: Spanish for es and es-XX, otherwise English.
        /// </summary>
        /// <param name="header">The header value.</param>
        /// <param name="expected">The language.</param>
        [Theory]
        [InlineData(null, "en")]
        [InlineData("", "en")]
        [InlineData("en-US,en;q=0.9", "en")]
        [InlineData("es", "es")]
        [InlineData("ES-mx,es;q=0.9,en;q=0.8", "es")]
        [InlineData("es;q=0.9", "es")]
        [InlineData("en-US,es;q=0.9", "en")]
        [InlineData("esperanto", "en")]
        [InlineData("fr-FR", "en")]
        public void ResolveRequestLanguage_AcceptLanguage_GivesEnglishOrSpanish(string? header, string expected)
        {
            Assert.Equal(expected, AIChatTexts.ResolveRequestLanguage(header));
        }

        /// <summary>
        /// The too-many-requests text exists in both languages and says to wait.
        /// </summary>
        [Fact]
        public void Get_TooManyRequests_HasBothLanguages()
        {
            Assert.Equal(AIChatMessages.TooManyRequestsEn, AIChatTexts.Get(AIChatText.TooManyRequests, AIChatMessages.English));
            Assert.Equal(AIChatMessages.TooManyRequestsEs, AIChatTexts.Get(AIChatText.TooManyRequests, AIChatMessages.Spanish));
        }

        /// <summary>
        /// The two daily-limit texts exist in both languages, are sentence case, and tell the person to try again tomorrow or contact the administrator.
        /// </summary>
        [Fact]
        public void Get_DailyLimits_HaveBothLanguagesAndASentenceCaseNextStep()
        {
            Assert.Equal(AIChatMessages.DailyLimitUserEn, AIChatTexts.Get(AIChatText.DailyLimitUser, AIChatMessages.English));
            Assert.Equal(AIChatMessages.DailyLimitUserEs, AIChatTexts.Get(AIChatText.DailyLimitUser, AIChatMessages.Spanish));
            Assert.Equal(AIChatMessages.DailyLimitAccountEn, AIChatTexts.Get(AIChatText.DailyLimitAccount, AIChatMessages.English));
            Assert.Equal(AIChatMessages.DailyLimitAccountEs, AIChatTexts.Get(AIChatText.DailyLimitAccount, "es"));
            Assert.NotEqual(AIChatMessages.DailyLimitUserEn, AIChatMessages.DailyLimitAccountEn);
            Assert.Contains("try again tomorrow", AIChatMessages.DailyLimitUserEn, StringComparison.Ordinal);
            Assert.Contains("contact your administrator", AIChatMessages.DailyLimitAccountEn, StringComparison.Ordinal);
            Assert.Contains("ma\u00f1ana", AIChatMessages.DailyLimitUserEs, StringComparison.Ordinal);
            Assert.Contains("administrador", AIChatMessages.DailyLimitAccountEs, StringComparison.Ordinal);
        }

        /// <summary>
        /// The supportive text, the harmful-request text and the people-data text exist in both languages, differ from each other and from the general refusal, are recognised as standard texts, and the supportive
        /// text names the emergency number, the crisis line, the pastor and the safe environment office of the diocese.
        /// </summary>
        [Fact]
        public void SafetyTexts_ExistInBothLanguagesAndSupportNamesHelp()
        {
            AIChatText[] texts = [AIChatText.SafetySupport, AIChatText.RefusedHarmful, AIChatText.RefusedPeopleData];
            foreach (var text in texts)
            {
                string english = AIChatTexts.Get(text, AIChatMessages.English);
                string spanish = AIChatTexts.Get(text, AIChatMessages.Spanish);
                Assert.False(string.IsNullOrWhiteSpace(english), text.ToString());
                Assert.NotEqual(english, spanish);
                Assert.NotEqual(AIChatMessages.RefusedGeneralEn, english);
                Assert.True(AIChatTexts.IsRefusalText(english), text.ToString());
                Assert.True(AIChatTexts.IsRefusalText(spanish), text.ToString());
            }

            Assert.Equal(3, texts.Select(text => AIChatTexts.Get(text, AIChatMessages.English)).Distinct(StringComparer.Ordinal).Count());
            foreach (string support in new[] { AIChatMessages.SafetySupportEn, AIChatMessages.SafetySupportEs })
            {
                Assert.Contains("911", support, StringComparison.Ordinal);
                Assert.Contains("988", support, StringComparison.Ordinal);
            }

            Assert.Contains("pastor", AIChatMessages.SafetySupportEn, StringComparison.Ordinal);
            Assert.Contains("safe environment", AIChatMessages.SafetySupportEn, StringComparison.Ordinal);
            Assert.Contains("párroco", AIChatMessages.SafetySupportEs, StringComparison.Ordinal);
            Assert.Contains("ambiente seguro", AIChatMessages.SafetySupportEs, StringComparison.Ordinal);
        }

        /// <summary>
        /// Every standard refusal text, in both languages, is recognised as a refusal (also with white space around it); the limit, availability and error texts and ordinary text are not.
        /// </summary>
        [Fact]
        public void IsRefusalText_RefusalTextsOnly()
        {
            AIChatText[] refusals =
            [
                AIChatText.RefusedGeneral, AIChatText.RefusedRules, AIChatText.RefusedSensitiveInput, AIChatText.RefusedSensitiveReply, AIChatText.RefusedDelete, AIChatText.RefusedTenant,
                AIChatText.RefusedNoChange, AIChatText.RefusedRight, AIChatText.RefusedCatalog, AIChatText.RefusedIllegal
            ];
            foreach (var text in refusals)
            {
                Assert.True(AIChatTexts.IsRefusalText(AIChatTexts.Get(text, AIChatMessages.English)), text.ToString());
                Assert.True(AIChatTexts.IsRefusalText("  " + AIChatTexts.Get(text, AIChatMessages.Spanish) + "\n"), text.ToString());
            }

            AIChatText[] others = [AIChatText.LimitReached, AIChatText.LimitWarning, AIChatText.NotAvailable, AIChatText.NotEnabled, AIChatText.UserNotAllowed, AIChatText.KeyUnavailable, AIChatText.ProviderError, AIChatText.TooManyRequests, AIChatText.DailyLimitUser, AIChatText.DailyLimitAccount];
            foreach (var text in others)
            {
                Assert.False(AIChatTexts.IsRefusalText(AIChatTexts.Get(text, AIChatMessages.English)), text.ToString());
            }

            Assert.False(AIChatTexts.IsRefusalText(null));
            Assert.False(AIChatTexts.IsRefusalText(string.Empty));
            Assert.False(AIChatTexts.IsRefusalText("  "));
            Assert.False(AIChatTexts.IsRefusalText("To add a family open /families and choose Add."));
            Assert.False(AIChatTexts.IsRefusalText(AIChatMessages.RefusedGeneralEn.ToUpperInvariant()));
        }
    }
}
