namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for <see cref="AIHowTo"/>: which messages are how-to questions, which one catalog action they name (never two pages, never a removal, never people or rights), the term sets that find the list page, and the answer
    /// (menu path, button, required fields, Save, the row menu of a change, the choice that opens the in-chat form and the list-page card).
    /// </summary>
    public class AIHowToTests
    {
        private static AINavigationCardResult DeaneryCard(params AINavigationLinkResult[] links)
        {
            return new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = "Deanery", Path = ["Diocese", "Deanery"], Route = "/deaneries", Links = [.. links] }] };
        }

        private static AINavigationLinkResult AddVicariateButton()
        {
            return new AINavigationLinkResult { Label = "Add Vicariate", Route = "/add-vicariate" };
        }

        // ---- the question ----

        /// <summary>How and where questions that ask to add (or change) something are how-to questions, in English and in Spanish, with the conjugated Spanish verbs.</summary>
        /// <param name="message">The message.</param>
        /// <param name="expected">The kind of change asked.</param>
        [Theory]
        [InlineData("How do I add a vicariate?", AIHowToKind.Add)]
        [InlineData("how can I create an announcement", AIHowToKind.Add)]
        [InlineData("How to register a deanery", AIHowToKind.Add)]
        [InlineData("Where can I add an announcement?", AIHowToKind.Add)]
        [InlineData("¿Cómo agrego un anuncio?", AIHowToKind.Add)]
        [InlineData("Como puedo crear un vicariato", AIHowToKind.Add)]
        [InlineData("Donde agrego un decanato", AIHowToKind.Add)]
        [InlineData("How do I edit a vicariate?", AIHowToKind.Edit)]
        [InlineData("how can I update an institute", AIHowToKind.Edit)]
        [InlineData("Como edito un vicariato", AIHowToKind.Edit)]
        public void GetKind_HowToQuestion_IsRead(string message, AIHowToKind expected)
        {
            Assert.Equal(expected, AIHowTo.GetKind(message));
        }

        /// <summary>A removal, a question about people or rights, a message that is not a how or where question, an unclear one (add and change) and a long one are not how-to questions.</summary>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData("How do I delete a vicariate?")]
        [InlineData("como elimino un vicariato")]
        [InlineData("How do I add members to a commission?")]
        [InlineData("How do I add a user?")]
        [InlineData("add a new vicariate")]
        [InlineData("How many parishes are in the diocese?")]
        [InlineData("How do I add or edit a vicariate?")]
        [InlineData("How do I add an announcement with the title Easter schedule for the whole parish starting next Monday for two weeks")]
        [InlineData("")]
        [InlineData(null)]
        public void GetKind_OtherMessage_IsNull(string? message)
        {
            Assert.Null(AIHowTo.GetKind(message));
        }

        // ---- the action ----

        /// <summary>An add question names the create action of the page, whatever noun the user used (vicariate or deanery, English or Spanish).</summary>
        /// <param name="message">The message.</param>
        [Theory]
        [InlineData("How do I add a vicariate?")]
        [InlineData("how do I add a deanery")]
        [InlineData("Como agrego un vicariato")]
        public void FindTarget_AddQuestion_IsTheCreateAction(string message)
        {
            var target = AIHowTo.FindTarget(AIChatLimits.DiocesePortal, message);

            Assert.NotNull(target);
            Assert.Equal(("AddVicariate", AIHowToKind.Add), (target.Action.Code, target.Kind));
            Assert.NotEmpty(target.MatchedNouns);
        }

        /// <summary>A change question names the action that changes an existing record.</summary>
        [Fact]
        public void FindTarget_EditQuestion_IsTheChangeAction()
        {
            var target = AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "How do I edit a vicariate?");

            Assert.NotNull(target);
            Assert.Equal(("UpdateVicariate", AIHowToKind.Edit), (target.Action.Code, target.Kind));
        }

        /// <summary>A question that names two pages, no page, a page of the other portal, or a page that has no action of the asked kind is not resolved (the model answers).</summary>
        [Fact]
        public void FindTarget_NoSinglePage_IsNull()
        {
            Assert.Null(AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "How do I add an announcement and a vicariate?"));
            Assert.Null(AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "How do I add a zebra?"));
            Assert.Null(AIHowTo.FindTarget(AIChatLimits.ParishPortal, "How do I add a vicariate?"));
            Assert.Null(AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "How do I edit an announcement?"));
            Assert.Null(AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "add a vicariate"));
        }

        /// <summary>A noun inside a longer noun of another page ("community" in "base community") does not make the question about two pages.</summary>
        [Fact]
        public void FindTarget_LongerNounWins()
        {
            var target = AIHowTo.FindTarget(AIChatLimits.ParishPortal, "How do I add a base community?");

            Assert.NotNull(target);
            Assert.Equal("CreateBaseCommunity", target.Action.Code);
        }

        // ---- the page ----

        /// <summary>The list page is looked for by the page title first, then by each noun, each term set once and at most four.</summary>
        [Fact]
        public void BuildPageTermSets_PageTitleThenNouns()
        {
            var action = AIActionCatalog.Find(AIChatLimits.DiocesePortal, "AddVicariate")!;

            var sets = AIHowTo.BuildPageTermSets(action);

            Assert.Equal(["vicariate", "deanery", "vicariato", "decanato"], sets.Select(set => string.Join(' ', set)));
            Assert.True(sets.Count <= AIHowTo.MaxPageAttempts);
        }

        // ---- the answer ----

        /// <summary>The add answer names the menu path, the button, the required fields (not the optional ones), Save, and offers the form here with one choice that opens the form; the card is the list page with no button.</summary>
        [Fact]
        public void BuildReply_Add_HasStepsChoiceAndListCard()
        {
            var target = AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "How do I add a vicariate?")!;

            var reply = AIHowTo.BuildReply(AIChatLimits.DiocesePortal, target, true, DeaneryCard(AddVicariateButton()), "en");

            Assert.NotNull(reply);
            Assert.StartsWith("Here are the steps for **New Vicariate**:", reply.Text, StringComparison.Ordinal);
            Assert.Contains("1. Open **Main Menu > Diocese > Deanery**.", reply.Text, StringComparison.Ordinal);
            Assert.Contains("2. Click **Add Vicariate**.", reply.Text, StringComparison.Ordinal);
            Assert.Contains("3. Fill in the required fields: **Vicariate Name**, **Started On**, **Established On**, **Mobile**, **Email**. The other fields are optional.", reply.Text, StringComparison.Ordinal);
            Assert.DoesNotContain("**Vicariate Id**", reply.Text, StringComparison.Ordinal);
            Assert.Contains("4. Click **Save**.", reply.Text, StringComparison.Ordinal);
            Assert.EndsWith("I can also fill the form here: choose **Fill The Form Here**.", reply.Text, StringComparison.Ordinal);
            var page = Assert.Single(reply.Navigation.Pages);
            Assert.Equal(("/deaneries", "Deanery"), (page.Route, page.Title));
            Assert.Empty(page.Links);
            var option = Assert.Single(Assert.IsType<AIChoiceSetResult>(reply.Choices).Options);
            Assert.StartsWith("Fill The Form Here", option.Label, StringComparison.Ordinal);
            Assert.Equal("AddVicariate", AIAccessNotice.FindFormAction(AIChatLimits.DiocesePortal, option.Label)?.Code);
        }

        /// <summary>The chip text really opens the form: for every action of the catalog that has a form, the choice (when one is made) is a message that names that action's form.</summary>
        [Fact]
        public void BuildReply_Choice_OpensTheFormOfEveryActionWithAForm()
        {
            foreach (string portal in new[] { AIChatLimits.DiocesePortal, AIChatLimits.ParishPortal })
            {
                foreach (var action in AIActionCatalog.ForPortal(portal).Where(item => item.HasForm()))
                {
                    var target = new AIHowToTarget { Action = action, Kind = AIHowToKind.Add, MatchedNouns = [] };
                    var card = new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = action.PageTitle, Path = ["Menu", action.PageTitle], Route = "/page", Links = [new AINavigationLinkResult { Label = $"Add {action.PageTitle}", Route = "/add-x" }] }] };

                    var reply = AIHowTo.BuildReply(portal, target, true, card, "en");

                    Assert.NotNull(reply);
                    if (reply.Choices is not null)
                    {
                        Assert.Equal(action.Code, AIAccessNotice.FindFormAction(portal, Assert.Single(reply.Choices.Options).Label)?.Code);
                    }
                }
            }
        }

        /// <summary>With the in-chat form not available there is no offer sentence and no choice; the steps are the same.</summary>
        [Fact]
        public void BuildReply_FormNotAvailable_HasNoChoice()
        {
            var target = AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "How do I add a vicariate?")!;

            var reply = AIHowTo.BuildReply(AIChatLimits.DiocesePortal, target, false, DeaneryCard(AddVicariateButton()), "en");

            Assert.NotNull(reply);
            Assert.Null(reply.Choices);
            Assert.DoesNotContain("Fill The Form Here", reply.Text, StringComparison.Ordinal);
            Assert.EndsWith("4. Click **Save**.", reply.Text, StringComparison.Ordinal);
        }

        /// <summary>A change answer tells the row menu steps, has no choice (the form of a change is not opened by a message) and still shows the list page.</summary>
        [Fact]
        public void BuildReply_Edit_HasTheRowMenuSteps()
        {
            var target = AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "How do I edit a vicariate?")!;

            var reply = AIHowTo.BuildReply(AIChatLimits.DiocesePortal, target, true, DeaneryCard(), "en");

            Assert.NotNull(reply);
            Assert.Contains("1. Open **Main Menu > Diocese > Deanery**.", reply.Text, StringComparison.Ordinal);
            Assert.Contains("3. Open the row menu of the record and choose **Edit**.", reply.Text, StringComparison.Ordinal);
            Assert.Contains("5. Click **Save**.", reply.Text, StringComparison.Ordinal);
            Assert.Null(reply.Choices);
            Assert.Equal("/deaneries", Assert.Single(reply.Navigation.Pages).Route);
        }

        /// <summary>A Spanish chat gets the Spanish steps and a chip that starts with the Spanish words and still opens the form.</summary>
        [Fact]
        public void BuildReply_Spanish_UsesSpanishText()
        {
            var target = AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "Como agrego un vicariato")!;
            var card = new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = "Decanato", Path = ["Diócesis", "Decanato"], Route = "/deaneries", Links = [new AINavigationLinkResult { Label = "Agregar Vicariato", Route = "/add-vicariate" }] }] };

            var reply = AIHowTo.BuildReply(AIChatLimits.DiocesePortal, target, true, card, "es");

            Assert.NotNull(reply);
            Assert.Contains("1. Abra **Menú Principal > Diócesis > Decanato**.", reply.Text, StringComparison.Ordinal);
            Assert.Contains("2. Haga clic en **Agregar Vicariato**.", reply.Text, StringComparison.Ordinal);
            Assert.Contains("Complete los campos obligatorios:", reply.Text, StringComparison.Ordinal);
            Assert.EndsWith("elija **Llenar El Formulario Aquí**.", reply.Text, StringComparison.Ordinal);
            var option = Assert.Single(Assert.IsType<AIChoiceSetResult>(reply.Choices).Options);
            Assert.StartsWith("Llenar El Formulario Aquí", option.Label, StringComparison.Ordinal);
            Assert.Equal("AddVicariate", AIAccessNotice.FindFormAction(AIChatLimits.DiocesePortal, option.Label)?.Code);
        }

        /// <summary>The answer cannot be written without a page, without a menu path or, for an add, without the button that adds this kind of record; the question then goes on to the model.</summary>
        [Fact]
        public void BuildReply_Unresolved_IsNull()
        {
            var add = AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "How do I add a vicariate?")!;

            Assert.Null(AIHowTo.BuildReply(AIChatLimits.DiocesePortal, add, true, null, "en"));
            Assert.Null(AIHowTo.BuildReply(AIChatLimits.DiocesePortal, add, true, new AINavigationCardResult(), "en"));
            Assert.Null(AIHowTo.BuildReply(AIChatLimits.DiocesePortal, add, true, DeaneryCard(), "en"));
            Assert.Null(AIHowTo.BuildReply(AIChatLimits.DiocesePortal, add, true, DeaneryCard(new AINavigationLinkResult { Label = "Add Parish", Route = "/add-parish" }, new AINavigationLinkResult { Label = "Add Priest", Route = "/add-priest" }), "en"));
        }

        /// <summary>When the page has one add button it is the button even if its label shares no word with the nouns.</summary>
        [Fact]
        public void BuildReply_OneButton_IsTheButton()
        {
            var add = AIHowTo.FindTarget(AIChatLimits.DiocesePortal, "How do I add a vicariate?")!;

            var reply = AIHowTo.BuildReply(AIChatLimits.DiocesePortal, add, false, DeaneryCard(new AINavigationLinkResult { Label = "Add New", Route = "/add-new" }), "en");

            Assert.NotNull(reply);
            Assert.Contains("2. Click **Add New**.", reply.Text, StringComparison.Ordinal);
        }
    }
}
