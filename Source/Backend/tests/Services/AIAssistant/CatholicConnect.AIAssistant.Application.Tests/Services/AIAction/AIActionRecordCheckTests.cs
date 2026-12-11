namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the check made at approval for a change that sends a whole record back: the record is read again and its fingerprint must equal the one frozen when the card was made, so a stale card can never overwrite,
    /// revert, reactivate or drop what somebody else did in between.
    /// </summary>
    public class AIActionRecordCheckTests
    {
        private static readonly DateOnly _today = new(2026, 12, 10);
        private readonly FakePortalApiClient _portal = new();

        private const string SaintPaul = """{"id":7,"name":"Saint Paul","vicarId":31,"startedOn":"2015-03-01T00:00:00","establishedOn":"2016-04-02T00:00:00","mobile":"(555) 123-4567","landline":"(555) 765-4321","email":"paul@example.org","notes":"Meets monthly."}""";

        private const string SaintPaulMoved = """{"id":7,"name":"Saint Paul","vicarId":32,"startedOn":"2015-03-01T00:00:00","establishedOn":"2016-04-02T00:00:00","mobile":"(555) 123-4567","landline":"(555) 765-4321","email":"paul@example.org","notes":"Meets monthly."}""";

        private static AIPortalApiResponse Ok(string data)
        {
            return new AIPortalApiResponse { Answered = true, HttpStatus = 200, Data = data };
        }

        private async Task<IReadOnlyDictionary<string, string?>> ComposeEditAsync()
        {
            _portal.Reader = request => request.Route.EndsWith("GetVicariates", StringComparison.Ordinal) ? Ok("""{"items":[{"id":7,"name":"Saint Paul"}],"totalCount":1}""") : Ok(SaintPaul);
            var resolver = new AIActionResolver(_portal, ChatTestData.DioceseUser(), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), new CapturingLogger<AIActionResolver>());
            var parsed = AIActionRouter.Parse("{\"action\":\"UpdateVicariate\",\"fields\":{\"find\":\"Saint Paul\",\"email\":\"new@example.org\"}}", AIActionCatalog.ForPortal(AIChatLimits.DiocesePortal), _today);
            var result = await resolver.ResolveAsync(parsed.Request!, "diocese");
            Assert.NotNull(result.Request);
            return result.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal);
        }

        /// <summary>The composed edit freezes the fingerprint of the record, and it is hidden from the card and never sent to the portal.</summary>
        [Fact]
        public async Task Edit_FreezesTheFingerprint_AndKeepsItOutOfTheBody()
        {
            var values = await ComposeEditAsync();
            var action = AIActionCatalog.Find("diocese", "UpdateVicariate")!;

            Assert.Equal(64, values[AIActionPayload.HeldField]!.Length);
            Assert.DoesNotContain("held", AIActionPayload.BuildBody(action, values), StringComparison.Ordinal);
            Assert.DoesNotContain(AIActionPayload.BuildCardRows(action, values), row => row.Label == "Held");
        }

        /// <summary>The record as it was when the card was made is unchanged.</summary>
        [Fact]
        public async Task Unchanged_RecordIsTheSame_ReturnsTrue()
        {
            var values = await ComposeEditAsync();
            var action = AIActionCatalog.Find("diocese", "UpdateVicariate")!;

            Assert.True(await AIActionRecordCheck.IsUnchangedAsync(_portal, action, values, "diocese"));
        }

        /// <summary>Another person changed a value of the record after the card was made (the vicar): the check says changed, so nothing is sent.</summary>
        [Fact]
        public async Task Changed_AnotherPersonEditedTheRecord_ReturnsFalse()
        {
            var values = await ComposeEditAsync();
            var action = AIActionCatalog.Find("diocese", "UpdateVicariate")!;
            _portal.Reader = _ => Ok(SaintPaulMoved);

            Assert.False(await AIActionRecordCheck.IsUnchangedAsync(_portal, action, values, "diocese"));
        }

        /// <summary>A record that cannot be read again (no answer, an error status) is "changed": fail closed.</summary>
        [Fact]
        public async Task Changed_ReadFails_ReturnsFalse()
        {
            var values = await ComposeEditAsync();
            var action = AIActionCatalog.Find("diocese", "UpdateVicariate")!;
            _portal.Reader = _ => new AIPortalApiResponse();

            Assert.False(await AIActionRecordCheck.IsUnchangedAsync(_portal, action, values, "diocese"));
            _portal.Reader = _ => new AIPortalApiResponse { Answered = true, HttpStatus = 500 };
            Assert.False(await AIActionRecordCheck.IsUnchangedAsync(_portal, action, values, "diocese"));
        }

        /// <summary>A frozen payload with no fingerprint or no id for an action that composes a record is "changed" (a tampered or old card is never sent).</summary>
        [Fact]
        public async Task Changed_MissingFingerprintOrId_ReturnsFalse()
        {
            var values = await ComposeEditAsync();
            var action = AIActionCatalog.Find("diocese", "UpdateVicariate")!;
            var withoutHeld = values.Where(item => item.Key != AIActionPayload.HeldField).ToDictionary(item => item.Key, item => item.Value);
            var withoutId = values.Where(item => item.Key != AIActionEdit.IdField).ToDictionary(item => item.Key, item => item.Value);

            Assert.False(await AIActionRecordCheck.IsUnchangedAsync(_portal, action, withoutHeld, "diocese"));
            Assert.False(await AIActionRecordCheck.IsUnchangedAsync(_portal, action, withoutId, "diocese"));
        }

        /// <summary>A create composes nothing from a record, so there is nothing to compare: it is never blocked and no read is made.</summary>
        [Fact]
        public async Task Create_NothingComposed_ReturnsTrueWithoutRead()
        {
            var action = AIActionCatalog.Find("parish", "CreateAnnouncement")!;

            Assert.True(await AIActionRecordCheck.IsUnchangedAsync(_portal, action, new Dictionary<string, string?>(), "parish"));
            Assert.Empty(_portal.Reads);
        }

        /// <summary>The add-members action of a ministry records the fingerprint of the record and its members: a member added by somebody else after the card makes the check fail.</summary>
        [Fact]
        public void FingerprintRecord_ChangesWhenAMemberOrAValueChanges()
        {
            var record = new AIPortalMinistry { Id = 5, Name = "Liturgy", EstablishedOn = new DateTime(2020, 1, 15), IsActive = true, Members = [new AIPortalMinistryMember { Id = 1, UserId = 9, ManagementRoleId = 2, DateFrom = new DateTime(2020, 1, 15), Status = 1 }] };
            string first = AIActionPayload.FingerprintRecord(record);
            record.Members.Add(new AIPortalMinistryMember { Id = 2, UserId = 10, ManagementRoleId = 2, DateFrom = new DateTime(2021, 1, 1), Status = 1 });
            string withMember = AIActionPayload.FingerprintRecord(record);
            record.IsActive = false;
            string deactivated = AIActionPayload.FingerprintRecord(record);

            Assert.Equal(first, AIActionPayload.FingerprintRecord(new AIPortalMinistry { Id = 5, Name = "Liturgy", EstablishedOn = new DateTime(2020, 1, 15), IsActive = true, Members = [new AIPortalMinistryMember { Id = 1, UserId = 9, ManagementRoleId = 2, DateFrom = new DateTime(2020, 1, 15), Status = 1 }] }));
            Assert.NotEqual(first, withMember);
            Assert.NotEqual(withMember, deactivated);
        }
    }
}
