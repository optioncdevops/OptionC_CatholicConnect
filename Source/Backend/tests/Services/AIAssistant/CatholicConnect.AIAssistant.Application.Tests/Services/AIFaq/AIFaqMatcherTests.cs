namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIFaq
{
    /// <summary>
    /// Tests for <see cref="AIFaqMatcher"/>, the one rule set that turns a question into the forms the FAQ compares: the normalization (case, accents, the ñ rule, punctuation, the inverted marks of Spanish, white
    /// space, digits of other scripts, zero-width characters, compatibility forms), the key (full text, stop words kept), the keyword set (stop words out, distinct, sorted, negations kept), the Jaccard similarity, the
    /// best candidate, the phrase set and the personal data check.
    /// </summary>
    public class AIFaqMatcherTests
    {
        // ---- Normalize ----

        /// <summary>
        /// The enye rule makes "año" and "ano" two different keys, and a decomposed enye (n and a combining tilde) equals the composed one.
        /// </summary>
        [Fact]
        public void Key_EnyeIsADistinctLetter_ComposedAndDecomposedAreTheSame()
        {
            Assert.NotEqual(AIFaqMatcher.Key("año"), AIFaqMatcher.Key("ano"));
            Assert.Equal(AIFaqMatcher.Key("año"), AIFaqMatcher.Key("año"));
        }

        /// <summary>
        /// Normalize is the shared matching routine (ConversionHelper.ToMatchingText, tested in the Unified tests): the matcher adds nothing of its own to it.
        /// </summary>
        [Fact]
        public void Normalize_IsTheSharedMatchingRoutine()
        {
            Assert.Equal(ConversionHelper.ToMatchingText("¿Cómo agrego una Familia, año?"), AIFaqMatcher.Normalize("¿Cómo agrego una Familia, año?"));
            Assert.Equal("como agrego una familia año", AIFaqMatcher.Normalize("¿Cómo agrego una Familia, año?"));
        }

        // ---- Key ----

        /// <summary>
        /// The key is 64 lower-case hexadecimal characters and is the same for every spelling of the question that normalizes alike.
        /// </summary>
        [Fact]
        public void Key_IsSixtyFourHexCharacters_AndStableAcrossSpellings()
        {
            string key = AIFaqMatcher.Key("How do I add a family?");

            Assert.Equal(64, key.Length);
            Assert.Matches("^[0-9a-f]{64}$", key);
            Assert.Equal(key, AIFaqMatcher.Key("  how DO i add A family "));
            Assert.Equal(key, AIFaqMatcher.Key("how, do I add a family???"));
            Assert.Equal(key, AIFaqMatcher.Key("how​ do I add a family"));
        }

        /// <summary>
        /// The key is made from the FULL normalized text, stop words included: a question with other function words is another key, so an exact match is exact (the keyword overlap is the tolerant side).
        /// </summary>
        [Fact]
        public void Key_KeepsTheStopWords()
        {
            Assert.NotEqual(AIFaqMatcher.Key("How do I add a family"), AIFaqMatcher.Key("How can I add a family"));
            Assert.NotEqual(AIFaqMatcher.Key("add family"), AIFaqMatcher.Key("how do I add a family"));
            Assert.Equal(AIFaqMatcher.TokenSet("How do I add a family"), AIFaqMatcher.TokenSet("How can I add a family"));
        }

        /// <summary>
        /// Different words give different keys, and the key of an empty or punctuation-only text is the key of the empty text.
        /// </summary>
        [Fact]
        public void Key_DifferentWords_DifferentKeys_AndEmptyTextsShareTheEmptyKey()
        {
            Assert.NotEqual(AIFaqMatcher.Key("add a family"), AIFaqMatcher.Key("remove a family"));
            Assert.Equal(AIFaqMatcher.Key(string.Empty), AIFaqMatcher.Key("¿?!"));
            Assert.Equal(AIFaqMatcher.Key(string.Empty), AIFaqMatcher.Key(null));
            Assert.Equal(HashEncryption.Sha256Hex(string.Empty), AIFaqMatcher.Key(string.Empty));
        }

        // ---- TokenSet ----

        /// <summary>
        /// The keyword set drops the stop words, keeps each word once and sorts the words in ordinal order.
        /// </summary>
        /// <param name="text">The text typed.</param>
        /// <param name="expected">The keyword set.</param>
        [Theory]
        [InlineData("How do I add a family?", "add family how")]
        [InlineData("add the family and add the family", "add family")]
        [InlineData("Zebra apple Mango", "apple mango zebra")]
        [InlineData("¿Cómo puedo agregar una familia?", "agregar como familia")]
        [InlineData("¿Cómo puedo agregar a la familia de mi parroquia?", "agregar como familia parroquia")]
        [InlineData("how do I NOT add a family", "add family how not")]
        [InlineData("how do I add 3 families", "3 add families how")]
        public void TokenSet_StopWordsOut_DistinctAndSorted(string text, string expected)
        {
            Assert.Equal(expected, AIFaqMatcher.TokenSet(text));
        }

        /// <summary>
        /// A text with only stop words, or no word at all, has an empty keyword set.
        /// </summary>
        /// <param name="text">The text typed.</param>
        [Theory]
        [InlineData("can I please")]
        [InlineData("¿?")]
        [InlineData("")]
        [InlineData(null)]
        public void TokenSet_OnlyStopWords_IsEmpty(string? text)
        {
            Assert.Equal(string.Empty, AIFaqMatcher.TokenSet(text));
        }

        /// <summary>
        /// The negations and the question words are not stop words: "no", "not", "never", "sin" and "nunca" change the meaning, and "how" and "where" tell two questions apart.
        /// </summary>
        [Fact]
        public void StopWords_NeverHoldANegationOrAQuestionWord()
        {
            string[] meaningful = ["no", "not", "never", "sin", "nunca", "without", "how", "what", "where", "when", "who", "como", "donde", "cuando", "quien", "son", "he"];

            Assert.All(meaningful, word => Assert.DoesNotContain(word, AIFaqMatcher.StopWords));
            Assert.All(AIFaqMatcher.StopWords, word => Assert.Equal(word, AIFaqMatcher.Normalize(word)));
        }

        /// <summary>
        /// The number of keywords of a set.
        /// </summary>
        /// <param name="tokenSet">The keyword set.</param>
        /// <param name="expected">The count.</param>
        [Theory]
        [InlineData("add family how", 3)]
        [InlineData("family", 1)]
        [InlineData("", 0)]
        [InlineData("   ", 0)]
        [InlineData(null, 0)]
        public void CountTokens_CountsTheWords(string? tokenSet, int expected)
        {
            Assert.Equal(expected, AIFaqMatcher.CountTokens(tokenSet));
        }

        // ---- Similarity ----

        /// <summary>
        /// The Jaccard similarity is the shared words over the words of both: 1 for the same set, 0 for none in common, a fraction between.
        /// </summary>
        /// <param name="first">The first set.</param>
        /// <param name="second">The second set.</param>
        /// <param name="expected">The similarity.</param>
        [Theory]
        [InlineData("add family how", "add family how", 1.0)]
        [InlineData("add family how", "how family add", 1.0)]
        [InlineData("add family how", "add family", 2.0 / 3.0)]
        [InlineData("add family", "add parish", 1.0 / 3.0)]
        [InlineData("add family", "remove parish", 0.0)]
        [InlineData("a b c d", "a b c e", 3.0 / 5.0)]
        [InlineData("", "add family", 0.0)]
        [InlineData("add family", "", 0.0)]
        [InlineData(null, null, 0.0)]
        public void Similarity_IsTheJaccardOverlap(string? first, string? second, double expected)
        {
            Assert.Equal(expected, AIFaqMatcher.Similarity(first, second), 9);
        }

        // ---- FindBest ----

        private static AIFaqCandidateResult Candidate(int faqId, string tokenSet, string? route = null)
        {
            return new AIFaqCandidateResult { FaqId = faqId, TokenSet = tokenSet, RoutePath = route };
        }

        /// <summary>
        /// The best candidate is the one with the highest similarity at or above the threshold; below the threshold there is none.
        /// </summary>
        [Fact]
        public void FindBest_PicksTheHighestSimilarityAtOrAboveTheThreshold()
        {
            var candidates = new[] { Candidate(1, "add family"), Candidate(2, "add family how"), Candidate(3, "remove parish") };

            Assert.Equal(2, AIFaqMatcher.FindBest(candidates, "add family how", 0.85, 2)!.FaqId);
            Assert.Equal(1, AIFaqMatcher.FindBest(candidates, "add family", 0.85, 2)!.FaqId);
            Assert.Null(AIFaqMatcher.FindBest(candidates, "add parish how", 0.85, 2));
        }

        /// <summary>
        /// The threshold is inclusive: a similarity exactly at the threshold matches, one hair below does not.
        /// </summary>
        [Fact]
        public void FindBest_ThresholdIsInclusive()
        {
            var candidates = new[] { Candidate(1, "a b c d") };

            Assert.NotNull(AIFaqMatcher.FindBest(candidates, "a b c e", 3.0 / 5.0, 2));
            Assert.Null(AIFaqMatcher.FindBest(candidates, "a b c e", (3.0 / 5.0) + 0.0001, 2));
        }

        /// <summary>
        /// A question with fewer keywords than the minimum, and a candidate with fewer, never match by overlap (they can only match exactly).
        /// </summary>
        [Fact]
        public void FindBest_MinimumTokens_ApplyToTheQuestionAndToTheCandidate()
        {
            Assert.Null(AIFaqMatcher.FindBest([Candidate(1, "family")], "family", 0.85, 2));
            Assert.Null(AIFaqMatcher.FindBest([Candidate(1, "family")], "add family", 0.5, 2));
            Assert.Null(AIFaqMatcher.FindBest([Candidate(1, "add family")], "family", 0.5, 2));
            Assert.NotNull(AIFaqMatcher.FindBest([Candidate(1, "family")], "family", 0.85, 1));
        }

        /// <summary>
        /// On equal similarity a candidate of a page wins over one of every page, even when it comes later in the list; otherwise the earlier one (the more used entry) wins.
        /// </summary>
        [Fact]
        public void FindBest_EqualSimilarity_PagePreferredThenListOrder()
        {
            var portalWide = Candidate(1, "add family how");
            var page = Candidate(2, "add family how", "/families");
            var anotherPortalWide = Candidate(3, "add family how");

            Assert.Equal(2, AIFaqMatcher.FindBest([portalWide, page], "add family how", 0.85, 2)!.FaqId);
            Assert.Equal(1, AIFaqMatcher.FindBest([portalWide, anotherPortalWide], "add family how", 0.85, 2)!.FaqId);
        }

        /// <summary>
        /// A higher similarity beats the page preference, and no candidates give none.
        /// </summary>
        [Fact]
        public void FindBest_HigherSimilarityBeatsThePagePreference_AndNoCandidatesGiveNone()
        {
            var better = Candidate(1, "add family how");
            var onPage = Candidate(2, "add family how today", "/families");

            Assert.Equal(1, AIFaqMatcher.FindBest([onPage, better], "add family how", 0.5, 2)!.FaqId);
            Assert.Null(AIFaqMatcher.FindBest([], "add family how", 0.5, 2));
            Assert.Throws<ArgumentNullException>(() => AIFaqMatcher.FindBest(null!, "add family", 0.5, 2));
        }

        // ---- BuildPhrases ----

        /// <summary>
        /// The phrase set holds the canonical question first, then the other phrasings, each with its key and keyword set, and a phrasing that normalizes like an earlier one is kept once.
        /// </summary>
        [Fact]
        public void BuildPhrases_CanonicalFirst_DeduplicatedByKey()
        {
            var phrases = AIFaqMatcher.BuildPhrases("  How do I add a family?  ", ["Add family", "how do i ADD a family", "add FAMILY!", "Register a family"]);

            Assert.Equal(["How do I add a family?", "Add family", "Register a family"], phrases.Select(phrase => phrase.PhraseText));
            Assert.Equal(AIFaqMatcher.Key("How do I add a family?"), phrases[0].PhraseKey);
            Assert.Equal("add family how", phrases[0].TokenSet);
            Assert.Equal("add family", phrases[1].TokenSet);
            Assert.All(phrases, phrase => Assert.Equal(64, phrase.PhraseKey.Length));
        }

        /// <summary>
        /// Blank phrases, phrases with no word and null entries are skipped, and no phrase list gives just the canonical question.
        /// </summary>
        [Fact]
        public void BuildPhrases_BlankNoWordAndNullEntries_AreSkipped()
        {
            Assert.Single(AIFaqMatcher.BuildPhrases("Add family", null));
            Assert.Single(AIFaqMatcher.BuildPhrases("Add family", []));
            Assert.Equal(2, AIFaqMatcher.BuildPhrases("Add family", ["", "   ", "¿?", null!, "Register a family"]).Count);
            Assert.Throws<ArgumentNullException>(() => AIFaqMatcher.BuildPhrases(null!, []));
        }

        // ---- LooksPersonal ----

        /// <summary>
        /// A text with an e-mail address, a phone number, a run of seven or more digits, or a secret looks personal.
        /// </summary>
        /// <param name="text">The text to check.</param>
        [Theory]
        [InlineData("My email is john@example.com, can you add him?")]
        [InlineData("write to a@b")]
        [InlineData("Call me at 555-123-4567")]
        [InlineData("my phone is (555) 123 4567")]
        [InlineData("id 1234567")]
        [InlineData("telefono ５５５１２３４５６")]
        [InlineData("1​2​3​4​5​6​7")]
        [InlineData("my key is sk-ant-abcdefghijklmnop")]
        [InlineData("card 4111 1111 1111 1111")]
        [InlineData("ssn 123-45-6789")]
        public void LooksPersonal_ContactDetailsAndSecrets_AreFlagged(string text)
        {
            Assert.True(AIFaqMatcher.LooksPersonal(text));
        }

        /// <summary>
        /// An ordinary question, with a few digits and no address, does not look personal, and a blank text is not personal.
        /// </summary>
        /// <param name="text">The text to check.</param>
        [Theory]
        [InlineData("How do I add a family?")]
        [InlineData("How do I add 3 families on page 12?")]
        [InlineData("¿Cómo agrego una familia a la parroquia?")]
        [InlineData("Where is the report of 2026")]
        [InlineData("john at example dot com")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void LooksPersonal_OrdinaryQuestions_AreNot(string? text)
        {
            Assert.False(AIFaqMatcher.LooksPersonal(text));
        }

        // ---- the precomputed keyword set, and the person name check ----

        /// <summary>
        /// The overload that takes the keyword set of the question already split into words gives the same similarity as the text overload for every pair, and ToWordSet splits once (distinct words, no empty entries).
        /// </summary>
        /// <param name="first">The first keyword set.</param>
        /// <param name="second">The second keyword set.</param>
        /// <param name="expected">The expected similarity.</param>
        [Theory]
        [InlineData("add family how", "add family how", 1.0)]
        [InlineData("add family how", "add family", 0.6666666666666666)]
        [InlineData("add family", "report year", 0.0)]
        [InlineData("", "add family", 0.0)]
        [InlineData("add family", "", 0.0)]
        public void Similarity_PrecomputedWordSet_GivesTheSameNumberAsTheTextOverload(string first, string second, double expected)
        {
            Assert.Equal(expected, AIFaqMatcher.Similarity(first, second), 10);
            Assert.Equal(expected, AIFaqMatcher.Similarity(AIFaqMatcher.ToWordSet(first), second), 10);
        }

        /// <summary>
        /// ToWordSet splits on single spaces, drops empty entries and repeated words, and an empty or null set gives no word.
        /// </summary>
        [Fact]
        public void ToWordSet_SplitsDistinctWords()
        {
            Assert.Equal(["add", "family"], AIFaqMatcher.ToWordSet(" add  family add ").Order());
            Assert.Empty(AIFaqMatcher.ToWordSet(null));
            Assert.Empty(AIFaqMatcher.ToWordSet(string.Empty));
            Assert.Throws<ArgumentNullException>(() => AIFaqMatcher.Similarity((IReadOnlySet<string>)null!, "add"));
        }

        /// <summary>
        /// FindBest splits the keyword set of the question once and still picks the same candidate: the best similarity wins, a page entry wins a tie.
        /// </summary>
        [Fact]
        public void FindBest_UsesThePrecomputedSetAndKeepsTheOrderRules()
        {
            List<AIFaqCandidateResult> candidates =
            [
                new() { FaqId = 1, RoutePath = null, TokenSet = "add family how" },
                new() { FaqId = 2, RoutePath = "/families", TokenSet = "add family how" },
                new() { FaqId = 3, RoutePath = null, TokenSet = "add family how today" }
            ];

            var best = AIFaqMatcher.FindBest(candidates, "add family how", 0.85, 2);

            Assert.Equal(2, best!.FaqId);
        }

        /// <summary>
        /// A person name (first or last name of the signed-in user) is found with both sides normalized (case, accents, punctuation) and as a part of the text; a name shorter than three characters, a blank name and a
        /// text without it are not.
        /// </summary>
        /// <param name="text">The text searched.</param>
        /// <param name="expected">True when a name is found.</param>
        [Theory]
        [InlineData("How does MARIA add a family?", true)]
        [InlineData("Ask Gonzalez's office", true)]
        [InlineData("Ask González for it", true)]
        [InlineData("How do I add a family?", false)]
        [InlineData("", false)]
        public void ContainsPersonName_FindsTheNormalizedName(string text, bool expected)
        {
            Assert.Equal(expected, AIFaqMatcher.ContainsPersonName(text, ["Maria", "Gonzalez"]));
        }

        /// <summary>
        /// A name shorter than the minimum, a blank name and a null name are never searched; a null list is refused.
        /// </summary>
        [Fact]
        public void ContainsPersonName_ShortBlankAndNullNames_AreIgnored()
        {
            Assert.False(AIFaqMatcher.ContainsPersonName("Al and Bo add a family", ["Al", "Bo", " ", null]));
            Assert.False(AIFaqMatcher.ContainsPersonName(null, ["Maria"]));
            Assert.Throws<ArgumentNullException>(() => AIFaqMatcher.ContainsPersonName("x", null!));
        }

        /// <summary>
        /// The stemmer joins the plural, the verb endings and the Spanish plurals of one word, and leaves the words it must not touch (a short word, the words of the exception list, a word that would become a negation).
        /// </summary>
        /// <param name="word">The normalized word.</param>
        /// <param name="expected">The stem.</param>
        [Theory]
        [InlineData("activities", "activity")]
        [InlineData("activity", "activity")]
        [InlineData("families", "family")]
        [InlineData("parishes", "parish")]
        [InlineData("parish", "parish")]
        [InlineData("events", "event")]
        [InlineData("create", "creat")]
        [InlineData("creates", "creat")]
        [InlineData("created", "creat")]
        [InlineData("creating", "creat")]
        [InlineData("added", "add")]
        [InlineData("adding", "add")]
        [InlineData("adds", "add")]
        [InlineData("stopped", "stop")]
        [InlineData("passing", "pass")]
        [InlineData("messages", "messag")]
        [InlineData("message", "messag")]
        [InlineData("pages", "page")]
        [InlineData("page", "page")]
        [InlineData("note", "note")]
        [InlineData("notes", "note")]
        [InlineData("news", "news")]
        [InlineData("status", "status")]
        [InlineData("statuses", "status")]
        [InlineData("address", "address")]
        [InlineData("addresses", "address")]
        [InlineData("actividades", "actividad")]
        [InlineData("actividad", "actividad")]
        [InlineData("acciones", "accion")]
        [InlineData("directores", "director")]
        [InlineData("meeting", "meet")]
        [InlineData("meetings", "meet")]
        [InlineData("need", "need")]
        [InlineData("add", "add")]
        [InlineData("not", "not")]
        public void Stem_JoinsTheFormsOfOneWord(string word, string expected)
        {
            Assert.Equal(expected, AIFaqMatcher.Stem(word));
        }

        /// <summary>
        /// A null word is refused; "note" never becomes the negation "not".
        /// </summary>
        [Fact]
        public void Stem_NullIsRefused_AndNoteIsNeverNot()
        {
            Assert.Throws<ArgumentNullException>(() => AIFaqMatcher.Stem(null!));
            Assert.NotEqual("not", AIFaqMatcher.Stem("note"));
        }

        /// <summary>
        /// A word is folded to the word of its family (English and Spanish, any form), to its stem when it has no family, and to nothing when it is a filler.
        /// </summary>
        /// <param name="word">The normalized word.</param>
        /// <param name="expected">The folded word; empty for a filler.</param>
        [Theory]
        [InlineData("create", "add")]
        [InlineData("creating", "add")]
        [InlineData("new", "add")]
        [InlineData("register", "add")]
        [InlineData("registered", "add")]
        [InlineData("making", "add")]
        [InlineData("agrego", "add")]
        [InlineData("añadir", "add")]
        [InlineData("nueva", "add")]
        [InlineData("modify", "edit")]
        [InlineData("updated", "edit")]
        [InlineData("cambiar", "edit")]
        [InlineData("remove", "delete")]
        [InlineData("borrar", "delete")]
        [InlineData("see", "view")]
        [InlineData("show", "view")]
        [InlineData("find", "view")]
        [InlineData("buscar", "view")]
        [InlineData("where", "")]
        [InlineData("donde", "")]
        [InlineData("como", "")]
        [InlineData("how", "")]
        [InlineData("activities", "activity")]
        [InlineData("not", "not")]
        [InlineData("news", "news")]
        [InlineData("want", "")]
        [InlineData("needs", "")]
        [InlineData("steps", "")]
        [InlineData("quiero", "")]
        public void Fold_UsesTheFamilyTheStemOrNothing(string word, string expected)
        {
            Assert.Equal(expected, AIFaqMatcher.Fold(word));
        }

        /// <summary>
        /// The stored keyword set is not changed by the folding: the same text still gives the same sorted keywords (the saved phrases and the PowerShell builder rely on it).
        /// </summary>
        [Fact]
        public void TokenSet_IsNotFolded()
        {
            Assert.Equal("activity create new want", AIFaqMatcher.TokenSet("I want to create a new activity"));
        }

        /// <summary>
        /// A keyword set is folded word by word: the family, the stem and the fillers apply and each word stays once; a null or empty set gives an empty set.
        /// </summary>
        [Fact]
        public void FoldedWordSet_FoldsEveryWordOnce()
        {
            Assert.Equal(["activity", "add"], AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("I want to create a new activity")).Order());
            Assert.Equal(["activity", "add"], AIFaqMatcher.FoldedWordSet("activities add create how new").Order());
            Assert.Empty(AIFaqMatcher.FoldedWordSet(null));
            Assert.Empty(AIFaqMatcher.FoldedWordSet(string.Empty));
            Assert.Empty(AIFaqMatcher.FoldedWordSet("need want"));
        }

        /// <summary>
        /// A word belongs to one family only, and no family word is a filler or a negation, so the folding is a function and never turns a meaningful word into nothing or into a "not".
        /// </summary>
        [Fact]
        public void WordFamilies_AreDisjointAndNeverHoldFillersOrNegations()
        {
            var stems = AIFaqMatcher.WordFamilySource.SelectMany(family => family.Words.Select(word => (Stem: AIFaqMatcher.Stem(AIFaqMatcher.Normalize(word)), family.Target))).GroupBy(item => item.Stem).ToList();
            var fillerStems = AIFaqMatcher.FillerWords.Select(word => AIFaqMatcher.Stem(AIFaqMatcher.Normalize(word))).ToHashSet();
            var negationStems = AIFaqMatcher.NegationWords.Select(word => AIFaqMatcher.Stem(AIFaqMatcher.Normalize(word))).ToHashSet();

            Assert.All(stems, group => Assert.Single(group.Select(item => item.Target).Distinct()));
            Assert.All(stems, group => Assert.DoesNotContain(group.Key, fillerStems));
            Assert.All(stems, group => Assert.DoesNotContain(group.Key, negationStems));
            Assert.All(AIFaqMatcher.NegationWords, word => Assert.DoesNotContain(word, AIFaqMatcher.StopWords));
            Assert.All(AIFaqMatcher.ActionWords, action => Assert.Contains(action, AIFaqMatcher.WordFamilySource.Select(family => family.Target)));
        }

        /// <summary>
        /// The same meaning in other words is found: plural and verb forms, "new" and "create" as "add", fillers such as "I want" ignored, and the extra words of the longer question counted in the overlap.
        /// </summary>
        [Fact]
        public void FoldedSimilarity_SameMeaningInOtherWords_IsHigh()
        {
            var add = AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("How do I add an activity?"));

            Assert.Equal(1.0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("I want to create a new activity")), add), 9);
            Assert.Equal(1.0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("Where do I add activities")), add), 9);
            Assert.Equal(2.0 / 3.0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("How can I add a new activity to the parish")), add), 9);
            Assert.Equal(1.0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("¿Cómo agrego una actividad?")), AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("¿Dónde creo una actividad?"))), 9);
        }

        /// <summary>
        /// Two different actions never match (add, edit, delete, view), however many other words they share; a set with no action still compares by overlap.
        /// </summary>
        [Fact]
        public void FoldedSimilarity_DifferentActions_AreNeverTheSameQuestion()
        {
            var add = AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("How do I add an activity?"));

            Assert.Equal(0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("How do I delete an activity?")), add));
            Assert.Equal(0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("How do I edit an activity?")), add));
            Assert.Equal(0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("Where can I see the activity?")), add));
            Assert.Equal(0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("¿Cómo elimino una actividad?")), AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("¿Cómo agrego una actividad?"))));
            Assert.True(AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("activity calendar")), add) > 0);
        }

        /// <summary>
        /// A negated question and a question without a negation never match (English and Spanish), also when the overlap alone would reach the threshold; two negated questions compare normally.
        /// </summary>
        [Fact]
        public void FoldedSimilarity_OneSideNegated_IsNeverTheSameQuestion()
        {
            var add = AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("How do I add an activity?"));

            Assert.Equal(0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("How do I not add an activity?")), add));
            Assert.Equal(0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("Why can't I add an activity?")), add));
            Assert.Equal(0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("¿Cómo agrego una actividad sin fecha?")), AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("¿Cómo agrego una actividad?"))));
            Assert.Equal(1.0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("Why can't I add an activity?")), AIFaqMatcher.FoldedWordSet(AIFaqMatcher.TokenSet("Why cant I create an activity?"))), 9);
        }

        /// <summary>
        /// An empty set, a null set and a null argument: 0 for an empty side, an exception for a null argument.
        /// </summary>
        [Fact]
        public void FoldedSimilarity_EmptyAndNull()
        {
            var add = AIFaqMatcher.FoldedWordSet("activity add");

            Assert.Equal(0, AIFaqMatcher.FoldedSimilarity(AIFaqMatcher.FoldedWordSet(null), add));
            Assert.Equal(0, AIFaqMatcher.FoldedSimilarity(add, AIFaqMatcher.FoldedWordSet(string.Empty)));
            Assert.Throws<ArgumentNullException>(() => AIFaqMatcher.FoldedSimilarity(null!, add));
            Assert.Throws<ArgumentNullException>(() => AIFaqMatcher.FoldedSimilarity(add, null!));
        }

        /// <summary>
        /// The chat finds the entry for a re-worded question at the shipped threshold of 0.75, and does not answer a question about another action or a negated one from it.
        /// </summary>
        [Fact]
        public void FindBest_RewordedQuestion_FindsTheEntryButNeverAnotherAction()
        {
            var candidates = new[] { Candidate(1, AIFaqMatcher.TokenSet("How do I add an activity?"), "/activities"), Candidate(2, AIFaqMatcher.TokenSet("Where can I see the activities by month?"), "/activities") };

            Assert.Equal(1, AIFaqMatcher.FindBest(candidates, AIFaqMatcher.TokenSet("I want to create a new activity"), 0.75, 2)!.FaqId);
            Assert.Equal(1, AIFaqMatcher.FindBest(candidates, AIFaqMatcher.TokenSet("How can I add a new activity"), 0.75, 2)!.FaqId);
            Assert.Null(AIFaqMatcher.FindBest(candidates, AIFaqMatcher.TokenSet("How can I add a new activity to the parish"), 0.75, 2));
            Assert.Equal(1, AIFaqMatcher.FindBest(candidates, AIFaqMatcher.TokenSet("How can I add a new activity to the parish"), 0.6, 2)!.FaqId);
            Assert.Equal(1, AIFaqMatcher.FindBest(candidates, AIFaqMatcher.TokenSet("add activity"), 0.75, 2)!.FaqId);
            Assert.Null(AIFaqMatcher.FindBest(candidates, AIFaqMatcher.TokenSet("How do I delete an activity?"), 0.5, 2));
            Assert.Null(AIFaqMatcher.FindBest(candidates, AIFaqMatcher.TokenSet("How do I edit an activity?"), 0.5, 2));
            Assert.Null(AIFaqMatcher.FindBest(candidates, AIFaqMatcher.TokenSet("How do I not add an activity?"), 0.5, 2));
        }

        /// <summary>
        /// On equal tolerant similarity the candidate with the very same keywords beats one that matches only after folding, whatever their order in the list.
        /// </summary>
        [Fact]
        public void FindBest_EqualFoldedSimilarity_PrefersTheCandidateWithTheSameKeywords()
        {
            var candidates = new[] { Candidate(1, "activity create"), Candidate(2, "activity add") };

            Assert.Equal(2, AIFaqMatcher.FindBest(candidates, "activity add", 0.75, 2)!.FaqId);
            Assert.Equal(1, AIFaqMatcher.FindBest(candidates, "activity create", 0.75, 2)!.FaqId);
        }

        /// <summary>
        /// A question or a candidate that is left with fewer than the minimum keywords after the fillers are dropped cannot match by overlap, as one that had too few before folding cannot.
        /// </summary>
        [Fact]
        public void FindBest_OnlyFillersAfterFolding_NeverMatchByOverlap()
        {
            Assert.Null(AIFaqMatcher.FindBest([Candidate(1, "activity want")], "need want", 0.1, 2));
            Assert.Null(AIFaqMatcher.FindBest([Candidate(1, "need want")], "activity want", 0.1, 2));
            Assert.Null(AIFaqMatcher.FindBest([Candidate(1, "need want")], "need want", 0.1, 2));
        }
    }
}
