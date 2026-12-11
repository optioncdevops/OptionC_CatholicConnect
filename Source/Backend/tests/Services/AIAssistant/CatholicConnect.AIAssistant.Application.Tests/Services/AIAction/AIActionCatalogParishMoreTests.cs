namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the further Parish actions of <see cref="AIActionCatalog"/> (<c>AIActionCatalog.ParishMore</c>): base community, program, survey, mission parish, daily reading, worship service, worship team, mass request (visitor) and
    /// pastor message. Each entry must pass the restricted-activity check, be offered to the Parish portal, use the portal's own feature ids, and mirror the real endpoint (controller, route, method), the DTO property names and the
    /// limits of the Parish API (read from its source files, so a drift there is noticed here).
    /// </summary>
    public class AIActionCatalogParishMoreTests
    {
        private static readonly DateOnly _today = new(2026, 12, 10);

        private static string Backend()
        {
            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", ".."));
        }

        private static string Source(params string[] parts)
        {
            return File.ReadAllText(Path.Combine([Backend(), "src", .. parts]));
        }

        private static string ParishSource(params string[] parts)
        {
            return Source(["Services", "Parish", .. parts]);
        }

        private static string FolderSource(string layer, string folder)
        {
            string directory = Path.Combine(Backend(), "src", "Services", "Parish", "CatholicConnect.Parish.Infrastructure", "Models", layer, folder);
            return string.Concat(Directory.GetFiles(directory, "*.cs").Select(File.ReadAllText));
        }

        private static int Limit(string file, string className, string name)
        {
            string source = ParishSource("CatholicConnect.Parish.Infrastructure", "Constants", file);
            int start = source.IndexOf($"class {className}", StringComparison.Ordinal);
            Assert.True(start >= 0, $"{className} not found in {file}");
            int end = source.IndexOf("public static class", start + 1, StringComparison.Ordinal);
            string slice = end < 0 ? source[start..] : source[start..end];
            return int.Parse(Regex.Match(slice, $@"\b{name}\s*=\s*(\d+)").Groups[1].Value, CultureInfo.InvariantCulture);
        }

        private static string Pascal(string name)
        {
            return char.ToUpperInvariant(name[0]) + name[1..];
        }

        private static AIActionDefinition Action(string code)
        {
            return AIActionCatalog.Find(AIChatLimits.ParishPortal, code)!;
        }

        /// <summary>Gets the codes of the new add actions (a POST, no record is read).</summary>
        public static IEnumerable<object[]> CreateCodes =>
        [
            ["CreateBaseCommunity"], ["CreateProgram"], ["CreateSurvey"], ["CreateDailyReading"], ["CreateWorshipService"], ["CreateWorshipTeam"], ["CreateMassRequest"], ["SavePastorMessage"]
        ];

        /// <summary>Gets the codes of the new edit actions (a PUT of the record the server reads).</summary>
        public static IEnumerable<object[]> UpdateCodes =>
        [
            ["UpdateBaseCommunity"], ["UpdateProgram"], ["UpdateSurvey"], ["UpdateMissionParish"]
        ];

        /// <summary>Gets, per new action: the code, the HTTP method, the route, the feature id, the number of fields and the required fields (comma separated, in order).</summary>
        public static IEnumerable<object[]> Shapes =>
        [
            ["CreateBaseCommunity", AIPortalApiMethod.Post, "api/v1/BaseCommunity/SaveBaseCommunity", AIActionFeatureIds.Parish.BaseCommunities, 5, "name,areaCovered,establishedOn"],
            ["UpdateBaseCommunity", AIPortalApiMethod.Put, "api/v1/BaseCommunity/UpdateBaseCommunity", AIActionFeatureIds.Parish.BaseCommunities, 9, "id,find,isActive"],
            ["CreateProgram", AIPortalApiMethod.Post, "api/v1/ParishProgram/SaveProgram", AIActionFeatureIds.Parish.Programs, 5, "name,establishedOn"],
            ["UpdateProgram", AIPortalApiMethod.Put, "api/v1/ParishProgram/UpdateProgram", AIActionFeatureIds.Parish.Programs, 9, "id,find,status"],
            ["CreateSurvey", AIPortalApiMethod.Post, "api/v1/Survey/SaveSurvey", AIActionFeatureIds.Parish.Surveys, 3, "name"],
            ["UpdateSurvey", AIPortalApiMethod.Put, "api/v1/Survey/UpdateSurvey", AIActionFeatureIds.Parish.Surveys, 6, "id,find,isActive"],
            ["UpdateMissionParish", AIPortalApiMethod.Put, "api/v1/MissionParish/UpdateMissionParish", AIActionFeatureIds.Parish.MissionParishes, 19, "id,find,countryId"],
            ["CreateDailyReading", AIPortalApiMethod.Post, "api/v1/DailyReading/SaveDailyReading", AIActionFeatureIds.Parish.DailyReadings, 6, "title,readingDate,bookName,bibleVerse,content"],
            ["CreateWorshipService", AIPortalApiMethod.Post, "api/v1/WorshipService/SaveWorshipService", AIActionFeatureIds.Parish.WorshipServices, 6, "title,serviceDate,startsAt,endsAt,place"],
            ["CreateWorshipTeam", AIPortalApiMethod.Post, "api/v1/WorshipTeam/SaveWorshipTeam", AIActionFeatureIds.Parish.TeamsAndRoles, 2, "name"],
            ["CreateMassRequest", AIPortalApiMethod.Post, "api/v1/MassRequest/SaveMassRequest", AIActionFeatureIds.Parish.MassRequests, 10, "requesterKind,firstName,lastName,email,mobile,intention,firstChoiceDate"],
            ["SavePastorMessage", AIPortalApiMethod.Post, "api/v1/PastorMessage/SavePastorMessage", AIActionFeatureIds.Parish.PastorMessage, 1, "message"]
        ];

        /// <summary>Gets, per new action: the code, the HTTP attribute, the action name, the controller file(s) (separated by a bar), the controller class and the feature name of the portal's own list.</summary>
        public static IEnumerable<object[]> Controllers =>
        [
            ["CreateBaseCommunity", "HttpPost", "SaveBaseCommunity", "BaseCommunity/BaseCommunityController.cs", "BaseCommunityController", "BaseCommunities"],
            ["UpdateBaseCommunity", "HttpPut", "UpdateBaseCommunity", "BaseCommunity/BaseCommunityController.cs", "BaseCommunityController", "BaseCommunities"],
            ["CreateProgram", "HttpPost", "SaveProgram", "ParishProgram/ParishProgramController.cs", "ParishProgramController", "Programs"],
            ["UpdateProgram", "HttpPut", "UpdateProgram", "ParishProgram/ParishProgramController.cs", "ParishProgramController", "Programs"],
            ["CreateSurvey", "HttpPost", "SaveSurvey", "Survey/SurveyController.cs", "SurveyController", "Surveys"],
            ["UpdateSurvey", "HttpPut", "UpdateSurvey", "Survey/SurveyController.cs", "SurveyController", "Surveys"],
            ["UpdateMissionParish", "HttpPut", "UpdateMissionParish", "MissionParish/MissionParishController.cs", "MissionParishController", "MissionParishes"],
            ["CreateDailyReading", "HttpPost", "SaveDailyReading", "DailyReading/DailyReadingController.cs", "DailyReadingController", "DailyReadings"],
            ["CreateWorshipService", "HttpPost", "SaveWorshipService", "WorshipPlanner/WorshipServiceController.cs", "WorshipServiceController", "WorshipServices"],
            ["CreateWorshipTeam", "HttpPost", "SaveWorshipTeam", "WorshipPlanner/WorshipTeamControllers.cs|WorshipPlanner/WorshipTeamControllerBase.cs", "WorshipTeamController", "TeamsAndRoles"],
            ["CreateMassRequest", "HttpPost", "SaveMassRequest", "MassRequest/MassRequestController.cs", "MassRequestController", "MassRequests"],
            ["SavePastorMessage", "HttpPost", "SavePastorMessage", "PastorMessage/PastorMessageController.cs", "PastorMessageController", "PastorMessage"]
        ];

        /// <summary>Gets, per edit action: the code, the controller file, the list action and the detail action it reads.</summary>
        public static IEnumerable<object[]> EditReads =>
        [
            ["UpdateBaseCommunity", "BaseCommunity/BaseCommunityController.cs", "GetBaseCommunities", "GetBaseCommunity"],
            ["UpdateProgram", "ParishProgram/ParishProgramController.cs", "GetPrograms", "GetProgram"],
            ["UpdateSurvey", "Survey/SurveyController.cs", "GetSurveys", "GetSurvey"],
            ["UpdateMissionParish", "MissionParish/MissionParishController.cs", "GetMissionParishes", "GetMissionParish"]
        ];

        /// <summary>Gets, per action: the code, a field, the limits file, the limits class, the constant and whether the catalog limit must equal it (false: it may be lower, a rich text field).</summary>
        public static IEnumerable<object[]> Limits =>
        [
            ["CreateBaseCommunity", "name", "BaseCommunityLimits.cs", "BaseCommunityLimits", "NameMaxLength", true],
            ["CreateBaseCommunity", "areaCovered", "BaseCommunityLimits.cs", "BaseCommunityLimits", "AreaMaxLength", true],
            ["CreateBaseCommunity", "description", "BaseCommunityLimits.cs", "BaseCommunityLimits", "DescriptionMaxLength", true],
            ["UpdateBaseCommunity", "name", "BaseCommunityLimits.cs", "BaseCommunityLimits", "NameMaxLength", true],
            ["UpdateBaseCommunity", "find", "BaseCommunityLimits.cs", "BaseCommunityLimits", "NameMaxLength", true],
            ["UpdateBaseCommunity", "areaCovered", "BaseCommunityLimits.cs", "BaseCommunityLimits", "AreaMaxLength", true],
            ["UpdateBaseCommunity", "description", "BaseCommunityLimits.cs", "BaseCommunityLimits", "DescriptionMaxLength", true],
            ["CreateProgram", "name", "ParishProgramLimits.cs", "ParishProgramLimits", "NameMaxLength", true],
            ["CreateProgram", "vision", "ParishProgramLimits.cs", "ParishProgramLimits", "TextMaxLength", true],
            ["CreateProgram", "mission", "ParishProgramLimits.cs", "ParishProgramLimits", "TextMaxLength", true],
            ["CreateProgram", "description", "ParishProgramLimits.cs", "ParishProgramLimits", "TextMaxLength", true],
            ["UpdateProgram", "name", "ParishProgramLimits.cs", "ParishProgramLimits", "NameMaxLength", true],
            ["UpdateProgram", "find", "ParishProgramLimits.cs", "ParishProgramLimits", "NameMaxLength", true],
            ["UpdateProgram", "description", "ParishProgramLimits.cs", "ParishProgramLimits", "TextMaxLength", true],
            ["CreateSurvey", "name", "SurveyLimits.cs", "SurveyLimits", "NameMaxLength", true],
            ["CreateSurvey", "description", "SurveyLimits.cs", "SurveyLimits", "DescriptionMaxLength", true],
            ["UpdateSurvey", "name", "SurveyLimits.cs", "SurveyLimits", "NameMaxLength", true],
            ["UpdateSurvey", "description", "SurveyLimits.cs", "SurveyLimits", "DescriptionMaxLength", true],
            ["UpdateMissionParish", "name", "ParishPlaceLimits.cs", "ParishPlaceLimits", "NameMaxLength", true],
            ["UpdateMissionParish", "patron", "ParishPlaceLimits.cs", "ParishPlaceLimits", "NameMaxLength", true],
            ["UpdateMissionParish", "addressLineOne", "ParishPlaceLimits.cs", "ParishPlaceLimits", "AddressMaxLength", true],
            ["UpdateMissionParish", "addressLineTwo", "ParishPlaceLimits.cs", "ParishPlaceLimits", "AddressMaxLength", true],
            ["UpdateMissionParish", "city", "ParishPlaceLimits.cs", "ParishPlaceLimits", "CityMaxLength", true],
            ["UpdateMissionParish", "zipCode", "ParishPlaceLimits.cs", "ParishPlaceLimits", "ZipMaxLength", true],
            ["UpdateMissionParish", "mobile", "ParishPlaceLimits.cs", "ParishPlaceLimits", "PhoneMaxLength", true],
            ["UpdateMissionParish", "landline", "ParishPlaceLimits.cs", "ParishPlaceLimits", "PhoneMaxLength", true],
            ["UpdateMissionParish", "email", "ParishPlaceLimits.cs", "ParishPlaceLimits", "EmailMaxLength", true],
            ["UpdateMissionParish", "website", "ParishPlaceLimits.cs", "ParishPlaceLimits", "EmailMaxLength", true],
            ["UpdateMissionParish", "history", "ParishPlaceLimits.cs", "ParishPlaceLimits", "HistoryMaxLength", true],
            ["UpdateMissionParish", "notes", "ParishPlaceLimits.cs", "ParishPlaceLimits", "NotesMaxLength", true],
            ["CreateDailyReading", "title", "WorshipContentLimits.cs", "DailyReadingLimits", "TitleMaxLength", true],
            ["CreateDailyReading", "bookName", "WorshipContentLimits.cs", "DailyReadingLimits", "BookNameMaxLength", true],
            ["CreateDailyReading", "bibleVerse", "WorshipContentLimits.cs", "DailyReadingLimits", "BibleVerseMaxLength", true],
            ["CreateDailyReading", "reference", "WorshipContentLimits.cs", "DailyReadingLimits", "ReferenceMaxLength", true],
            ["CreateDailyReading", "content", "WorshipContentLimits.cs", "DailyReadingLimits", "ContentMaxLength", true],
            ["CreateWorshipService", "title", "WorshipPlannerLimits.cs", "WorshipPlannerLimits", "ServiceTitleMaxLength", true],
            ["CreateWorshipService", "place", "WorshipPlannerLimits.cs", "WorshipPlannerLimits", "PlaceMaxLength", true],
            ["CreateWorshipService", "scheduleMemo", "WorshipPlannerLimits.cs", "WorshipPlannerLimits", "ScheduleMemoMaxLength", true],
            ["CreateWorshipTeam", "name", "WorshipPlannerLimits.cs", "WorshipPlannerLimits", "TeamNameMaxLength", true],
            ["CreateWorshipTeam", "description", "WorshipPlannerLimits.cs", "WorshipPlannerLimits", "DescriptionMaxLength", true],
            ["CreateMassRequest", "firstName", "MassRequestLimits.cs", "MassRequestLimits", "NameMaxLength", true],
            ["CreateMassRequest", "lastName", "MassRequestLimits.cs", "MassRequestLimits", "NameMaxLength", true],
            ["CreateMassRequest", "email", "MassRequestLimits.cs", "MassRequestLimits", "EmailMaxLength", true],
            ["CreateMassRequest", "mobile", "MassRequestLimits.cs", "MassRequestLimits", "MobileMaxLength", true],
            ["CreateMassRequest", "dedicatedTo", "MassRequestLimits.cs", "MassRequestLimits", "DedicatedToMaxLength", true],
            ["CreateMassRequest", "intention", "MassRequestLimits.cs", "MassRequestLimits", "IntentionMaxLength", true],
            ["CreateMassRequest", "additionalInformation", "MassRequestLimits.cs", "MassRequestLimits", "AdditionalInformationMaxLength", true],
            ["SavePastorMessage", "message", "PastorMessageAnnouncementLimits.cs", "PastorMessageLimits", "MessageMaxLength", false]
        ];

        /// <summary>Gets, per action: the code, the input folders of the Parish DTOs (separated by a bar) and the output folders of the record it reads (empty for an add).</summary>
        public static IEnumerable<object[]> Dtos =>
        [
            ["CreateBaseCommunity", "BaseCommunity", ""],
            ["UpdateBaseCommunity", "BaseCommunity", "BaseCommunity"],
            ["CreateProgram", "ParishProgram", ""],
            ["UpdateProgram", "ParishProgram", "ParishProgram"],
            ["CreateSurvey", "Survey", ""],
            ["UpdateSurvey", "Survey", "Survey"],
            ["UpdateMissionParish", "ParishProfile|MissionParish", "MissionParish"],
            ["CreateDailyReading", "DailyReading", ""],
            ["CreateWorshipService", "WorshipPlanner", ""],
            ["CreateWorshipTeam", "WorshipPlanner", ""],
            ["CreateMassRequest", "MassRequest", ""],
            ["SavePastorMessage", "PastorMessage", ""]
        ];

        /// <summary>Gets, per add action: the code, the values a model would give, and the properties of the body that is sent (comma separated).</summary>
        public static IEnumerable<object[]> CreateSamples =>
        [
            ["CreateBaseCommunity", """{"name":"Saint Joseph","areaCovered":"North side","establishedOn":"2010-05-01"}""", "areaCovered,establishedOn,isActive,name"],
            ["CreateProgram", """{"name":"Youth Camp","establishedOn":"2026-01-05"}""", "establishedOn,name"],
            ["CreateSurvey", """{"name":"Feedback"}""", "isActive,name"],
            ["CreateDailyReading", """{"title":"Sunday","readingDate":"2026-12-13","bookName":"Isaiah","bibleVerse":"35:1-6","content":"A reading."}""", "bibleVerse,bookName,content,readingDate,title"],
            ["CreateWorshipService", """{"title":"Advent Mass","serviceDate":"2026-12-13","startsAt":"09:30:00","endsAt":"10:30:00","place":"Main church"}""", "endsAt,place,serviceDate,startsAt,title"],
            ["CreateWorshipTeam", """{"name":"Choir"}""", "name"],
            ["CreateMassRequest", """{"firstName":"Ann","lastName":"Lee","email":"ann@example.org","mobile":"(555) 123-4567","intention":"For my family","firstChoiceDate":"2026-12-20"}""", "email,firstChoiceDate,firstName,intention,lastName,mobile,requesterKind"],
            ["SavePastorMessage", """{"message":"Peace be with you."}""", "message"]
        ];

        /// <summary>Gets, per edit action: the code, the id and the name the list gives, the detail the portal returns, what the model gives, the changed property and value, and the values carried back unchanged (key=raw JSON).</summary>
        public static IEnumerable<object[]> EditCases =>
        [
            [
                "UpdateBaseCommunity", 4, "Saint Joseph",
                """{"id":4,"name":"Saint Joseph","areaCovered":"North side","presidentName":"Pat Doe","establishedOn":"2010-05-01T00:00:00","isActive":true,"familyCount":3,"presidentMemberId":12,"description":"Prays together.","memberCount":9}""",
                """{"find":"saint joseph","areaCovered":"South side"}""", "areaCovered", "South side", "isActive=true;presidentMemberId=12;id=4"
            ],
            [
                "UpdateProgram", 3, "Youth Camp",
                """{"id":3,"name":"Youth Camp","establishedOn":"2024-02-02T00:00:00","status":2,"vision":"Grow together.","mission":"Serve.","description":"Camp."}""",
                """{"find":"Youth Camp","description":"A summer camp."}""", "description", "A summer camp.", "status=2;id=3"
            ],
            [
                "UpdateSurvey", 5, "Feedback",
                """{"id":5,"name":"Feedback","description":"Tell us.","isActive":false,"createdAt":"2026-01-01T00:00:00","questionCount":3,"responseCount":0}""",
                """{"find":"Feedback","description":"Tell us more."}""", "description", "Tell us more.", "isActive=false;id=5"
            ],
            [
                "UpdateMissionParish", 9, "Saint Mark Mission",
                """{"id":9,"code":"M1","name":"Saint Mark Mission","patron":"Saint Mark","establishedOn":"2012-04-02T00:00:00","city":"Springfield","mobile":"(555) 123-4567","startedOn":"2011-03-01T00:00:00","addressLine1":"1 Main Street","addressLine2":null,"stateId":5,"stateName":"Illinois","zipCode":"62701","countryId":1,"countryName":"United States","landline":"(555) 765-4321","email":"mark@example.org","website":"https://example.org","history":"Founded long ago.","notes":null}""",
                """{"find":"Saint Mark Mission","email":"new@example.org"}""", "email", "new@example.org", "stateId=5;countryId=1;id=9"
            ]
        ];

        // ---- every action ----

        /// <summary>Every new action is offered to the Parish portal, passes the restricted-activity check, has a unique code, a title in Title Case and non-empty nouns, page title and description, and uses a feature id of the Parish portal's own list (ParishFeature).</summary>
        [Theory]
        [MemberData(nameof(Shapes))]
        public void EveryAction_IsAllowedOfferedAndWellFormed(string code, AIPortalApiMethod method, string route, int featureId, int fieldCount, string required)
        {
            ArgumentNullException.ThrowIfNull(required);
            var action = Action(code);
            string features = ParishSource("CatholicConnect.Parish.Application", "Constants", "ParishFeature.cs");

            Assert.NotNull(action);
            Assert.True(AIRestrictedActivity.IsActionAllowed(action));
            Assert.Contains(action, AIActionCatalog.ForPortal("parish"));
            Assert.Equal(1, AIActionCatalog.All.Count(item => item.Portal == AIChatLimits.ParishPortal && item.Code == code));
            Assert.Equal(action.Title, string.Join(' ', action.Title.Split(' ').Select(word => char.ToUpperInvariant(word[0]) + word[1..])));
            Assert.NotEmpty(action.Nouns);
            Assert.All(action.Nouns, noun => Assert.Matches("^[a-z]+( [a-z]+)*$", noun));
            Assert.False(string.IsNullOrWhiteSpace(action.PageTitle));
            Assert.False(string.IsNullOrWhiteSpace(action.Description));
            Assert.True(action.Description.Length <= 300);
            Assert.Contains(action.Fields, field => field.Name == action.TitleField);
            Assert.Matches($@"\b[A-Za-z]+\s*=\s*{action.FeatureId}\b", features);
            Assert.Contains(action.FeatureId, typeof(AIActionFeatureIds.Parish).GetFields().Where(field => field.IsLiteral).Select(field => (int)field.GetRawConstantValue()!));
            Assert.Equal((method, route, featureId, fieldCount), (action.Method, action.Route, action.FeatureId, action.Fields.Count));
            Assert.Equal(required.Split(','), action.Fields.Where(field => field.Required).Select(field => field.Name));
        }

        /// <summary>The feature constants added for the Parish portal are the ids of the portal's own list (ParishFeature), under the same names.</summary>
        [Theory]
        [InlineData("MissionParishes", AIActionFeatureIds.Parish.MissionParishes)]
        [InlineData("BaseCommunities", AIActionFeatureIds.Parish.BaseCommunities)]
        [InlineData("TeamsAndRoles", AIActionFeatureIds.Parish.TeamsAndRoles)]
        [InlineData("MassRequests", AIActionFeatureIds.Parish.MassRequests)]
        [InlineData("DailyReadings", AIActionFeatureIds.Parish.DailyReadings)]
        [InlineData("Surveys", AIActionFeatureIds.Parish.Surveys)]
        [InlineData("PastorMessage", AIActionFeatureIds.Parish.PastorMessage)]
        [InlineData("WorshipServices", AIActionFeatureIds.Parish.WorshipServices)]
        [InlineData("Programs", AIActionFeatureIds.Parish.Programs)]
        public void FeatureIds_AreThoseOfTheParishPortalsOwnList(string name, int id)
        {
            string features = ParishSource("CatholicConnect.Parish.Application", "Constants", "ParishFeature.cs");

            Assert.Matches($@"\b{name}\s*=\s*{id}\b", features);
        }

        /// <summary>The new actions are in the Parish catalog, each code is unique within the portal, and the Parish list has them in addition to the earlier ones.</summary>
        [Fact]
        public void Actions_BelongToTheParishPortalOnly()
        {
            string[] codes = [.. Shapes.Select(row => (string)row[0])];

            Assert.Equal(codes.Length, codes.Distinct().Count());
            Assert.All(codes, code => Assert.NotNull(AIActionCatalog.Find(AIChatLimits.ParishPortal, code)));
            Assert.All(codes, code => Assert.Equal(AIChatLimits.ParishPortal, AIActionCatalog.Find(AIChatLimits.ParishPortal, code)!.Portal));
            Assert.Equal(codes.Length, AIActionCatalog.ForPortal(AIChatLimits.ParishPortal).Count(action => codes.Contains(action.Code)));
        }

        // ---- the shape of an add and of an edit ----

        /// <summary>An add is a POST with a form: no lookup, no edit, no field the server derives, a status flag only as true-only, and no field the user could not give.</summary>
        [Theory]
        [MemberData(nameof(CreateCodes))]
        public void Create_IsAPostWithAForm(string code)
        {
            var action = Action(code);

            Assert.Equal(AIPortalApiMethod.Post, action.Method);
            Assert.Matches("/(Save|Add)[A-Za-z]+$", action.Route);
            Assert.True(action.HasForm());
            Assert.Null(action.Lookup);
            Assert.Null(action.Edit);
            Assert.DoesNotContain(action.Fields, field => field.Derived || field.NotSent || field.CardHidden);
            Assert.All(action.Fields.Where(field => field.Type == AIActionFieldType.Text), field => Assert.True(field.MaxLength > 0));
            Assert.All(action.Fields.Where(field => field.Type == AIActionFieldType.Bool), field => Assert.True(field.TrueOnly));
        }

        /// <summary>An edit is a PUT that finds the record by its name: a derived id, a find field that is not sent, a held fingerprint, every derived value hidden on the card, no other required value offered to the user, and the real list and detail routes.</summary>
        [Theory]
        [MemberData(nameof(UpdateCodes))]
        public void Update_IsAPutOfTheRecordTheServerReads(string code)
        {
            var action = Action(code);
            var id = action.Fields.Single(field => field.Name == AIActionEdit.IdField);
            var find = action.Fields.Single(field => field.Name == AIActionEdit.FindField);
            var held = action.Fields.Single(field => field.Name == AIActionPayload.HeldField);

            Assert.Equal(AIPortalApiMethod.Put, action.Method);
            Assert.Matches("/Update[A-Za-z]+$", action.Route);
            Assert.NotNull(action.Edit);
            Assert.StartsWith("api/v1/", action.Edit.ListRoute, StringComparison.Ordinal);
            Assert.StartsWith("api/v1/", action.Edit.DetailRoute, StringComparison.Ordinal);
            Assert.False(action.HasForm());
            Assert.Null(action.Lookup);
            Assert.Equal(AIActionEdit.FindField, action.TitleField);
            Assert.True(id is { Type: AIActionFieldType.Number, Derived: true, Required: true, CardHidden: true, Min: 1 });
            Assert.True(find is { Type: AIActionFieldType.Text, Required: true, NotSent: true, Derived: false, MaxLength: > 0 });
            Assert.True(held is { Derived: true, NotSent: true, CardHidden: true });
            Assert.All(action.Fields.Where(field => field.Derived), field => Assert.True(field.CardHidden));
            Assert.All(action.Fields.Where(field => !field.Derived && field.Name != AIActionEdit.FindField), field => Assert.False(field.Required));
            Assert.All(action.Fields.Where(field => !field.Derived && field.Type == AIActionFieldType.Text), field => Assert.True(field.MaxLength > 0));
            Assert.DoesNotContain(action.Fields, field => field.Type is AIActionFieldType.Members or AIActionFieldType.Choice);
        }

        // ---- the real endpoints ----

        /// <summary>The route and the method are the real controller action of the Parish API, and the controller is guarded by the feature of the catalog entry.</summary>
        [Theory]
        [MemberData(nameof(Controllers))]
        public void Routes_AreRealEndpointsGuardedByTheFeature(string code, string http, string actionName, string files, string controller, string feature)
        {
            ArgumentNullException.ThrowIfNull(files);
            var action = Action(code);
            string source = string.Concat(files.Split('|').Select(file => ParishSource(["CatholicConnect.Parish.API", "Controllers", .. file.Split('/')])));
            string features = ParishSource("CatholicConnect.Parish.Application", "Constants", "ParishFeature.cs");

            Assert.Equal($"api/v1/{controller[..^"Controller".Length]}/{actionName}", action.Route);
            Assert.Matches($@"\[{http}\]\s*\[ActionName\(ApiActionName\.Parish\.{actionName}\)\]", source);
            Assert.Equal(action.Method == AIPortalApiMethod.Put ? "HttpPut" : "HttpPost", http);
            Assert.Matches($@"\[FeatureAccess\(ParishFeature\.{feature}\)\](?:(?!public class)[\s\S])*public class {controller}\(", source);
            Assert.Matches($@"\b{feature}\s*=\s*{action.FeatureId}\b", features);
        }

        /// <summary>The list and the detail an edit reads are real GET endpoints of the same controller, under the routes of the catalog entry.</summary>
        [Theory]
        [MemberData(nameof(EditReads))]
        public void EditRoutes_AreRealGetEndpoints(string code, string file, string list, string detail)
        {
            ArgumentNullException.ThrowIfNull(file);
            var action = Action(code);
            string source = ParishSource(["CatholicConnect.Parish.API", "Controllers", .. file.Split('/')]);
            string controller = file.Split('/')[^1].Replace(".cs", string.Empty, StringComparison.Ordinal)[..^"Controller".Length];

            Assert.Equal($"api/v1/{controller}/{list}", action.Edit!.ListRoute);
            Assert.Equal($"api/v1/{controller}/{detail}", action.Edit.DetailRoute);
            Assert.Matches($@"\[HttpGet\]\s*\[ActionName\(ApiActionName\.Parish\.{list}\)\]", source);
            Assert.Matches($@"\[HttpGet\]\s*\[ActionName\(ApiActionName\.Parish\.{detail}\)\]", source);
            Assert.Matches($@"{list}\(\[FromQuery\] \w+QueryDTO query\)", source);
            Assert.Matches($@"{detail}\(\[FromQuery\] int id\)", source);
        }

        /// <summary>The limits of the catalog fields are the Parish API's own limits (read from its limit classes).</summary>
        [Theory]
        [MemberData(nameof(Limits))]
        public void FieldLimits_MirrorTheParishApiLimits(string code, string field, string file, string className, string constant, bool exact)
        {
            int limit = Limit(file, className, constant);
            int catalog = Action(code).Fields.Single(item => item.Name == field).MaxLength;

            if (exact)
            {
                Assert.Equal(limit, catalog);
            }
            else
            {
                Assert.InRange(catalog, 1, limit);
            }
        }

        /// <summary>Every property the body sends is a property of the Parish DTO (the name is the camel-case JSON name), and every value an edit copies back is a property of the record the detail endpoint returns, with the name in the list rows.</summary>
        [Theory]
        [MemberData(nameof(Dtos))]
        public void FieldNames_AreThePropertiesOfTheParishDtoAndResult(string code, string inputFolders, string outputFolders)
        {
            ArgumentNullException.ThrowIfNull(inputFolders);
            ArgumentNullException.ThrowIfNull(outputFolders);
            var action = Action(code);
            string input = string.Concat(inputFolders.Split('|').Select(folder => FolderSource("Input", folder)));
            string output = string.Concat(outputFolders.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(folder => FolderSource("Output", folder)));

            foreach (var field in action.Fields.Where(item => !item.NotSent))
            {
                Assert.Contains($" {Pascal(field.BodyName ?? field.Name)} {{ get; set; }}", input, StringComparison.Ordinal);
                if (output.Length > 0)
                {
                    Assert.Contains($" {Pascal(field.BodyName ?? field.Name)} {{ get; set; }}", output, StringComparison.Ordinal);
                }
            }

            if (output.Length > 0)
            {
                Assert.Contains(" Name { get; set; }", output, StringComparison.Ordinal);
            }
        }

        // ---- the rules of the validators ----

        /// <summary>The rules of the validators that the catalog copies: the dates that may not be in the future, the date orders, the progress range of a program, the visitor kind of a mass request, the phone and the rich text.</summary>
        [Fact]
        public void Rules_MirrorTheParishValidators()
        {
            string baseCommunity = ParishSource("CatholicConnect.Parish.API", "Validators", "BaseCommunity", "BaseCommunityValidators.cs");
            string place = ParishSource("CatholicConnect.Parish.API", "Validators", "ParishProfile", "ParishProfileValidators.cs");
            string program = ParishSource("CatholicConnect.Parish.Infrastructure", "Constants", "ParishProgramLimits.cs");
            string massRequest = FolderSource("Input", "MassRequest");
            string profile = ParishSource("CatholicConnect.Parish.Infrastructure", "Constants", "ProfileLimits.cs");
            string pastor = ParishSource("CatholicConnect.Parish.API", "Validators", "PastorMessage", "PastorMessageValidators.cs");
            string programValidator = ParishSource("CatholicConnect.Parish.API", "Validators", "ParishProgram", "ParishProgramValidators.cs");
            string statusRange = programValidator[programValidator.IndexOf("Status", StringComparison.Ordinal)..];

            Assert.Contains("LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date)", baseCommunity, StringComparison.Ordinal);
            Assert.True(Action("CreateBaseCommunity").Fields.Single(field => field.Name == "establishedOn").NotInFuture);
            Assert.True(Action("UpdateBaseCommunity").Fields.Single(field => field.Name == "establishedOn").NotInFuture);
            Assert.Contains("LessThanOrEqualTo(_ => DateTime.UtcNow.AddHours(ParishPlaceLimits.LatestUtcOffsetHours).Date)", place, StringComparison.Ordinal);
            Assert.Contains("GreaterThanOrEqualTo(input => input.StartedOn)", place, StringComparison.Ordinal);
            var mission = Action("UpdateMissionParish");
            Assert.True(mission.Fields.Single(field => field.Name == "startedOn").NotInFuture);
            Assert.True(mission.Fields.Single(field => field.Name == "establishedOn").NotInFuture);
            Assert.Equal(("establishedOn", "startedOn"), (mission.DateOrders.Single().Later, mission.DateOrders.Single().Earlier));
            Assert.Contains("Pending = 1", program, StringComparison.Ordinal);
            Assert.Contains("Completed = 3", program, StringComparison.Ordinal);
            Assert.Contains("InclusiveBetween(ParishProgramStatus.Pending, ParishProgramStatus.Completed)", statusRange, StringComparison.Ordinal);
            var status = Action("UpdateProgram").Fields.Single(field => field.Name == "status");
            Assert.True(status is { Derived: true, Min: 1, Max: 3 });
            Assert.False(Action("CreateProgram").Fields.Single(field => field.Name == "establishedOn").NotInFuture);
            Assert.DoesNotContain(Action("CreateProgram").Fields, field => field.Name == "status");
            Assert.Contains("Visitor = 2", massRequest, StringComparison.Ordinal);
            var kind = Action("CreateMassRequest").Fields.Single(field => field.Name == "requesterKind");
            Assert.Equal([("Visitor", 2)], kind.Options.Select(option => (option.Label, option.Value)));
            Assert.Equal("Visitor", kind.DefaultValue);
            Assert.Equal([("secondChoiceDate", "firstChoiceDate")], Action("CreateMassRequest").DateOrders.Select(order => (order.Later, order.Earlier)));
            Assert.Contains(@"PhonePattern = @""^[0-9+()\-.\s]+$""", profile, StringComparison.Ordinal);
            Assert.Contains("PhoneMinDigits = 10", profile, StringComparison.Ordinal);
            AIActionField[] phones = [Action("CreateMassRequest").Fields.Single(field => field.Name == "mobile"), mission.Fields.Single(field => field.Name == "mobile"), mission.Fields.Single(field => field.Name == "landline")];
            Assert.All(phones, field => Assert.Matches(field.Pattern!, "(555) 123-4567"));
            Assert.DoesNotMatch(Action("CreateMassRequest").Fields.Single(field => field.Name == "mobile").Pattern!, "555-12");
            Assert.True(Action("SavePastorMessage").Fields.Single().SendAsRichText);
            Assert.Contains("ToSafeRichText(message)", pastor, StringComparison.Ordinal);
            Assert.False(Action("CreateDailyReading").Fields.Single(field => field.Name == "content").SendAsRichText);
        }

        // ---- what a model gives and what is sent ----

        /// <summary>A request with the values a model would give is valid, and the body that is sent has exactly the properties of the real DTO (a default status or kind is filled in, rich text becomes paragraphs).</summary>
        [Theory]
        [MemberData(nameof(CreateSamples))]
        public void Create_ValidRequestBuildsTheRealBody(string code, string fields, string expectedKeys)
        {
            ArgumentNullException.ThrowIfNull(expectedKeys);
            var parsed = AIActionRouter.Parse("{\"action\":\"" + code + "\",\"fields\":" + fields + "}", AIActionCatalog.ForPortal(AIChatLimits.ParishPortal), _today);

            Assert.Equal(AIActionParseKind.Request, parsed.Kind);
            using var body = JsonDocument.Parse(AIActionPayload.BuildBody(parsed.Request!.Action, parsed.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value)));
            Assert.Equal(expectedKeys.Split(',').Order(StringComparer.Ordinal), body.RootElement.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        }

        /// <summary>A mass request is always a visitor's (kind 2), a pastor message is sent as encoded paragraphs, and a base community or survey is always created active.</summary>
        [Fact]
        public void Create_DefaultsAreSent()
        {
            var actions = AIActionCatalog.ForPortal(AIChatLimits.ParishPortal);
            var mass = AIActionRouter.Parse("""{"action":"CreateMassRequest","fields":{"firstName":"Ann","lastName":"Lee","email":"ann@example.org","mobile":"(555) 123-4567","intention":"For my family","firstChoiceDate":"2026-12-20","secondChoiceDate":"2026-12-21"}}""", actions, _today);
            var pastor = AIActionRouter.Parse("""{"action":"SavePastorMessage","fields":{"message":"Peace & joy."}}""", actions, _today);
            var inactive = AIActionRouter.Parse("""{"action":"CreateSurvey","fields":{"name":"Feedback","isActive":false}}""", actions, _today);
            var backwards = AIActionRouter.Parse("""{"action":"CreateMassRequest","fields":{"firstName":"Ann","lastName":"Lee","email":"ann@example.org","mobile":"(555) 123-4567","intention":"X","firstChoiceDate":"2026-12-20","secondChoiceDate":"2026-12-19"}}""", actions, _today);

            using var massBody = JsonDocument.Parse(AIActionPayload.BuildBody(mass.Request!.Action, mass.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value)));
            using var pastorBody = JsonDocument.Parse(AIActionPayload.BuildBody(pastor.Request!.Action, pastor.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value)));
            Assert.Equal(2, massBody.RootElement.GetProperty("requesterKind").GetInt32());
            Assert.Equal("<p>Peace &amp; joy.</p>", pastorBody.RootElement.GetProperty("message").GetString());
            Assert.Equal(AIActionParseKind.Invalid, inactive.Kind);
            Assert.Equal(AIActionParseKind.Invalid, backwards.Kind);
        }

        /// <summary>A value that the Parish API would refuse is refused early: a phone with too few digits, a time that is not HH:mm:00, an e-mail that is not an address and a text over its limit.</summary>
        [Fact]
        public void Create_ValuesTheApiWouldRefuseAreRefusedEarly()
        {
            var actions = AIActionCatalog.ForPortal(AIChatLimits.ParishPortal);
            string mass = """{"action":"CreateMassRequest","fields":{"firstName":"Ann","lastName":"Lee","email":"ann@example.org","mobile":"MOBILE","intention":"X","firstChoiceDate":"2026-12-20"}}""";
            string service = """{"action":"CreateWorshipService","fields":{"title":"Mass","serviceDate":"2026-12-13","startsAt":"START","endsAt":"10:30:00","place":"Church"}}""";

            Assert.Equal(AIActionParseKind.Request, AIActionRouter.Parse(mass.Replace("MOBILE", "555.123.4567", StringComparison.Ordinal), actions, _today).Kind);
            Assert.Equal(AIActionParseKind.Invalid, AIActionRouter.Parse(mass.Replace("MOBILE", "555-12", StringComparison.Ordinal), actions, _today).Kind);
            Assert.Equal(AIActionParseKind.Invalid, AIActionRouter.Parse(mass.Replace("ann@example.org", "not an address", StringComparison.Ordinal), actions, _today).Kind);
            Assert.Equal(AIActionParseKind.Request, AIActionRouter.Parse(service.Replace("START", "09:30:00", StringComparison.Ordinal), actions, _today).Kind);
            Assert.Equal(AIActionParseKind.Invalid, AIActionRouter.Parse(service.Replace("START", "9:30", StringComparison.Ordinal), actions, _today).Kind);
            Assert.Equal(AIActionParseKind.Invalid, AIActionRouter.Parse("{\"action\":\"CreateWorshipTeam\",\"fields\":{\"name\":\"" + new string('A', 101) + "\"}}", actions, _today).Kind);
            Assert.Equal(AIActionParseKind.Invalid, AIActionRouter.Parse("""{"action":"CreateBaseCommunity","fields":{"name":"Saint Joseph","areaCovered":"North","establishedOn":"2030-01-01"}}""", actions, _today).Kind);
        }

        /// <summary>An edit finds the record by its name, reads it, and sends the complete update body: the changed value, every other value as the portal holds it, and the values the user never sees (state, country, president, status) unchanged; the find field is never sent.</summary>
        [Theory]
        [MemberData(nameof(EditCases))]
        public async Task Update_ComposesTheCompleteBodyFromTheRecord(string code, int id, string name, string detail, string ask, string changed, string value, string carried)
        {
            ArgumentNullException.ThrowIfNull(carried);
            var action = Action(code);
            var portal = new FakePortalApiClient
            {
                Reader = request => request.Route == action.Edit!.ListRoute
                    ? new AIPortalApiResponse { Answered = true, HttpStatus = 200, Data = "{\"items\":[{\"id\":" + id.ToString(CultureInfo.InvariantCulture) + ",\"name\":\"" + name + "\"}],\"totalCount\":1}" }
                    : request.Route == action.Edit.DetailRoute ? new AIPortalApiResponse { Answered = true, HttpStatus = 200, Data = detail } : new AIPortalApiResponse()
            };
            var resolver = new AIActionResolver(portal, ChatTestData.ParishUser(), new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero)), new CapturingLogger<AIActionResolver>());
            var parsed = AIActionRouter.Parse("{\"action\":\"" + code + "\",\"fields\":" + ask + "}", AIActionCatalog.ForPortal(AIChatLimits.ParishPortal), _today);

            Assert.Equal(AIActionParseKind.Request, parsed.Kind);
            var result = await resolver.ResolveAsync(parsed.Request!, AIChatLimits.ParishPortal);

            Assert.NotNull(result.Request);
            Assert.Equal([action.Edit!.ListRoute, action.Edit.DetailRoute], portal.Reads.Select(read => read.Route));
            Assert.Equal(id.ToString(CultureInfo.InvariantCulture), portal.Reads[1].Query.Single(pair => pair.Key == "id").Value);
            using var body = JsonDocument.Parse(AIActionPayload.BuildBody(result.Request.Action, result.Request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value)));
            Assert.Equal(value, body.RootElement.GetProperty(changed).GetString());
            Assert.False(body.RootElement.TryGetProperty(AIActionEdit.FindField, out _));
            Assert.False(body.RootElement.TryGetProperty(AIActionPayload.HeldField, out _));
            foreach (string pair in carried.Split(';'))
            {
                string[] parts = pair.Split('=');
                Assert.Equal(parts[1], body.RootElement.GetProperty(parts[0]).GetRawText());
            }

            Assert.Equal(AIActionPayload.FingerprintJson(JsonNode.Parse(detail)!.AsObject()), result.Request.Fields[AIActionPayload.HeldField]);
        }

        /// <summary>The model may not give a value the server derives (a state, a country, a progress status, an activity flag, a president) and must give the current name.</summary>
        [Theory]
        [InlineData("""{"action":"UpdateMissionParish","fields":{"find":"Saint Mark","countryId":"2"}}""")]
        [InlineData("""{"action":"UpdateProgram","fields":{"find":"Youth Camp","status":"3"}}""")]
        [InlineData("""{"action":"UpdateSurvey","fields":{"find":"Feedback","isActive":"false"}}""")]
        [InlineData("""{"action":"UpdateBaseCommunity","fields":{"find":"Saint Joseph","presidentMemberId":"4"}}""")]
        [InlineData("""{"action":"UpdateBaseCommunity","fields":{"areaCovered":"South side"}}""")]
        public void Update_RefusesDerivedValuesAndNeedsTheCurrentName(string reply)
        {
            Assert.Equal(AIActionParseKind.Invalid, AIActionRouter.Parse(reply, AIActionCatalog.ForPortal(AIChatLimits.ParishPortal), _today).Kind);
        }

        /// <summary>An edit whose record cannot be read (the portal refuses) or whose held text cannot be sent back exactly is never prepared.</summary>
        [Fact]
        public async Task Update_UnreadableOrInexactRecord_Fails()
        {
            var action = Action("UpdateBaseCommunity");
            var parsed = AIActionRouter.Parse("""{"action":"UpdateBaseCommunity","fields":{"find":"Saint Joseph","areaCovered":"South side"}}""", AIActionCatalog.ForPortal(AIChatLimits.ParishPortal), _today);
            string detail = """{"id":4,"name":"Saint Joseph","areaCovered":"North side","establishedOn":"2010-05-01T00:00:00","isActive":true,"presidentMemberId":null,"description":"  Prays   together.  \n\n\n\nTwice."}""";
            var refused = new FakePortalApiClient { Reader = _ => new AIPortalApiResponse { Answered = true, HttpStatus = 500 } };
            var inexact = new FakePortalApiClient
            {
                Reader = request => request.Route == action.Edit!.ListRoute
                    ? new AIPortalApiResponse { Answered = true, HttpStatus = 200, Data = """{"items":[{"id":4,"name":"Saint Joseph"}],"totalCount":1}""" }
                    : new AIPortalApiResponse { Answered = true, HttpStatus = 200, Data = detail }
            };
            var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 10, 9, 0, 0, TimeSpan.Zero));

            Assert.True((await new AIActionResolver(refused, ChatTestData.ParishUser(), time, new CapturingLogger<AIActionResolver>()).ResolveAsync(parsed.Request!, AIChatLimits.ParishPortal)).Failed);
            Assert.True((await new AIActionResolver(inexact, ChatTestData.ParishUser(), time, new CapturingLogger<AIActionResolver>()).ResolveAsync(parsed.Request!, AIChatLimits.ParishPortal)).Failed);
        }
    }
}
