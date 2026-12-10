namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for <see cref="AIActionPayload"/>: the frozen payload and its hash, the card built from it, the title of the card and the body sent to the portal API. The card and the body are built from the same canonical
    /// values and the same catalog entry, so what the user approves is what is sent.
    /// </summary>
    public class AIActionPayloadTests
    {
        private static readonly DateOnly _today = new(2026, 12, 10);

        private static AIActionRequest Request(string portal, string code, params (string Name, string Value)[] fields)
        {
            var action = AIActionCatalog.Find(portal, code)!;
            var raw = fields.ToDictionary(item => item.Name, item => (string?)item.Value, StringComparer.Ordinal);
            var canonical = AIActionRouter.Canonicalize(action, raw, _today);
            Assert.Empty(canonical.Problems);
            return new AIActionRequest { Action = action, Fields = canonical.Values };
        }

        private static AIActionRequest DioceseAnnouncement(string title = "Christmas Masses", string content = "Join us.", string postTo = "All", string? dateTo = "2026-12-26")
        {
            var fields = new List<(string, string)> { ("title", title), ("postTo", postTo), ("dateFrom", "2026-12-12"), ("content", content) };
            if (dateTo is not null)
            {
                fields.Add(("dateTo", dateTo));
            }

            return Request(AIChatLimits.DiocesePortal, "CreateAnnouncement", [.. fields]);
        }

        private static Dictionary<string, string?> Values(AIActionRequest request)
        {
            return request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal);
        }

        /// <summary>The payload text holds the canonical values in the order of the catalog entry, and reads back to the same values.</summary>
        [Fact]
        public void PayloadJson_HoldsTheCanonicalValuesInCatalogOrderAndReadsBack()
        {
            var request = DioceseAnnouncement();

            string payload = AIActionPayload.BuildPayloadJson(request);

            Assert.Equal("{\"fields\":{\"title\":\"Christmas Masses\",\"postTo\":\"All\",\"dateFrom\":\"2026-12-12\",\"dateTo\":\"2026-12-26\",\"content\":\"Join us.\"}}", payload);
            Assert.Equal(Values(request), AIActionPayload.ReadPayloadValues(payload));
        }

        /// <summary>A payload that is not the stored shape (not JSON, no fields, fields that are not text, a field twice) reads as null and is never executed.</summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not json")]
        [InlineData("[]")]
        [InlineData("{\"values\":{}}")]
        [InlineData("{\"fields\":[]}")]
        [InlineData("{\"fields\":{\"title\":5}}")]
        [InlineData("{\"fields\":{\"title\":\"a\",\"title\":\"b\"}}")]
        public void ReadPayloadValues_WrongShape_IsNull(string? payload)
        {
            Assert.Null(AIActionPayload.ReadPayloadValues(payload));
        }

        /// <summary>The hash is the SHA-256 of the payload text; it matches the text it was taken from and no other, and a missing or short hash never matches.</summary>
        [Fact]
        public void Hash_MatchesOnlyTheSamePayload()
        {
            string payload = AIActionPayload.BuildPayloadJson(DioceseAnnouncement());
            byte[] hash = AIActionPayload.ComputeHash(payload);

            Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(payload)), hash);
            Assert.True(AIActionPayload.HashMatches(payload, hash));
            Assert.False(AIActionPayload.HashMatches(payload.Replace("Christmas", "Easter", StringComparison.Ordinal), hash));
            Assert.False(AIActionPayload.HashMatches(payload, AIActionPayload.ComputeHash("{}")));
            Assert.False(AIActionPayload.HashMatches(payload, hash[..16]));
            Assert.False(AIActionPayload.HashMatches(payload, null));
            Assert.False(AIActionPayload.HashMatches(null, hash));
        }

        /// <summary>The card rows are the final values with their Title Case labels in catalog order; an optional field with no value has no row.</summary>
        [Fact]
        public void CardRows_AreLabelAndFinalValueInCatalogOrder()
        {
            var rows = AIActionPayload.BuildCardRows(DioceseAnnouncement(dateTo: null).Action, Values(DioceseAnnouncement(dateTo: null)));

            Assert.Equal(["Announcement Title", "Post To", "Date From", "Announcement"], rows.Select(row => row.Label));
            Assert.Equal(["Christmas Masses", "All", "2026-12-12", "Join us."], rows.Select(row => row.Value));
        }

        /// <summary>The card title is the title of the action followed by the title value, clipped when it is long, and the title of the action alone when the field has no value.</summary>
        [Fact]
        public void CardTitle_FollowsTheActionTitleWithTheNamedValue()
        {
            var request = DioceseAnnouncement(title: new string('a', 200));

            string title = AIActionPayload.BuildCardTitle(request.Action, Values(request));

            Assert.StartsWith("New Announcement: aaaa", title, StringComparison.Ordinal);
            Assert.True(title.Length <= "New Announcement: ".Length + AIActionRequestLimits.CardTitleValueMaxChars);
            Assert.EndsWith(ConversionHelper.ClipEllipsis, title, StringComparison.Ordinal);
            Assert.Equal("New Announcement", AIActionPayload.BuildCardTitle(request.Action, new Dictionary<string, string?>()));
            Assert.Equal("New Announcement: Welcome", AIActionPayload.BuildCardTitle(request.Action, new Dictionary<string, string?> { ["title"] = "Welcome" }));
        }

        /// <summary>The Diocese announcement body has the property names of the portal DTO: the choice is a list of its number, dates stay yyyy-MM-dd and the text stays plain text.</summary>
        [Fact]
        public void Body_DioceseAnnouncement_IsTheDtoOfTheRealEndpoint()
        {
            var request = DioceseAnnouncement(postTo: "Parish", content: "Line one\nLine <b>two</b> & more");

            using var body = JsonDocument.Parse(AIActionPayload.BuildBody(request.Action, Values(request)));

            var root = body.RootElement;
            Assert.Equal(["title", "audienceIds", "dateFrom", "dateTo", "content"], root.EnumerateObject().Select(property => property.Name));
            Assert.Equal("Christmas Masses", root.GetProperty("title").GetString());
            Assert.Equal([-3], root.GetProperty("audienceIds").EnumerateArray().Select(item => item.GetInt32()));
            Assert.Equal("2026-12-12", root.GetProperty("dateFrom").GetString());
            Assert.Equal("2026-12-26", root.GetProperty("dateTo").GetString());
            Assert.Equal("Line one\nLine <b>two</b> & more", root.GetProperty("content").GetString());
        }

        /// <summary>An optional field with no value is left out of the body (the portal then takes its default).</summary>
        [Fact]
        public void Body_OptionalFieldWithoutValue_IsLeftOut()
        {
            var request = DioceseAnnouncement(dateTo: null);

            using var body = JsonDocument.Parse(AIActionPayload.BuildBody(request.Action, Values(request)));

            Assert.False(body.RootElement.TryGetProperty("dateTo", out _));
        }

        /// <summary>The Parish announcement text is sent as rich text: every line is one encoded paragraph, so markup and script typed in the text can never reach the portal as markup.</summary>
        [Fact]
        public void Body_ParishAnnouncement_SendsEncodedParagraphs()
        {
            var request = Request(AIChatLimits.ParishPortal, "CreateAnnouncement", ("title", "Bake sale"), ("postTo", "Family Head"), ("dateFrom", "2026-12-12"), ("content", "First & foremost\n<script>alert(1)</script>\n\nLast line"));

            using var body = JsonDocument.Parse(AIActionPayload.BuildBody(request.Action, Values(request)));

            Assert.Equal("<p>First &amp; foremost</p><p>&lt;script&gt;alert(1)&lt;/script&gt;</p><p>Last line</p>", body.RootElement.GetProperty("content").GetString());
            Assert.Equal([-4], body.RootElement.GetProperty("audienceIds").EnumerateArray().Select(item => item.GetInt32()));
            Assert.False(body.RootElement.TryGetProperty("dateTo", out _));
            Assert.Equal(body.RootElement.GetProperty("content").GetString(), ConversionHelper.ToSafeRichText(body.RootElement.GetProperty("content").GetString()));
        }

        /// <summary>The vicariate body carries its own property names and values as text, with no vicar and no code (the portal keeps its defaults).</summary>
        [Fact]
        public void Body_Vicariate_IsTheDtoOfTheRealEndpoint()
        {
            var request = Request(AIChatLimits.DiocesePortal, "AddVicariate", ("name", "North Deanery"), ("startedOn", "2001-02-03"), ("establishedOn", "2002-03-04"), ("mobile", "(555) 123-4567"), ("email", "north@example.org"));

            using var body = JsonDocument.Parse(AIActionPayload.BuildBody(request.Action, Values(request)));

            Assert.Equal(["name", "startedOn", "establishedOn", "mobile", "email"], body.RootElement.EnumerateObject().Select(property => property.Name));
            Assert.Equal("(555) 123-4567", body.RootElement.GetProperty("mobile").GetString());
        }

        /// <summary>A number field is sent as a JSON number, a flag as a JSON boolean, and a plain choice as its number (not in a list).</summary>
        [Fact]
        public void Body_NumberBoolAndChoice_HaveTheirJsonTypes()
        {
            var action = new AIActionDefinition
            {
                Code = "Sample",
                Portal = AIChatLimits.DiocesePortal,
                Title = "Sample",
                Description = "x",
                Route = "api/v1/Sample/SaveSample",
                FeatureId = 1,
                Fields =
                [
                    new AIActionField { Name = "seats", Label = "Seats", Type = AIActionFieldType.Number, Min = 1, Max = 9 },
                    new AIActionField { Name = "online", Label = "Online", Type = AIActionFieldType.Bool },
                    new AIActionField { Name = "kind", Label = "Kind", Type = AIActionFieldType.Choice, Options = [new AIActionOption { Label = "Big", Value = 7 }] }
                ]
            };

            using var body = JsonDocument.Parse(AIActionPayload.BuildBody(action, new Dictionary<string, string?> { ["seats"] = "5", ["online"] = "true", ["kind"] = "Big" }));

            Assert.Equal(5, body.RootElement.GetProperty("seats").GetInt32());
            Assert.True(body.RootElement.GetProperty("online").GetBoolean());
            Assert.Equal(7, body.RootElement.GetProperty("kind").GetInt32());
        }

        /// <summary>The card shows the status, the portal's message unchanged for a decided card, and the standard text for a rejected or expired one; times carry the UTC marker.</summary>
        [Theory]
        [InlineData(AIActionLimits.StatusPending, null, null)]
        [InlineData(AIActionLimits.StatusExecuting, null, null)]
        [InlineData(AIActionLimits.StatusExecuted, "Saved successfully.", "Saved successfully.")]
        [InlineData(AIActionLimits.StatusFailed, "A title already exists.", "A title already exists.")]
        [InlineData(AIActionLimits.StatusRejected, null, AIActionMessages.Rejected)]
        [InlineData(AIActionLimits.StatusExpired, null, AIActionMessages.Expired)]
        public void BuildCard_ShowsTheStatusAndTheMessage(int status, string? stored, string? expected)
        {
            var request = DioceseAnnouncement();
            string payload = AIActionPayload.BuildPayloadJson(request);
            var row = new AIPendingActionResult
            {
                Id = 9,
                ConversationId = 4,
                MessageId = 21,
                PortalCode = AIChatLimits.DiocesePortal,
                ActionCode = "CreateAnnouncement",
                Title = "New Announcement: Christmas Masses",
                PayloadJson = payload,
                PayloadHash = AIActionPayload.ComputeHash(payload),
                Status = status,
                ExpiresAt = new DateTime(2026, 12, 10, 8, 0, 0),
                CreatedAt = new DateTime(2026, 12, 10, 7, 45, 0),
                HttpStatus = status == AIActionLimits.StatusExecuted ? 201 : null,
                ResultMessage = stored,
                ResultRef = status == AIActionLimits.StatusExecuted ? "42" : null
            };

            var card = AIActionPayload.BuildCard(row);

            Assert.Equal(9, card.Id);
            Assert.Equal(21, card.MessageId);
            Assert.Equal("New Announcement: Christmas Masses", card.Title);
            Assert.Equal(["Announcement Title", "Post To", "Date From", "Date To", "Announcement"], card.Rows.Select(item => item.Label));
            Assert.Equal(status, card.Status);
            Assert.Equal(expected, card.ResultMessage);
            Assert.Equal(DateTimeKind.Utc, card.ExpiresAt.Kind);
            Assert.Equal(DateTimeKind.Utc, card.CreatedAt.Kind);
            Assert.Equal(row.ResultRef, card.ResultRef);
        }

        /// <summary>A stored row whose action is no longer in the catalog, or whose payload cannot be read, still gives a card with no rows (it can never be approved: the service refuses it).</summary>
        [Fact]
        public void BuildCard_UnknownActionOrBrokenPayload_HasNoRows()
        {
            var unknown = AIActionPayload.BuildCard(new AIPendingActionResult { PortalCode = AIChatLimits.ParishPortal, ActionCode = "Gone", PayloadJson = "{\"fields\":{}}" });
            var broken = AIActionPayload.BuildCard(new AIPendingActionResult { PortalCode = AIChatLimits.DiocesePortal, ActionCode = "CreateAnnouncement", PayloadJson = "oops" });

            Assert.Empty(unknown.Rows);
            Assert.Empty(broken.Rows);
        }

        /// <summary>The status of the portal's answer is mapped so a 2xx is Success, 401 and 403 are Forbidden (never 401, which would sign the user out), 409 is Conflict, 408 a timeout, other 4xx Unprocessable and no answer or 5xx Service Unavailable.</summary>
        [Theory]
        [InlineData(true, 200, 200)]
        [InlineData(true, 201, 200)]
        [InlineData(true, 400, 422)]
        [InlineData(true, 401, 403)]
        [InlineData(true, 403, 403)]
        [InlineData(true, 404, 422)]
        [InlineData(true, 408, 408)]
        [InlineData(true, 409, 409)]
        [InlineData(true, 422, 422)]
        [InlineData(true, 429, 422)]
        [InlineData(true, 500, 503)]
        [InlineData(true, 502, 503)]
        [InlineData(true, 302, 503)]
        [InlineData(false, 0, 503)]
        [InlineData(false, 200, 503)]
        public void MapStatusCode_MapsThePortalsAnswer(bool answered, int httpStatus, int expected)
        {
            Assert.Equal(expected, AIActionPayload.MapStatusCode(answered, httpStatus));
        }
    }
}
