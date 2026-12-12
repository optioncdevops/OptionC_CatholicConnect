namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIChat
{
    /// <summary>
    /// Tests for <see cref="AIChatExtras"/>: the cards of an answer are written as one JSON object and read back onto an assistant message (so a refresh shows them again); no card gives no text, and a text that cannot be read
    /// leaves the message without cards instead of failing the conversation.
    /// </summary>
    public class AIChatExtrasTests
    {
        private static AIChatMessageResult Assistant(string? extras)
        {
            return new AIChatMessageResult { Role = AIChatLimits.AssistantRole, ExtrasJson = extras };
        }

        /// <summary>No card gives no text, so a plain answer stores nothing.</summary>
        [Fact]
        public void Serialize_NoCard_GivesNull()
        {
            Assert.Null(AIChatExtras.Serialize([], null, null));
        }

        /// <summary>The visuals, the navigation card and the form survive a round trip.</summary>
        [Fact]
        public void SerializeThenApply_RestoresTheCards()
        {
            var visuals = new List<AIVisualCardResult> { new() { Title = "Diocese Overview", Kpis = [new AIVisualKpiResult { Label = "Parishes", Value = 40 }] } };
            var navigationCard = new AINavigationCardResult { Pages = [new AINavigationPageResult { Title = "Dashboard", Route = "/", Path = ["Dashboard"] }] };
            var form = new AIActionFormResult { Code = "CreateAnnouncement", Title = "New Announcement", PageTitle = "Announcements" };

            var message = Assistant(AIChatExtras.Serialize(visuals, navigationCard, form));
            AIChatExtras.Apply(message);

            Assert.Equal(("Parishes", 40), (message.Visuals[0].Kpis[0].Label, message.Visuals[0].Kpis[0].Value));
            Assert.Equal("/", message.Navigation?.Pages[0].Route);
            Assert.Equal("CreateAnnouncement", message.Form?.Code);
        }

        /// <summary>The follow-ups alone are stored (a text, not null) and read back in order; the camelCase name is followUps.</summary>
        [Fact]
        public void SerializeThenApply_RestoresTheFollowUps()
        {
            string? json = AIChatExtras.Serialize([], null, null, ["Show the upcoming events", "Show the recent announcements"]);

            Assert.NotNull(json);
            Assert.Contains("\"followUps\"", json, StringComparison.Ordinal);
            var message = Assistant(json);
            AIChatExtras.Apply(message);
            Assert.Equal(["Show the upcoming events", "Show the recent announcements"], message.FollowUps);
        }

        /// <summary>An empty follow-up list stores nothing, and a row written before follow-ups existed reads as an empty list.</summary>
        [Fact]
        public void FollowUps_EmptyOrOldRow_ReadAsEmpty()
        {
            Assert.Null(AIChatExtras.Serialize([], null, null, []));
            var old = Assistant("{\"visuals\":[{\"title\":\"Diocese Overview\"}]}");
            AIChatExtras.Apply(old);
            Assert.Empty(old.FollowUps);
            Assert.Single(old.Visuals);
        }

        /// <summary>The source and the observations of a card survive a round trip, and a card stored without them reads with no source and no observations.</summary>
        [Fact]
        public void SerializeThenApply_RestoresSourceAndObservations()
        {
            var visuals = new List<AIVisualCardResult> { new() { Title = "Diocese Overview", Source = "Diocese Dashboard", Observations = ["Parishes is the largest figure."] } };

            var message = Assistant(AIChatExtras.Serialize(visuals, null, null));
            AIChatExtras.Apply(message);
            var old = Assistant("{\"visuals\":[{\"title\":\"Old\"}]}");
            AIChatExtras.Apply(old);

            Assert.Equal("Diocese Dashboard", message.Visuals[0].Source);
            Assert.Equal(["Parishes is the largest figure."], message.Visuals[0].Observations);
            Assert.Null(old.Visuals[0].Source);
            Assert.Empty(old.Visuals[0].Observations);
        }

        /// <summary>A text that is not the stored shape, or a user message, leaves no card.</summary>
        [Fact]
        public void Apply_UnreadableOrUserMessage_LeavesNoCard()
        {
            var broken = Assistant("[1, 2");
            AIChatExtras.Apply(broken);
            Assert.Empty(broken.Visuals);
            Assert.Null(broken.Form);

            var user = new AIChatMessageResult { Role = AIChatLimits.UserRole, ExtrasJson = "{\"form\":{\"code\":\"x\"}}" };
            AIChatExtras.Apply(user);
            Assert.Null(user.Form);
        }
    }
}
