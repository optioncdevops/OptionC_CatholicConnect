namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIAction
{
    /// <summary>
    /// Tests for the further actions of the Diocese portal in <see cref="AIActionCatalog"/> (the institute, program, mission parish, institution, congregation request and notification actions): every entry is allowed, offered by the
    /// right feature and mirrors the real endpoint, DTO and limits of the Diocese API (read from its source files, so a change there is noticed here). The pages that are not in the catalog (circulars, events, news, newsletters,
    /// priests, religious men and women, seminarians, seminaries, staff, parishes, school groups, training) are listed in the catalog file and need lookups, files, a status or an account.
    /// </summary>
    public partial class AIActionCatalogDioceseMoreTests
    {
        /// <summary>What one action must look like: the endpoint, its feature, the body properties it sends, its required fields and the source files of the DTO.</summary>
        /// <param name="Route">The route of the action.</param>
        /// <param name="Method">The HTTP method of the action.</param>
        /// <param name="FeatureId">The menu feature id.</param>
        /// <param name="FeatureName">The member of the portal's DioceseFeature enum.</param>
        /// <param name="ControllerFile">The controller file that holds the class, its feature and the listed actions (under Diocese.API/Controllers).</param>
        /// <param name="ActionFile">The controller file that holds the action method (the class file, or its base class).</param>
        /// <param name="Body">The body properties the action sends (camel case, the names of the DTO).</param>
        /// <param name="Required">The required fields (the find field included).</param>
        /// <param name="DtoFiles">The source files that declare the body properties.</param>
        private sealed record Spec(string Route, AIPortalApiMethod Method, int FeatureId, string FeatureName, string ControllerFile, string ActionFile, string[] Body, string[] Required, string[] DtoFiles);

        private const string DioceseApi = "Services/Diocese/CatholicConnect.Diocese.API/Controllers/";
        private const string DioceseModels = "Services/Diocese/CatholicConnect.Diocese.Infrastructure/Models/Input/";
        private const string DpCommonModels = "Shared/Common/DPCommon/CatholicConnect.DPCommon.Infrastructure/Models/Input/";

        private static readonly Dictionary<string, Spec> _specs = new(StringComparer.Ordinal)
        {
            ["CreateInstitute"] = new("api/v1/Institute/SaveInstitute", AIPortalApiMethod.Post, 12, "Institutes", DioceseApi + "Institute/InstituteController.cs", DioceseApi + "Institute/InstituteController.cs",
                ["code", "name", "manageBy", "isActive"], ["code", "name", "manageBy"], [DioceseModels + "Institute/InstituteDTO.cs"]),
            ["UpdateInstitute"] = new("api/v1/Institute/UpdateInstitute", AIPortalApiMethod.Put, 12, "Institutes", DioceseApi + "Institute/InstituteController.cs", DioceseApi + "Institute/InstituteController.cs",
                ["id", "code", "name", "manageBy", "isActive"], ["id", "find", "isActive"], [DioceseModels + "Institute/InstituteDTO.cs"]),
            ["CreateProgram"] = new("api/v1/Program/SaveProgram", AIPortalApiMethod.Post, 41, "Programs", DioceseApi + "Program/ProgramController.cs", DioceseApi + "Program/ProgramController.cs",
                ["name", "establishedOn", "vision", "mission", "description"], ["name", "establishedOn"], [DioceseModels + "Program/ProgramDTO.cs"]),
            ["UpdateProgram"] = new("api/v1/Program/UpdateProgram", AIPortalApiMethod.Put, 41, "Programs", DioceseApi + "Program/ProgramController.cs", DioceseApi + "Program/ProgramController.cs",
                ["id", "name", "establishedOn", "status", "vision", "mission", "description"], ["id", "find", "status"], [DioceseModels + "Program/ProgramDTO.cs"]),
            ["UpdateMissionParish"] = new("api/v1/MissionParish/UpdateMissionParish", AIPortalApiMethod.Put, 11, "MissionParish", DioceseApi + "MissionParish/MissionParishController.cs", DioceseApi + "MissionParish/MissionParishController.cs",
                ["id", "name", "patron", "startedOn", "establishedOn", "addressLine1", "addressLine2", "city", "stateId", "zipCode", "countryId", "mobile", "landline", "email", "website", "history", "notes", "mainParishId"],
                ["id", "find", "stateId", "countryId", "mainParishId"], [DioceseModels + "MissionParish/MissionParishDTO.cs", DioceseModels + "Parish/ParishDTO.cs"]),
            ["UpdateInstitution"] = new("api/v1/Institution/UpdateInstitution", AIPortalApiMethod.Put, 73, "Institutions", DioceseApi + "Institution/InstitutionController.cs", DioceseApi + "Institution/InstitutionController.cs",
                ["id", "name", "code", "institutionTypeId", "sponsorKind", "locatedInParishId", "catholicRecognitionOn", "establishedOn"], ["id", "find", "institutionTypeId", "sponsorKind"], [DpCommonModels + "Institution/InstitutionDTO.cs"]),
            ["CreateMenCongregationRequest"] = new("api/v1/MenCongregationRequest/SaveRequest", AIPortalApiMethod.Post, 71, "ReligiousMenCongregations", DioceseApi + "Congregation/CongregationControllers.cs", DioceseApi + "Congregation/CongregationRequestControllerBase.cs",
                ["name", "abbreviation", "provinceName", "website", "canonicalRight", "instituteForm", "isClerical", "notes"], ["name", "canonicalRight", "instituteForm", "isClerical"], [DpCommonModels + "CongregationRequest/CongregationRequestDTO.cs"]),
            ["CreateWomenCongregationRequest"] = new("api/v1/WomenCongregationRequest/SaveRequest", AIPortalApiMethod.Post, 72, "ReligiousWomenCongregations", DioceseApi + "Congregation/CongregationControllers.cs", DioceseApi + "Congregation/CongregationRequestControllerBase.cs",
                ["name", "abbreviation", "provinceName", "website", "canonicalRight", "instituteForm", "notes"], ["name", "canonicalRight", "instituteForm"], [DpCommonModels + "CongregationRequest/CongregationRequestDTO.cs"]),
            ["CreateParishNotification"] = new("api/v1/ParishNotification/SaveParishNotification", AIPortalApiMethod.Post, 51, "Notification", DioceseApi + "ParishNotification/ParishNotificationController.cs", DioceseApi + "ParishNotification/ParishNotificationController.cs",
                ["title", "content", "startDate", "endDate", "toAdministrators", "toStaff", "scope"], ["title", "content", "startDate", "endDate", "toAdministrators", "toStaff", "scope"], [DioceseModels + "ParishNotification/ParishNotificationDTO.cs"])
        };

        /// <summary>The codes of the further Diocese actions, one test case each.</summary>
        public static TheoryData<string> Codes
        {
            get
            {
                var data = new TheoryData<string>();
                foreach (string code in _specs.Keys)
                {
                    data.Add(code);
                }

                return data;
            }
        }

        /// <summary>The codes of the edit actions, one test case each.</summary>
        public static TheoryData<string> EditCodes
        {
            get
            {
                var data = new TheoryData<string>();
                foreach (string code in _specs.Where(pair => pair.Value.Method == AIPortalApiMethod.Put).Select(pair => pair.Key))
                {
                    data.Add(code);
                }

                return data;
            }
        }

        /// <summary>The codes of the add actions, one test case each.</summary>
        public static TheoryData<string> AddCodes
        {
            get
            {
                var data = new TheoryData<string>();
                foreach (string code in _specs.Where(pair => pair.Value.Method == AIPortalApiMethod.Post).Select(pair => pair.Key))
                {
                    data.Add(code);
                }

                return data;
            }
        }

        /// <summary>Gets the next declaration of a class or an enum in a source text (the end of the one that is read).</summary>
        [GeneratedRegex(@"\b(?:class|enum) \w+")]
        private static partial Regex DeclarationRegex { get; }

        /// <summary>Gets a member of an enum with its number ("Name = 12").</summary>
        [GeneratedRegex(@"\b\w+\s*=\s*(\d+)")]
        private static partial Regex NumberedMemberRegex { get; }

        /// <summary>Gets the name of a field that holds a status or an active flag.</summary>
        [GeneratedRegex("active|status", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex StatusNameRegex { get; }

        /// <summary>Gets the longest search text a list accepts, in the source of the shared constants.</summary>
        [GeneratedRegex(@"MaxSearchLength\s*=\s*(\d+)")]
        private static partial Regex MaxSearchLengthRegex { get; }

        private static string Backend()
        {
            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", ".."));
        }

        private static string Source(string relativePath)
        {
            return File.ReadAllText(Path.Combine(Backend(), "src", relativePath));
        }

        private static AIActionDefinition Action(string code)
        {
            return AIActionCatalog.Find(AIChatLimits.DiocesePortal, code)!;
        }

        private static AIActionField Field(AIActionDefinition action, string name)
        {
            return action.Fields.Single(field => field.Name == name);
        }

        private static string Body(AIActionField field)
        {
            return field.BodyName ?? field.Name;
        }

        private static int Limit(string source, string className, string name)
        {
            var start = Regex.Match(source, $@"\b(?:class|enum) {className}\b");
            Assert.True(start.Success, $"{className} was not found");
            string body = source[start.Index..];
            var next = DeclarationRegex.Match(body[start.Length..]);
            body = next.Success ? body[..(start.Length + next.Index)] : body;
            return int.Parse(Regex.Match(body, $@"\b{name}\s*=\s*(\d+)").Groups[1].Value, CultureInfo.InvariantCulture);
        }

        /// <summary>Every further Diocese action is in the catalog of the diocese portal, is allowed by the restricted-activity registry, has a unique code and words for the access notice and the model.</summary>
        [Theory]
        [MemberData(nameof(Codes))]
        public void Action_IsOfferedAllowedAndDescribed(string code)
        {
            var action = Action(code);

            Assert.NotNull(action);
            Assert.True(AIRestrictedActivity.IsActionAllowed(action));
            Assert.Contains(AIActionCatalog.ForPortal("diocese"), item => item.Code == code);
            Assert.Equal(1, AIActionCatalog.All.Count(item => item.Portal == AIChatLimits.DiocesePortal && item.Code == code));
            Assert.NotEmpty(action.Nouns);
            Assert.All(action.Nouns, noun => Assert.Equal(noun.ToLowerInvariant(), noun));
            Assert.False(string.IsNullOrWhiteSpace(action.PageTitle));
            Assert.False(string.IsNullOrWhiteSpace(action.Description));
            Assert.DoesNotContain('\n', action.Description);
            Assert.EndsWith(".", action.Description, StringComparison.Ordinal);
            Assert.Contains(action.Fields, field => field.Name == action.TitleField);
        }

        /// <summary>The codes of the diocese portal are unique and every feature of the further actions is one of the portal's own features.</summary>
        [Fact]
        public void Catalog_DioceseCodesAreUniqueAndFeaturesAreThePortalsOwn()
        {
            var diocese = AIActionCatalog.ForPortal("diocese");
            string features = Source("Services/Diocese/CatholicConnect.Diocese.Application/Constants/DioceseFeature.cs");
            var ownIds = NumberedMemberRegex.Matches(features).Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)).ToList();

            Assert.Equal(diocese.Count, diocese.Select(action => action.Code).Distinct().Count());
            Assert.Equal(_specs.Count, _specs.Keys.Count(code => diocese.Any(action => action.Code == code)));
            Assert.All(diocese, action => Assert.Contains(action.FeatureId, ownIds));
            Assert.All(AIActionCatalog.FeatureIdsFor("diocese"), id => Assert.Contains(id, ownIds));
        }

        /// <summary>The feature ids of the further actions are the ones of the portal's own feature list (DioceseFeature).</summary>
        [Fact]
        public void FeatureIds_AreThoseOfThePortalsOwnList()
        {
            string diocese = Source("Services/Diocese/CatholicConnect.Diocese.Application/Constants/DioceseFeature.cs");

            Assert.Matches($@"\bMissionParish\s*=\s*{AIActionFeatureIds.Diocese.MissionParish}\b", diocese);
            Assert.Matches($@"\bInstitutes\s*=\s*{AIActionFeatureIds.Diocese.Institutes}\b", diocese);
            Assert.Matches($@"\bPrograms\s*=\s*{AIActionFeatureIds.Diocese.Programs}\b", diocese);
            Assert.Matches($@"\bNotification\s*=\s*{AIActionFeatureIds.Diocese.Notifications}\b", diocese);
            Assert.Matches($@"\bReligiousMenCongregations\s*=\s*{AIActionFeatureIds.Diocese.ReligiousMenCongregations}\b", diocese);
            Assert.Matches($@"\bReligiousWomenCongregations\s*=\s*{AIActionFeatureIds.Diocese.ReligiousWomenCongregations}\b", diocese);
            Assert.Matches($@"\bInstitutions\s*=\s*{AIActionFeatureIds.Diocese.Institutions}\b", diocese);
        }

        /// <summary>Each action goes to the real endpoint: the route is the controller and action of the portal, the method is the action's HTTP verb, the controller is guarded by the feature of the entry and the entry's feature id is that feature's number.</summary>
        [Theory]
        [MemberData(nameof(Codes))]
        public void Route_IsARealEndpointGuardedByTheFeature(string code)
        {
            var action = Action(code);
            var spec = _specs[code];
            string[] parts = spec.Route.Split('/');
            string controller = parts[2];
            string name = parts[3];
            string verb = spec.Method == AIPortalApiMethod.Post ? "HttpPost" : "HttpPut";
            string features = Source("Services/Diocese/CatholicConnect.Diocese.Application/Constants/DioceseFeature.cs");

            Assert.Equal(spec.Route, action.Route);
            Assert.Equal(spec.Method, action.Method);
            Assert.Equal(spec.FeatureId, action.FeatureId);
            Assert.Matches($@"\b{spec.FeatureName}\s*=\s*{spec.FeatureId}\b", features);
            Assert.Matches($@"\[FeatureAccess\(DioceseFeature\.{spec.FeatureName}\)\](?:(?!class )[\s\S])*?class {controller}Controller\(", Source(spec.ControllerFile));
            Assert.Matches($@"\[{verb}\]\s*\[ActionName\(ApiActionName\.Diocese\.{name}\)\]", Source(spec.ActionFile));
        }

        /// <summary>The fields an action sends are exactly the body properties of the real DTO (by the DTO's names), the required fields are the ones the validator requires, and every body property is declared in the DTO source.</summary>
        [Theory]
        [MemberData(nameof(Codes))]
        public void Fields_AreTheBodyPropertiesOfTheRealDto(string code)
        {
            var action = Action(code);
            var spec = _specs[code];
            string dto = string.Concat(spec.DtoFiles.Select(Source));

            Assert.Equal(spec.Body.Order(StringComparer.Ordinal), action.Fields.Where(field => !field.NotSent).Select(Body).Order(StringComparer.Ordinal));
            Assert.Equal(spec.Required.Order(StringComparer.Ordinal), action.Fields.Where(field => field.Required).Select(field => field.Name).Order(StringComparer.Ordinal));
            Assert.All(spec.Body, property => Assert.Contains($" {char.ToUpperInvariant(property[0])}{property[1..]} {{ get; set; }}", dto, StringComparison.Ordinal));
            Assert.Equal(action.Fields.Count, action.Fields.Select(field => field.Name).Distinct().Count());
            Assert.All(action.Fields, field => Assert.Matches("^[a-z][A-Za-z]*$", field.Name));
        }

        /// <summary>An add action is a POST with a form the user can fill in: no lookup, no members, no derived value, no edit; nothing the real endpoint needs that the form cannot give.</summary>
        [Theory]
        [MemberData(nameof(AddCodes))]
        public void AddAction_IsAPostWithAForm(string code)
        {
            var action = Action(code);

            Assert.Equal(AIPortalApiMethod.Post, action.Method);
            Assert.True(action.HasForm());
            Assert.Null(action.Edit);
            Assert.Null(action.Lookup);
            Assert.Null(action.GetMembersField());
            Assert.DoesNotContain(action.Fields, field => field.Derived || field.NotSent);
            Assert.Matches("/Save[A-Za-z]+$", action.Route);
            Assert.StartsWith("New ", action.Title, StringComparison.Ordinal);
        }

        /// <summary>An edit action is a PUT of the whole record: it finds the record by name in the portal's own list, reads it, keeps the id and the fingerprint (held) derived and hidden, and carries every body value the user is not asked for.</summary>
        [Theory]
        [MemberData(nameof(EditCodes))]
        public void EditAction_IsAPutThatFindsReadsAndCarriesTheRecord(string code)
        {
            var action = Action(code);
            string controllerSource = Source(_specs[code].ControllerFile);
            string list = action.Edit!.ListRoute.Split('/')[3];
            string detail = action.Edit.DetailRoute.Split('/')[3];

            Assert.Equal(AIPortalApiMethod.Put, action.Method);
            Assert.False(action.HasForm());
            Assert.Null(action.Lookup);
            Assert.Matches("/Update[A-Za-z]+$", action.Route);
            Assert.StartsWith("Change ", action.Title, StringComparison.Ordinal);
            Assert.Equal(AIActionEdit.FindField, action.TitleField);
            Assert.Matches($@"\[HttpGet\]\s*\[ActionName\(ApiActionName\.Diocese\.{list}\)\]", controllerSource);
            Assert.Matches($@"\[HttpGet\]\s*\[ActionName\(ApiActionName\.Diocese\.{detail}\)\]", controllerSource);
            Assert.StartsWith(action.Route.Split('/')[2], action.Edit.ListRoute["api/v1/".Length..], StringComparison.Ordinal);
            Assert.StartsWith(action.Route.Split('/')[2], action.Edit.DetailRoute["api/v1/".Length..], StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(action.Edit.Noun));

            var id = Field(action, AIActionEdit.IdField);
            Assert.True(id is { Derived: true, Required: true, CardHidden: true, Type: AIActionFieldType.Number, Min: 1 });
            var find = Field(action, AIActionEdit.FindField);
            Assert.True(find is { NotSent: true, Required: true, Type: AIActionFieldType.Text });
            Assert.True(find.MaxLength is > 0 and <= Constant.Paging.MaxSearchLength);
            var held = Field(action, AIActionPayload.HeldField);
            Assert.True(held is { Derived: true, CardHidden: true, NotSent: true });
            Assert.All(action.Fields.Where(field => field.Required && field.Name != AIActionEdit.FindField), field => Assert.True(field.Derived && field.CardHidden));
            Assert.DoesNotContain(action.Fields, field => field.Type is AIActionFieldType.Choice or AIActionFieldType.Members);
            Assert.Contains(action.Fields, field => !field.Derived && !field.NotSent);
        }

        /// <summary>A status or active flag can never be set by the chat: on an add it is true only, on an edit it is a derived value the server copies back; nothing is named like a password, secret or permission.</summary>
        [Theory]
        [MemberData(nameof(Codes))]
        public void StatusFlags_AreTrueOnlyOrDerived(string code)
        {
            var action = Action(code);

            Assert.All(action.Fields.Where(field => StatusNameRegex.IsMatch(field.Name)), field => Assert.True(field.Derived || field is { Type: AIActionFieldType.Bool, TrueOnly: true }));
            Assert.All(action.Fields, field => Assert.DoesNotMatch("password|token|otp|secret|permission|owner|approved|deleted|archived|blocked|locked", field.Name));
        }

        /// <summary>The institute actions mirror the Diocese institute DTO and limits: code 15, name 250 without digits, the two managers, and a new institute is always Active.</summary>
        [Fact]
        public void Institute_MirrorsTheInstituteLimits()
        {
            string limits = Source("Services/Diocese/CatholicConnect.Diocese.Infrastructure/Constants/DioceseLimits.cs");
            var create = Action("CreateInstitute");
            var update = Action("UpdateInstitute");

            Assert.Equal(Limit(limits, "InstituteLimits", "CodeMaxLength"), Field(create, "code").MaxLength);
            Assert.Equal(Limit(limits, "InstituteLimits", "CodeMaxLength"), Field(update, "code").MaxLength);
            Assert.Equal(Limit(limits, "InstituteLimits", "NameMaxLength"), Field(create, "name").MaxLength);
            Assert.Equal(Limit(limits, "InstituteLimits", "NameMaxLength"), Field(update, "name").MaxLength);
            Assert.Contains($"NamePattern = @\"{Field(create, "name").Pattern}\"", limits, StringComparison.Ordinal);
            Assert.Equal(Field(create, "name").Pattern, Field(update, "name").Pattern);
            Assert.Equal([("Men", Limit(limits, "InstituteLimits", "ManageByMen")), ("Women", Limit(limits, "InstituteLimits", "ManageByWomen"))], Field(create, "manageBy").Options.Select(option => (option.Label, option.Value)));
            Assert.Equal(Limit(limits, "InstituteLimits", "ManageByMen"), Field(update, "manageBy").Min);
            Assert.Equal(Limit(limits, "InstituteLimits", "ManageByWomen"), Field(update, "manageBy").Max);
            Assert.True(Field(create, "isActive").TrueOnly);
            Assert.Equal("true", Field(create, "isActive").DefaultValue);
        }

        /// <summary>The program actions mirror the Diocese program limits: name 100, texts 500, the establishment date not in the future, and a status of 1 to 3 that an edit only copies back.</summary>
        [Fact]
        public void Program_MirrorsTheProgramLimits()
        {
            string limits = Source("Services/Diocese/CatholicConnect.Diocese.Infrastructure/Constants/ProgramLimits.cs");
            string validator = Source("Services/Diocese/CatholicConnect.Diocese.API/Validators/Program/ProgramValidators.cs");
            var create = Action("CreateProgram");
            var update = Action("UpdateProgram");

            Assert.Equal(Limit(limits, "ProgramLimits", "NameMaxLength"), Field(create, "name").MaxLength);
            Assert.Equal(Limit(limits, "ProgramLimits", "NameMaxLength"), Field(update, "name").MaxLength);
            foreach (string name in (string[])["vision", "mission", "description"])
            {
                Assert.Equal(Limit(limits, "ProgramLimits", "TextMaxLength"), Field(create, name).MaxLength);
                Assert.Equal(Limit(limits, "ProgramLimits", "TextMaxLength"), Field(update, name).MaxLength);
            }

            Assert.True(Field(create, "establishedOn").NotInFuture);
            Assert.True(Field(update, "establishedOn").NotInFuture);
            Assert.Equal(Limit(limits, "ProgramLimits", "StatusMin"), Field(update, "status").Min);
            Assert.Equal(Limit(limits, "ProgramLimits", "StatusMax"), Field(update, "status").Max);
            Assert.Contains("Must(date => date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date)", validator, StringComparison.Ordinal);
            Assert.DoesNotContain(create.Fields, field => field.Name == "status");
        }

        /// <summary>The mission parish edit mirrors the Diocese parish place validator and limits (name and patron 250, address 255, city 100, zip, phone, e-mail, website), keeps the dates in order and carries the state, the country, the parish and the long texts back unchanged.</summary>
        [Fact]
        public void MissionParish_MirrorsThePlaceLimits()
        {
            string limits = Source("Services/Diocese/CatholicConnect.Diocese.Infrastructure/Constants/DioceseLimits.cs");
            string validator = Source("Services/Diocese/CatholicConnect.Diocese.API/Validators/Parish/ParishValidators.cs");
            var update = Action("UpdateMissionParish");
            int name = Limit(limits, "ParishLimits", "NameMaxLength");
            int text = Limit(limits, "ParishLimits", "TextMaxLength");

            Assert.Equal(name, Field(update, "name").MaxLength);
            Assert.Equal(name, Field(update, "patron").MaxLength);
            Assert.Equal(text, Field(update, "addressLineOne").MaxLength);
            Assert.Equal(text, Field(update, "addressLineTwo").MaxLength);
            Assert.Equal("addressLine1", Field(update, "addressLineOne").BodyName);
            Assert.Equal("addressLine2", Field(update, "addressLineTwo").BodyName);
            Assert.Equal(Limit(limits, "ParishLimits", "CityMaxLength"), Field(update, "city").MaxLength);
            Assert.Equal(Limit(limits, "ParishLimits", "ZipCodeMaxLength"), Field(update, "zipCode").MaxLength);
            Assert.Equal(Limit(limits, "ParishLimits", "PhoneMaxLength"), Field(update, "mobile").MaxLength);
            Assert.Equal(Limit(limits, "ParishLimits", "PhoneMaxLength"), Field(update, "landline").MaxLength);
            Assert.Equal(text, Field(update, "email").MaxLength);
            Assert.Equal(text, Field(update, "website").MaxLength);
            Assert.Contains($"ZipCodePattern = @\"{Field(update, "zipCode").Pattern}\"", limits, StringComparison.Ordinal);
            Assert.Contains($"PhonePattern = @\"{Field(update, "mobile").Pattern}\"", limits, StringComparison.Ordinal);
            Assert.Equal(Field(update, "mobile").Pattern, Field(update, "landline").Pattern);
            Assert.True(Field(update, "startedOn").NotInFuture);
            Assert.True(Field(update, "establishedOn").NotInFuture);
            Assert.Equal(("establishedOn", "startedOn"), (update.DateOrders.Single().Later, update.DateOrders.Single().Earlier));
            Assert.Contains("RuleFor(input => input.EstablishedOn).GreaterThanOrEqualTo(input => input.StartedOn)", validator, StringComparison.Ordinal);
            string[] carried = ["stateId", "countryId", "mainParishId", "history", "notes"];
            Assert.All(carried, field => Assert.True(Field(update, field) is { Derived: true, CardHidden: true }));
        }

        /// <summary>The institution edit mirrors the shared institution limits (name 200, code 20, dates not in the future) and carries the type, the owner kind and the parish back unchanged.</summary>
        [Fact]
        public void Institution_MirrorsTheInstitutionLimits()
        {
            string limits = Source("Shared/Common/DPCommon/CatholicConnect.DPCommon.Infrastructure/Constants/InstitutionRegisterLimits.cs");
            string validator = Source("Shared/Common/DPCommon/CatholicConnect.DPCommon.Application/Validators/Institution/InstitutionValidators.cs");
            var update = Action("UpdateInstitution");

            Assert.Equal(Limit(limits, "InstitutionRegisterLimits", "NameMaxLength"), Field(update, "name").MaxLength);
            Assert.Equal(Limit(limits, "InstitutionRegisterLimits", "CodeMaxLength"), Field(update, "code").MaxLength);
            Assert.True(Field(update, "establishedOn").NotInFuture);
            Assert.True(Field(update, "catholicRecognitionOn").NotInFuture);
            string[] carried = ["institutionTypeId", "sponsorKind", "locatedInParishId"];
            Assert.All(carried, field => Assert.True(Field(update, field) is { Derived: true, CardHidden: true, Type: AIActionFieldType.Number }));
            Assert.Contains("InstitutionEstablishedOnInFuture", validator, StringComparison.Ordinal);
            Assert.Contains("InstitutionRecognitionOnInFuture", validator, StringComparison.Ordinal);
            Assert.Contains("RuleFor(input => input.Id).GreaterThan(0)", validator, StringComparison.Ordinal);
        }

        /// <summary>The congregation request actions mirror the shared request DTO and limits: the name, abbreviation, province, website and notes, the canonical right and the institute form with the values of their enums, and clerical or lay for men only.</summary>
        [Fact]
        public void CongregationRequest_MirrorsTheRequestLimitsAndEnums()
        {
            string limits = Source("Shared/Common/DPCommon/CatholicConnect.DPCommon.Infrastructure/Constants/CongregationLimits.cs");
            string service = Source("Shared/Common/DPCommon/CatholicConnect.DPCommon.Application/Services/CongregationRequest/CongregationRequestService.cs");
            var men = Action("CreateMenCongregationRequest");
            var women = Action("CreateWomenCongregationRequest");

            AIActionDefinition[] actions = [men, women];
            foreach (var action in actions)
            {
                Assert.Equal(Limit(limits, "CongregationLimits", "NameMaxLength"), Field(action, "name").MaxLength);
                Assert.Equal(Limit(limits, "CongregationLimits", "AbbreviationMaxLength"), Field(action, "abbreviation").MaxLength);
                Assert.Equal(Limit(limits, "CongregationLimits", "ProvinceNameMaxLength"), Field(action, "provinceName").MaxLength);
                Assert.Equal(Limit(limits, "CongregationLimits", "WebsiteMaxLength"), Field(action, "website").MaxLength);
                Assert.Equal(Limit(limits, "CongregationLimits", "RequestNotesMaxLength"), Field(action, "notes").MaxLength);
                Assert.Equal([("Pontifical", Limit(limits, "CongregationCanonicalRight", "Pontifical")), ("Diocesan", Limit(limits, "CongregationCanonicalRight", "Diocesan"))], Field(action, "canonicalRight").Options.Select(option => (option.Label, option.Value)));
                Assert.Equal([("Religious Institute", Limit(limits, "CongregationInstituteForm", "ReligiousInstitute")), ("Society Of Apostolic Life", Limit(limits, "CongregationInstituteForm", "SocietyOfApostolicLife"))], Field(action, "instituteForm").Options.Select(option => (option.Label, option.Value)));
            }

            Assert.Contains(men.Fields, field => field.Name == "isClerical" && field is { Type: AIActionFieldType.Bool, Required: true });
            Assert.DoesNotContain(women.Fields, field => field.Name == "isClerical");
            Assert.Contains("type == CongregationType.Men && input.IsClerical is null", service, StringComparison.Ordinal);
            Assert.Contains("type == CongregationType.Women && input.IsClerical is not null", service, StringComparison.Ordinal);
        }

        /// <summary>The notification action mirrors the Diocese parish notification DTO and limits (title 100, text 2000, two dates in order, at least one recipient group) and offers only the every-parish scope, which needs no ids.</summary>
        [Fact]
        public void ParishNotification_MirrorsTheNotificationLimits()
        {
            string limits = Source("Services/Diocese/CatholicConnect.Diocese.Infrastructure/Constants/ParishNotificationLimits.cs");
            string scope = Source("Services/Diocese/CatholicConnect.Diocese.Infrastructure/Constants/ParishNotificationScope.cs");
            string validator = Source("Services/Diocese/CatholicConnect.Diocese.API/Validators/ParishNotification/ParishNotificationValidators.cs");
            var action = Action("CreateParishNotification");

            Assert.Equal(Limit(limits, "ParishNotificationLimits", "TitleMaxLength"), Field(action, "title").MaxLength);
            Assert.Equal(Limit(limits, "ParishNotificationLimits", "ContentMaxLength"), Field(action, "content").MaxLength);
            Assert.False(Field(action, "content").SendAsRichText);
            Assert.Equal(("endDate", "startDate"), (action.DateOrders.Single().Later, action.DateOrders.Single().Earlier));
            Assert.Contains("toStaff || input.ToAdministrators", validator, StringComparison.Ordinal);
            var scopeField = Field(action, "scope");
            Assert.Equal([("Every Parish", Limit(scope, "ParishNotificationScope", "EveryParish"))], scopeField.Options.Select(option => (option.Label, option.Value)));
            Assert.Equal("Every Parish", scopeField.DefaultValue);
            Assert.DoesNotContain(action.Fields, field => field.Name is "vicariateId" or "parishIds");
        }

        /// <summary>The lists the edit actions search by name accept the longest name the find field allows: the search text of a portal list is at most 100 characters.</summary>
        [Fact]
        public void Find_FitsTheSearchLengthOfTheLists()
        {
            string constants = Source("Shared/CatholicConnect.Unified/Constant.cs");

            Assert.Equal(Constant.Paging.MaxSearchLength, int.Parse(MaxSearchLengthRegex.Match(constants).Groups[1].Value, CultureInfo.InvariantCulture));
            Assert.All(_specs.Where(pair => pair.Value.Method == AIPortalApiMethod.Put).Select(pair => Action(pair.Key)), action => Assert.True(Field(action, AIActionEdit.FindField).MaxLength <= Constant.Paging.MaxSearchLength));
        }

        /// <summary>The features of the further actions open them: an action is offered with the Read/Write right of its feature only, and the portal's list of features now holds them.</summary>
        [Fact]
        public void Offered_FollowsTheFeatureOfEachAction()
        {
            Assert.Equal(["CreateInstitute", "UpdateInstitute"], AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [AIActionFeatureIds.Diocese.Institutes]).Select(action => action.Code).Order(StringComparer.Ordinal));
            Assert.Equal(["CreateProgram", "UpdateProgram"], AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [AIActionFeatureIds.Diocese.Programs]).Select(action => action.Code).Order(StringComparer.Ordinal));
            Assert.Equal(["UpdateMissionParish"], AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [AIActionFeatureIds.Diocese.MissionParish]).Select(action => action.Code));
            Assert.Equal(["UpdateInstitution"], AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [AIActionFeatureIds.Diocese.Institutions]).Select(action => action.Code));
            Assert.Equal(["CreateMenCongregationRequest"], AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [AIActionFeatureIds.Diocese.ReligiousMenCongregations]).Select(action => action.Code));
            Assert.Equal(["CreateWomenCongregationRequest"], AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [AIActionFeatureIds.Diocese.ReligiousWomenCongregations]).Select(action => action.Code));
            Assert.Equal(["CreateParishNotification"], AIActionCatalog.Offered(AIChatLimits.DiocesePortal, [AIActionFeatureIds.Diocese.Notifications]).Select(action => action.Code));
            int[] ids = [11, 12, 41, 51, 71, 72, 73];
            Assert.All(ids, id => Assert.Contains(id, AIActionCatalog.FeatureIdsFor(AIChatLimits.DiocesePortal)));
        }
    }
}
