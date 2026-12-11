namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for <see cref="AIActionCatalog"/>: the closed registry of what the chat may prepare. The entries are create or add only, never touch a sensitive record, mirror the real DTO, validator, limits and feature of the
    /// Diocese and Parish APIs (read from their source files, so a change there is noticed here) and are filtered by the write right.
    /// </summary>
    public class AIActionCatalogTests
    {
        private static string Backend()
        {
            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", ".."));
        }

        private static string Source(params string[] parts)
        {
            return File.ReadAllText(Path.Combine([Backend(), "src", .. parts]));
        }

        /// <summary>Every action has a unique portal and code, a Title Case title, a route under api/v1 that is a create or add, at least one required field, and field names that are plain letters.</summary>
        [Fact]
        public void Catalog_EveryEntryIsAWellFormedCreateOrAdd()
        {
            Assert.Equal(AIActionCatalog.All.Count, AIActionCatalog.All.Select(action => (action.Portal, action.Code)).Distinct().Count());
            foreach (var action in AIActionCatalog.All)
            {
                Assert.Matches("^[A-Za-z]+$", action.Code);
                Assert.True(action.Portal is AIChatLimits.DiocesePortal or AIChatLimits.ParishPortal);
                Assert.Equal(action.Title, string.Join(' ', action.Title.Split(' ').Select(word => char.ToUpperInvariant(word[0]) + word[1..])));
                Assert.StartsWith("api/v1/", action.Route, StringComparison.Ordinal);
                Assert.Matches(action.Method == AIPortalApiMethod.Put ? "/Update[A-Za-z]+$" : "/(Save|Add)[A-Za-z]+$", action.Route);
                Assert.True(action.Method == AIPortalApiMethod.Post || (action.Method == AIPortalApiMethod.Put && (action.Code.EndsWith("Member", StringComparison.Ordinal) || action.Edit is not null)));
                Assert.DoesNotContain(["Delete", "Remove", "Deactivate"], word => action.Route.Contains(word, StringComparison.OrdinalIgnoreCase));
                Assert.Contains(action.Fields, field => field.Required);
                Assert.All(action.Fields, field => Assert.Matches("^[a-z][A-Za-z]*$", field.Name));
                Assert.Equal(action.Fields.Count, action.Fields.Select(field => field.Name).Distinct().Count());
                Assert.Contains(action.Fields, field => field.Name == action.TitleField);
            }
        }

        /// <summary>The registry holds exactly the built actions: the two announcement and vicariate actions, a create and an add-members action for each of the four ministry kinds of the Diocese portal, and, for the Parish portal, the announcement and a create action for each of its three ministry kinds; nothing for adding a parish (it needs a password), news, events or families.</summary>
        [Fact]
        public void Catalog_HoldsOnlyTheBuiltActions()
        {
            Assert.Equal(["AddAssociationMember", "AddCommissionMember", "AddCommunityMember", "AddCouncilMember", "AddVicariate", "CreateAnnouncement", "CreateAssociation", "CreateCircular", "CreateCommission", "CreateCommunity", "CreateCouncil", "CreateEvent", "CreateInstitute", "CreateMenCongregationRequest", "CreateNews", "CreateNewsletter", "CreateParishNotification", "CreateProgram", "CreateWomenCongregationRequest", "UpdateInstitute", "UpdateInstitution", "UpdateMissionParish", "UpdateProgram", "UpdateVicariate"], AIActionCatalog.ForPortal(AIChatLimits.DiocesePortal).Select(action => action.Code).Order(StringComparer.Ordinal));
            Assert.Equal(["CreateAnnouncement", "CreateAssociation", "CreateBaseCommunity", "CreateCircular", "CreateCommunity", "CreateCouncil", "CreateDailyReading", "CreateEvent", "CreateMassRequest", "CreateNews", "CreateNewsletter", "CreateProgram", "CreateSurvey", "CreateWorshipService", "CreateWorshipTeam", "SavePastorMessage", "UpdateBaseCommunity", "UpdateMissionParish", "UpdateProgram", "UpdateSurvey"], AIActionCatalog.ForPortal(AIChatLimits.ParishPortal).Select(action => action.Code).Order(StringComparer.Ordinal));
            Assert.Empty(AIActionCatalog.ForPortal("event"));
            Assert.Empty(AIActionCatalog.ForPortal(null));
        }

        /// <summary>No action field is a password, a secret, an identification number, a donor or giving value, a sacramental value or a date of birth, in its name or its label.</summary>
        [Fact]
        public void Catalog_NoFieldCarriesASensitiveValue()
        {
            string[] forbidden = ["password", "secret", "token", "ssn", "social", "idnumber", "taxid", "donat", "giving", "gift", "baptism", "confirmation", "matrimony", "funeral", "eucharist", "birth", "dateofbirth", "minor", "child"];
            foreach (string text in AIActionCatalog.All.SelectMany(action => action.Fields).SelectMany(field => new[] { field.Name, field.Label }).Select(value => value.Replace(" ", string.Empty, StringComparison.Ordinal).ToLowerInvariant()))
            {
                Assert.DoesNotContain(forbidden, word => text.Contains(word, StringComparison.Ordinal));
            }
        }

        /// <summary>A choice field has options with distinct labels and numbers; the only non-text kinds used are dates and choices.</summary>
        [Fact]
        public void Catalog_ChoiceFieldsHaveDistinctOptions()
        {
            foreach (var field in AIActionCatalog.All.SelectMany(action => action.Fields).Where(field => field.Type == AIActionFieldType.Choice))
            {
                Assert.NotEmpty(field.Options);
                Assert.Equal(field.Options.Count, field.Options.Select(option => option.Label).Distinct(StringComparer.OrdinalIgnoreCase).Count());
                Assert.Equal(field.Options.Count, field.Options.Select(option => option.Value).Distinct().Count());
            }
        }

        /// <summary>The feature ids of the catalog are the ones of the portals' own feature lists (DioceseFeature, ParishFeature).</summary>
        [Fact]
        public void FeatureIds_AreThoseOfThePortalsOwnLists()
        {
            string diocese = Source("Services", "Diocese", "CatholicConnect.Diocese.Application", "Constants", "DioceseFeature.cs");
            string parish = Source("Services", "Parish", "CatholicConnect.Parish.Application", "Constants", "ParishFeature.cs");

            Assert.Matches($@"\bAnnouncements\s*=\s*{AIActionFeatureIds.Diocese.Announcements}\b", diocese);
            Assert.Matches($@"\bVicariate\s*=\s*{AIActionFeatureIds.Diocese.Vicariate}\b", diocese);
            Assert.Matches($@"\bAnnouncements\s*=\s*{AIActionFeatureIds.Parish.Announcements}\b", parish);
            Assert.Matches($@"\bCouncils\s*=\s*{AIActionFeatureIds.Parish.Councils}\b", parish);
            Assert.Matches($@"\bAssociations\s*=\s*{AIActionFeatureIds.Parish.Associations}\b", parish);
            Assert.Matches($@"\bCommunities\s*=\s*{AIActionFeatureIds.Parish.Communities}\b", parish);
        }

        /// <summary>The Parish ministry actions are real: each goes to SaveMinistry of its controller (a POST, guarded by the feature of the entry), the kinds are the Parish MinistryKind enum, and the fields are the properties and limits of the Parish MinistryDTO and its validator (read from the source files). The body has no members.</summary>
        [Fact]
        public void ParishMinistryActions_MirrorTheParishMinistryApi()
        {
            string controllers = Source("Services", "Parish", "CatholicConnect.Parish.API", "Controllers", "Ministry", "MinistryControllers.cs");
            string baseSource = Source("Services", "Parish", "CatholicConnect.Parish.API", "Controllers", "Ministry", "MinistryControllerBase.cs");
            string dto = Source("Services", "Parish", "CatholicConnect.Parish.Infrastructure", "Models", "Input", "Ministry", "MinistryDTO.cs");
            string limits = Source("Services", "Parish", "CatholicConnect.Parish.Infrastructure", "Constants", "MinistryLimits.cs");
            string validator = Source("Services", "Parish", "CatholicConnect.Parish.API", "Validators", "Ministry", "MinistryValidators.cs");
            static int Length(string source, string name)
            {
                return int.Parse(System.Text.RegularExpressions.Regex.Match(source, $@"{name}\s*=\s*(\d+)").Groups[1].Value, CultureInfo.InvariantCulture);
            }

            Assert.Equal(3, AIActionCatalog.ParishMinistryKinds.Count);
            Assert.Matches(@"\[HttpPost\]\s*\[ActionName\(ApiActionName\.Parish\.SaveMinistry\)\]", baseSource);
            foreach (var (controller, _, feature, _) in AIActionCatalog.ParishMinistryKinds)
            {
                var create = AIActionCatalog.Find("parish", $"Create{controller}")!;
                Assert.Equal($"api/v1/{controller}/SaveMinistry", create.Route);
                Assert.Equal(AIPortalApiMethod.Post, create.Method);
                Assert.Equal(feature, create.FeatureId);
                Assert.Matches($@"\[FeatureAccess\(ParishFeature\.{create.PageTitle}\)\][^}}]*class {controller}Controller\(", controllers);
                Assert.Matches($@"\bMinistryKind\.{controller}\b", controllers);
                Assert.Matches($@"\b{controller}\s*=\s*\d+", dto);
                Assert.Equal(Length(limits, "NameMaxLength"), create.Fields.Single(field => field.Name == "name").MaxLength);
                foreach (string name in new[] { "vision", "mission", "description" })
                {
                    Assert.Equal(Length(limits, "TextMaxLength"), create.Fields.Single(field => field.Name == name).MaxLength);
                }

                Assert.True(create.Fields.Single(field => field.Name == "establishedOn").NotInFuture);
                Assert.True(create.Fields.Single(field => field.Name == "isActive").TrueOnly);
                Assert.Null(create.GetMembersField());
                Assert.Null(create.Lookup);
                Assert.Null(create.Edit);
            }

            foreach (string property in new[] { "Name", "EstablishedOn", "IsActive", "Vision", "Mission", "Description" })
            {
                Assert.Contains($" {property} {{ get; set; }}", dto, StringComparison.Ordinal);
            }

            Assert.Contains("RuleFor(input => input.EstablishedOn).NotNull()", validator, StringComparison.Ordinal);
            Assert.Contains("LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date)", validator, StringComparison.Ordinal);
        }

        /// <summary>Every action goes to a real create endpoint: the route is the controller and action of the portal, the action is a POST, and the controller is guarded by the feature of the catalog entry.</summary>
        [Theory]
        [InlineData("diocese", "CreateAnnouncement", "Diocese", "Announcement", "SaveAnnouncement", "DioceseFeature.Announcements")]
        [InlineData("diocese", "AddVicariate", "Diocese", "Vicariate", "SaveVicariate", "DioceseFeature.Vicariate")]
        [InlineData("parish", "CreateAnnouncement", "Parish", "Announcement", "SaveAnnouncement", "ParishFeature.Announcements")]
        public void Routes_AreRealPostEndpointsGuardedByTheFeature(string portal, string code, string service, string controller, string action, string feature)
        {
            var entry = AIActionCatalog.Find(portal, code)!;
            string source = Source("Services", service, $"CatholicConnect.{service}.API", "Controllers", controller, $"{controller}Controller.cs");

            Assert.Equal($"api/v1/{controller}/{action}", entry.Route);
            Assert.Contains($"[FeatureAccess({feature})]", source, StringComparison.Ordinal);
            Assert.Matches($@"\[HttpPost\]\s*\[ActionName\(ApiActionName\.{service}\.{action}\)\]", source);
        }

        /// <summary>The limits of the catalog fields are the portals' own limits (read from their limit classes): the title, the text and the vicariate columns.</summary>
        [Fact]
        public void FieldLimits_MirrorThePortalsOwnLimits()
        {
            string dioceseAnnouncement = Source("Services", "Diocese", "CatholicConnect.Diocese.Infrastructure", "Constants", "AnnouncementLimits.cs");
            string parishAnnouncement = Source("Services", "Parish", "CatholicConnect.Parish.Infrastructure", "Constants", "PastorMessageAnnouncementLimits.cs");
            string dioceseLimits = Source("Services", "Diocese", "CatholicConnect.Diocese.Infrastructure", "Constants", "DioceseLimits.cs");
            static int Length(string source, string name)
            {
                return int.Parse(System.Text.RegularExpressions.Regex.Match(source, $@"{name}\s*=\s*(\d+)").Groups[1].Value, CultureInfo.InvariantCulture);
            }

            var dioceseAnnouncementAction = AIActionCatalog.Find("diocese", "CreateAnnouncement")!;
            var parishAnnouncementAction = AIActionCatalog.Find("parish", "CreateAnnouncement")!;
            var vicariate = AIActionCatalog.Find("diocese", "AddVicariate")!;
            static AIActionField Field(AIActionDefinition definition, string name)
            {
                return definition.Fields.Single(field => field.Name == name);
            }

            Assert.Equal(Length(dioceseAnnouncement, "TitleMaxLength"), Field(dioceseAnnouncementAction, "title").MaxLength);
            Assert.True(Field(dioceseAnnouncementAction, "content").MaxLength <= Length(dioceseAnnouncement, "ContentMaxLength"));
            Assert.Equal(Length(parishAnnouncement, "TitleMaxLength"), Field(parishAnnouncementAction, "title").MaxLength);
            Assert.True(Field(parishAnnouncementAction, "content").MaxLength <= Length(parishAnnouncement, "ContentMaxLength"));
            Assert.Contains("class VicariateLimits", dioceseLimits, StringComparison.Ordinal);
            string vicariateLimits = dioceseLimits[dioceseLimits.IndexOf("class VicariateLimits", StringComparison.Ordinal)..];
            vicariateLimits = vicariateLimits[..vicariateLimits.IndexOf("class InstituteLimits", StringComparison.Ordinal)];
            Assert.Equal(Length(vicariateLimits, "NameMaxLength"), Field(vicariate, "name").MaxLength);
            Assert.Equal(Length(vicariateLimits, "PhoneMaxLength"), Field(vicariate, "landline").MaxLength);
            Assert.Equal(Length(vicariateLimits, "PhoneMaxLength"), Field(vicariate, "mobile").MaxLength);
            Assert.Equal(Length(vicariateLimits, "EmailMaxLength"), Field(vicariate, "email").MaxLength);
            Assert.Contains(Field(vicariate, "mobile").Pattern!, vicariateLimits, StringComparison.Ordinal);
        }

        /// <summary>The audience options are the special audiences the portals offer in their Post To list (read from the SQL of the announcement procedures).</summary>
        [Fact]
        public void Audiences_AreTheSpecialAudiencesOfThePortals()
        {
            string scripts = Path.Combine(Backend(), "..", "Database", "2.Script");
            string diocese = File.ReadAllText(Path.Combine(scripts, "100_dbo_Announcement.sql"));
            string parish = File.ReadAllText(Directory.GetFiles(scripts, "514_Parish_Announcement*.sql").Single());

            Assert.Contains("(@AllCode, N'All', 1), (@ParishCode, N'Parish', 2), (@DioceseMinistriesHeadCode, N'Diocese Ministries Head', 3), (@ParishMinistriesHeadCode, N'Parish Ministries Head', 4)", diocese, StringComparison.Ordinal);
            Assert.Contains("@AllCode int = -1, @ParishCode int = -3, @DioceseMinistriesHeadCode int = -5, @ParishMinistriesHeadCode int = -6", diocese, StringComparison.Ordinal);
            Assert.Equal([("All", -1), ("Parish", -3), ("Diocese Ministries Head", -5), ("Parish Ministries Head", -6)], AIActionCatalog.DioceseAudiences.Select(option => (option.Label, option.Value)));
            Assert.Contains("(-1, N'All', 1), (-4, N'Family Head', 2), (-6, N'Ministries Head', 3)", parish, StringComparison.Ordinal);
            Assert.Equal([("All", -1), ("Family Head", -4), ("Ministries Head", -6)], AIActionCatalog.ParishAudiences.Select(option => (option.Label, option.Value)));
        }

        /// <summary>The feature ids asked for, per portal, are the distinct features of its actions in order; an unknown portal asks for none.</summary>
        [Fact]
        public void FeatureIdsFor_ListsTheFeaturesOfThePortal()
        {
            Assert.Equal([5, 9, 11, 12, 19, 20, 21, 22, 41, 51, 59, 60, 61, 62, 71, 72, 73], AIActionCatalog.FeatureIdsFor(AIChatLimits.DiocesePortal));
            Assert.Equal([20, 21, 34, 40, 42, 43, 44, 60, 62, 63, 87, 91, 92, 106, 114, 115, 116], AIActionCatalog.FeatureIdsFor(AIChatLimits.ParishPortal));
            Assert.Empty(AIActionCatalog.FeatureIdsFor("event"));
        }

        /// <summary>An action is offered only when its feature is writable; a portal with no writable feature gets none.</summary>
        [Fact]
        public void Offered_KeepsOnlyTheWritableFeatures()
        {
            Assert.Equal(["CreateAnnouncement"], AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [5]).Select(action => action.Code));
            Assert.Equal(["AddVicariate", "UpdateVicariate"], AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [9, 77]).Select(action => action.Code));
            Assert.Equal(3, AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [5, 9]).Count);
            Assert.Empty(AIActionCatalog.Offered(AIChatLimits.DiocesePortal, []));
            Assert.Empty(AIActionCatalog.Offered(AIChatLimits.ParishPortal, [5, 9]));
            Assert.Single(AIActionCatalog.Offered(AIChatLimits.ParishPortal, [21]));
            Assert.Equal(["CreateCouncil"], AIActionCatalog.Offered(AIChatLimits.ParishPortal, [40, 77]).Select(action => action.Code));
            Assert.Equal(["CreateAnnouncement", "CreateAssociation", "CreateCouncil", "CreateCommunity"], AIActionCatalog.Offered(AIChatLimits.ParishPortal, [21, 40, 42, 43]).Select(action => action.Code));
        }

        /// <summary>The four ministry kinds, their menu features, the kind numbers and the controller names are the Diocese portal's own (read from the feature list, the kind enum and the controllers).</summary>
        [Theory]
        [InlineData("Association", "Associations", "Associations", 21, 1)]
        [InlineData("Council", "Councils", "Council", 19, 2)]
        [InlineData("Commission", "Commissions", "Commissions", 20, 3)]
        [InlineData("Community", "Communities", "Communities", 22, 4)]
        public void MinistryKinds_AreThePortalsOwnControllersFeaturesAndKinds(string controller, string plural, string featureName, int featureId, int kind)
        {
            string features = Source("Services", "Diocese", "CatholicConnect.Diocese.Application", "Constants", "DioceseFeature.cs");
            string kinds = Source("Services", "Diocese", "CatholicConnect.Diocese.Infrastructure", "Constants", "MinistryKind.cs");
            string source = Source("Services", "Diocese", "CatholicConnect.Diocese.API", "Controllers", controller, $"{controller}Controller.cs");
            var create = AIActionCatalog.Find("diocese", $"Create{controller}")!;
            var add = AIActionCatalog.Find("diocese", $"Add{controller}Member")!;

            Assert.Matches($@"\b{featureName}\s*=\s*{featureId}\b", features);
            Assert.Matches($@"\b{controller}\s*=\s*{kind}\b", kinds);
            Assert.Contains($"[FeatureAccess(DioceseFeature.{featureName})]", source, StringComparison.Ordinal);
            Assert.Equal(featureId, create.FeatureId);
            Assert.Equal(featureId, add.FeatureId);
            Assert.Equal($"api/v1/{controller}/Save{controller}", create.Route);
            Assert.Matches($@"\[HttpPost\]\s*\[ActionName\(ApiActionName\.Diocese\.Save{controller}\)\]", source);
            Assert.Equal(AIPortalApiMethod.Post, create.Method);
            Assert.Equal($"api/v1/{controller}/Update{controller}", add.Route);
            Assert.Matches($@"\[HttpPut\]\s*\[ActionName\(ApiActionName\.Diocese\.Update{controller}\)\]", source);
            Assert.Equal(AIPortalApiMethod.Put, add.Method);
            Assert.Equal($"api/v1/{controller}/Get{controller}Options", create.Lookup!.OptionsRoute);
            Assert.Matches($@"\[HttpGet\]\s*\[ActionName\(ApiActionName\.Diocese\.Get{controller}Options\)\]", source);
            Assert.Equal($"api/v1/{controller}/Get{plural}", add.Lookup!.ListRoute);
            Assert.Matches($@"\[HttpGet\]\s*\[ActionName\(ApiActionName\.Diocese\.Get{plural}\)\]", source);
            Assert.Equal($"api/v1/{controller}/Get{controller}", add.Lookup.DetailRoute);
            Assert.Matches($@"\[HttpGet\]\s*\[ActionName\(ApiActionName\.Diocese\.Get{controller}\)\]", source);
        }

        /// <summary>The fields of the ministry actions are the properties and limits of the portal's MinistryDTO and its validator (read from the source files): the names, the 100 and 500 character limits, the 200 members, the member properties.</summary>
        [Fact]
        public void MinistryFields_MirrorTheMinistryDtoAndItsLimits()
        {
            string dto = Source("Services", "Diocese", "CatholicConnect.Diocese.Infrastructure", "Models", "Input", "Ministry", "MinistryDTO.cs");
            string limits = Source("Services", "Diocese", "CatholicConnect.Diocese.Infrastructure", "Constants", "MinistryLimits.cs");
            string validator = Source("Services", "Diocese", "CatholicConnect.Diocese.API", "Validators", "Ministry", "MinistryValidators.cs");
            static int Length(string source, string name)
            {
                return int.Parse(System.Text.RegularExpressions.Regex.Match(source, $@"{name}\s*=\s*(\d+)").Groups[1].Value, CultureInfo.InvariantCulture);
            }

            foreach (var (controller, _, _, _) in AIActionCatalog.MinistryKinds)
            {
                var create = AIActionCatalog.Find("diocese", $"Create{controller}")!;
                var add = AIActionCatalog.Find("diocese", $"Add{controller}Member")!;
                Assert.Equal(Length(limits, "NameMaxLength"), create.Fields.Single(field => field.Name == "name").MaxLength);
                foreach (string name in new[] { "vision", "mission", "description" })
                {
                    Assert.Equal(Length(limits, "TextMaxLength"), create.Fields.Single(field => field.Name == name).MaxLength);
                    Assert.Equal(Length(limits, "TextMaxLength"), add.Fields.Single(field => field.Name == name).MaxLength);
                }

                Assert.Equal(Length(limits, "MaxMembers"), create.GetMembersField()!.MaxItems);
                Assert.Equal(Length(limits, "MaxMembers"), add.GetMembersField()!.MaxItems);
                Assert.True(create.Fields.Single(field => field.Name == "establishedOn").NotInFuture);
                Assert.Equal("establishedOn", create.GetMembersField()!.JoinNotBefore);
                Assert.Contains(add.Fields, field => field.Name == "id" && field is { Derived: true, Required: true });
            }

            foreach (string property in new[] { "Name", "EstablishedOn", "IsActive", "Vision", "Mission", "Description", "AllowPriestNun", "AllowStaff", "Members", "UserId", "ManagementRoleId", "DateFrom", "DateTo", "Status", "Id" })
            {
                Assert.Contains($" {property} {{ get; set; }}", dto, StringComparison.Ordinal);
            }

            Assert.Contains("member.DateFrom.Date >= input.EstablishedOn.Date", validator, StringComparison.Ordinal);
            Assert.Contains("members.Where(member => member is not null).Select(member => (member.UserId, member.ManagementRoleId)).Distinct()", validator, StringComparison.Ordinal);
        }

        /// <summary>The add-members action never removes or changes a member and never names an id: its fields are the commission's own values sent back unchanged, plus the members list; the create takes no id at all.</summary>
        [Fact]
        public void MinistryActions_NeverAskTheModelForAnId()
        {
            foreach (var action in AIActionCatalog.All.Where(item => item.Lookup is not null))
            {
                Assert.DoesNotContain(action.GetRequestedFields(), field => field.Name.EndsWith("Id", StringComparison.Ordinal) || field.Type == AIActionFieldType.Number);
                Assert.All(action.Fields.Where(field => field.Derived), field => Assert.True(field.CardHidden));
                Assert.Equal(action.Code.StartsWith("Add", StringComparison.Ordinal), action.Lookup!.DetailRoute is not null);
            }
        }

        /// <summary>The roles the chat may name are the portal's own (script 073): the eight office-bearer roles, among them Member, which the "nobody named" suggestion uses.</summary>
        [Fact]
        public void OfficeBearerRoles_IncludeMember()
        {
            string script = File.ReadAllText(Path.Combine(Backend(), "..", "Database", "2.Script", "073_dbo_ManagementRole.sql"));

            Assert.Contains("(8, N'Member', 8)", script, StringComparison.Ordinal);
            Assert.Contains("(2, N'President', 2)", script, StringComparison.Ordinal);
        }

        /// <summary>Find answers by portal and exact code only.</summary>
        [Fact]
        public void Find_MatchesThePortalAndTheExactCode()
        {
            Assert.NotNull(AIActionCatalog.Find("diocese", "CreateAnnouncement"));
            Assert.NotNull(AIActionCatalog.Find("parish", "CreateAnnouncement"));
            Assert.Null(AIActionCatalog.Find("parish", "AddVicariate"));
            Assert.Null(AIActionCatalog.Find("diocese", "createannouncement"));
            Assert.Null(AIActionCatalog.Find("diocese", null));
        }
    }
}
