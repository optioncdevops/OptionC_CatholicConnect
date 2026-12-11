namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The further add and edit actions of the Parish portal (every page except the sacrament registers, member and family records, report builders and the store).
    /// </summary>
    public static partial class AIActionCatalog
    {
        /// <summary>The pattern of a phone number of the Parish API (<c>ProfileLimits.PhonePattern</c> and at least ten digits, <c>ProfileLimits.PhoneMinDigits</c>).</summary>
        private const string ParishMorePhonePattern = @"^(?=(?:\D*\d){10})[0-9+()\-.\s]+$";

        /// <summary>The pattern of an e-mail address the chat accepts (the Parish API checks it again).</summary>
        private const string ParishMoreEmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

        /// <summary>The pattern of a web address of the Parish API (an absolute http or https address).</summary>
        private const string ParishMoreWebsitePattern = @"^https?://\S+$";

        /// <summary>The pattern of a time of day of the worship planner as the Parish API reads it (<c>HH:mm:ss</c>, seconds zero).</summary>
        private const string ParishMoreTimePattern = @"^([01]\d|2[0-3]):[0-5]\d:00$";

        /// <summary>
        /// The further actions of the Parish portal. An expression-bodied property (not a field), so it is read when <see cref="All"/> is built and never depends on the order of the static fields of the other files.
        /// </summary>
        private static IReadOnlyList<AIActionDefinition> ParishMore =>
        [
            new()
            {
                Code = "CreateBaseCommunity",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Base Community",
                Description = "Creates a base community of the parish (a name, the area it covers, the establishment date and an optional description). It adds no families.",
                Route = "api/v1/BaseCommunity/SaveBaseCommunity",
                FeatureId = AIActionFeatureIds.Parish.BaseCommunities,
                PageTitle = "Base Community",
                Nouns = ["base", "base community", "base communities", "comunidad de base", "comunidades de base"],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "name", Label = "Base Community Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "areaCovered", Label = "Area Covered", Type = AIActionFieldType.Text, Required = true, MaxLength = 250 },
                    new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, Required = true, NotInFuture = true },
                    new() { Name = "isActive", Label = "Status", Type = AIActionFieldType.Bool, TrueOnly = true, TrueLabel = "Active", FalseLabel = "Inactive", DefaultValue = "true" },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true }
                ]
            },
            new()
            {
                Code = "UpdateBaseCommunity",
                Portal = AIChatLimits.ParishPortal,
                Title = "Change Base Community",
                Description = "Changes values of an EXISTING base community. Give find (its current name) and ONLY the fields that change; the server keeps every other value. It does not change the president.",
                Route = "api/v1/BaseCommunity/UpdateBaseCommunity",
                Method = AIPortalApiMethod.Put,
                FeatureId = AIActionFeatureIds.Parish.BaseCommunities,
                PageTitle = "Base Community",
                Nouns = ["base", "base community", "base communities", "comunidad de base", "comunidades de base"],
                TitleField = AIActionEdit.FindField,
                Edit = new AIActionEdit { ListRoute = "api/v1/BaseCommunity/GetBaseCommunities", DetailRoute = "api/v1/BaseCommunity/GetBaseCommunity", Noun = "base community" },
                Fields =
                [
                    new() { Name = AIActionEdit.IdField, Label = "Base Community Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionEdit.FindField, Label = "Base Community", Type = AIActionFieldType.Text, Required = true, MaxLength = 100, NotSent = true },
                    new() { Name = "name", Label = "New Name", Type = AIActionFieldType.Text, MaxLength = 100 },
                    new() { Name = "areaCovered", Label = "Area Covered", Type = AIActionFieldType.Text, MaxLength = 250 },
                    new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, NotInFuture = true },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "isActive", Label = "Status", Type = AIActionFieldType.Bool, Required = true, Derived = true, CardHidden = true, TrueLabel = "Active", FalseLabel = "Inactive" },
                    new() { Name = "presidentMemberId", Label = "President", Type = AIActionFieldType.Number, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionPayload.HeldField, Label = "Held", Type = AIActionFieldType.Text, Derived = true, CardHidden = true, NotSent = true, MaxLength = 64 }
                ]
            },
            new()
            {
                Code = "CreateProgram",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Program",
                Description = "Creates a program of the parish (a name, the establishment date and optional vision, mission and description). It starts as Pending.",
                Route = "api/v1/ParishProgram/SaveProgram",
                FeatureId = AIActionFeatureIds.Parish.Programs,
                PageTitle = "Programs",
                Nouns = ["program", "programs", "programa", "programas"],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "name", Label = "Program Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "vision", Label = "Vision", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "mission", Label = "Mission", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true }
                ]
            },
            new()
            {
                Code = "UpdateProgram",
                Portal = AIChatLimits.ParishPortal,
                Title = "Change Program",
                Description = "Changes values of an EXISTING program. Give find (its current name) and ONLY the fields that change; the server keeps every other value, including its progress status.",
                Route = "api/v1/ParishProgram/UpdateProgram",
                Method = AIPortalApiMethod.Put,
                FeatureId = AIActionFeatureIds.Parish.Programs,
                PageTitle = "Programs",
                Nouns = ["program", "programs", "programa", "programas"],
                TitleField = AIActionEdit.FindField,
                Edit = new AIActionEdit { ListRoute = "api/v1/ParishProgram/GetPrograms", DetailRoute = "api/v1/ParishProgram/GetProgram", Noun = "program" },
                Fields =
                [
                    new() { Name = AIActionEdit.IdField, Label = "Program Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionEdit.FindField, Label = "Program", Type = AIActionFieldType.Text, Required = true, MaxLength = 100, NotSent = true },
                    new() { Name = "name", Label = "New Name", Type = AIActionFieldType.Text, MaxLength = 100 },
                    new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date },
                    new() { Name = "vision", Label = "Vision", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "mission", Label = "Mission", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "status", Label = "Progress", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = 3 },
                    new() { Name = AIActionPayload.HeldField, Label = "Held", Type = AIActionFieldType.Text, Derived = true, CardHidden = true, NotSent = true, MaxLength = 64 }
                ]
            },
            new()
            {
                Code = "CreateSurvey",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Survey",
                Description = "Creates a survey of the parish (a name and an optional description). It adds no questions: the user adds them on the page.",
                Route = "api/v1/Survey/SaveSurvey",
                FeatureId = AIActionFeatureIds.Parish.Surveys,
                PageTitle = "Survey",
                Nouns = ["survey", "surveys", "encuesta", "encuestas"],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "name", Label = "Survey Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "isActive", Label = "Status", Type = AIActionFieldType.Bool, TrueOnly = true, TrueLabel = "Active", FalseLabel = "Inactive", DefaultValue = "true" }
                ]
            },
            new()
            {
                Code = "UpdateSurvey",
                Portal = AIChatLimits.ParishPortal,
                Title = "Change Survey",
                Description = "Changes values of an EXISTING survey. Give find (its current name) and ONLY the fields that change; the server keeps every other value. It does not change the questions.",
                Route = "api/v1/Survey/UpdateSurvey",
                Method = AIPortalApiMethod.Put,
                FeatureId = AIActionFeatureIds.Parish.Surveys,
                PageTitle = "Survey",
                Nouns = ["survey", "surveys", "encuesta", "encuestas"],
                TitleField = AIActionEdit.FindField,
                Edit = new AIActionEdit { ListRoute = "api/v1/Survey/GetSurveys", DetailRoute = "api/v1/Survey/GetSurvey", Noun = "survey" },
                Fields =
                [
                    new() { Name = AIActionEdit.IdField, Label = "Survey Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionEdit.FindField, Label = "Survey", Type = AIActionFieldType.Text, Required = true, MaxLength = 100, NotSent = true },
                    new() { Name = "name", Label = "New Name", Type = AIActionFieldType.Text, MaxLength = 100 },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "isActive", Label = "Status", Type = AIActionFieldType.Bool, Required = true, Derived = true, CardHidden = true, TrueLabel = "Active", FalseLabel = "Inactive" },
                    new() { Name = AIActionPayload.HeldField, Label = "Held", Type = AIActionFieldType.Text, Derived = true, CardHidden = true, NotSent = true, MaxLength = 64 }
                ]
            },
            new()
            {
                Code = "UpdateMissionParish",
                Portal = AIChatLimits.ParishPortal,
                Title = "Change Mission Parish",
                Description = "Changes values of an EXISTING mission parish. Give find (its current name) and ONLY the fields that change; the server keeps every other value, including its state and country.",
                Route = "api/v1/MissionParish/UpdateMissionParish",
                Method = AIPortalApiMethod.Put,
                FeatureId = AIActionFeatureIds.Parish.MissionParishes,
                PageTitle = "Mission Parishes",
                Nouns = ["mission parish", "mission parishes", "parroquia misionera", "parroquias misioneras"],
                TitleField = AIActionEdit.FindField,
                DateOrders = [new() { Later = "establishedOn", Earlier = "startedOn" }],
                Edit = new AIActionEdit { ListRoute = "api/v1/MissionParish/GetMissionParishes", DetailRoute = "api/v1/MissionParish/GetMissionParish", Noun = "mission parish" },
                Fields =
                [
                    new() { Name = AIActionEdit.IdField, Label = "Mission Parish Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionEdit.FindField, Label = "Mission Parish", Type = AIActionFieldType.Text, Required = true, MaxLength = 100, NotSent = true },
                    new() { Name = "name", Label = "New Name", Type = AIActionFieldType.Text, MaxLength = 250 },
                    new() { Name = "patron", Label = "Patron", Type = AIActionFieldType.Text, MaxLength = 250 },
                    new() { Name = "startedOn", Label = "Start Date", Type = AIActionFieldType.Date, NotInFuture = true },
                    new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, NotInFuture = true },
                    new() { Name = "addressLineOne", BodyName = "addressLine1", Label = "Address Line 1", Type = AIActionFieldType.Text, MaxLength = 255 },
                    new() { Name = "addressLineTwo", BodyName = "addressLine2", Label = "Address Line 2", Type = AIActionFieldType.Text, MaxLength = 255 },
                    new() { Name = "city", Label = "City", Type = AIActionFieldType.Text, MaxLength = 100 },
                    new() { Name = "zipCode", Label = "Zip Code", Type = AIActionFieldType.Text, MaxLength = 10 },
                    new() { Name = "mobile", Label = "Mobile", Type = AIActionFieldType.Text, MaxLength = 20, Pattern = ParishMorePhonePattern, PatternHint = "(999) 999-9999" },
                    new() { Name = "landline", Label = "Landline", Type = AIActionFieldType.Text, MaxLength = 20, Pattern = ParishMorePhonePattern, PatternHint = "(999) 999-9999" },
                    new() { Name = "email", Label = "Email", Type = AIActionFieldType.Text, MaxLength = 255, Pattern = ParishMoreEmailPattern, PatternHint = "name@example.org" },
                    new() { Name = "website", Label = "Website", Type = AIActionFieldType.Text, MaxLength = 255, Pattern = ParishMoreWebsitePattern, PatternHint = "https://example.org" },
                    new() { Name = "history", Label = "History", Type = AIActionFieldType.Text, MaxLength = 20000, MultiLine = true },
                    new() { Name = "notes", Label = "Notes", Type = AIActionFieldType.Text, MaxLength = 4000, MultiLine = true },
                    new() { Name = "stateId", Label = "State", Type = AIActionFieldType.Number, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "countryId", Label = "Country", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionPayload.HeldField, Label = "Held", Type = AIActionFieldType.Text, Derived = true, CardHidden = true, NotSent = true, MaxLength = 64 }
                ]
            },
            new()
            {
                Code = "CreateDailyReading",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Daily Reading",
                Description = "Adds a daily reading of the parish (a title, the date, the book, the verse, an optional reference and the text).",
                Route = "api/v1/DailyReading/SaveDailyReading",
                FeatureId = AIActionFeatureIds.Parish.DailyReadings,
                PageTitle = "Daily Reading",
                Nouns = ["reading", "readings", "lectura", "lecturas"],
                TitleField = "title",
                Fields =
                [
                    new() { Name = "title", Label = "Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 50 },
                    new() { Name = "readingDate", Label = "Date Of Reading", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "bookName", Label = "Book Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 50 },
                    new() { Name = "bibleVerse", Label = "Bible Verse", Type = AIActionFieldType.Text, Required = true, MaxLength = 15 },
                    new() { Name = "reference", Label = "Reference", Type = AIActionFieldType.Text, MaxLength = 50 },
                    new() { Name = "content", Label = "Content", Type = AIActionFieldType.Text, Required = true, MaxLength = 20000, MultiLine = true }
                ]
            },
            new()
            {
                Code = "CreateWorshipService",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Worship Service",
                Description = "Creates a worship service of the parish (a title, the date, the start and end time, the place and an optional memo). It adds no items or teams.",
                Route = "api/v1/WorshipService/SaveWorshipService",
                FeatureId = AIActionFeatureIds.Parish.WorshipServices,
                PageTitle = "Worship Services",
                Nouns = ["worship service", "worship services", "servicio de culto", "servicios de culto"],
                TitleField = "title",
                Fields =
                [
                    new() { Name = "title", Label = "Service Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 50 },
                    new() { Name = "serviceDate", Label = "Service Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "startsAt", Label = "Start Time", Type = AIActionFieldType.Text, Required = true, MaxLength = 8, Pattern = ParishMoreTimePattern, PatternHint = "HH:mm:00, 24-hour (09:30:00)" },
                    new() { Name = "endsAt", Label = "End Time", Type = AIActionFieldType.Text, Required = true, MaxLength = 8, Pattern = ParishMoreTimePattern, PatternHint = "HH:mm:00, 24-hour, after the start (10:30:00)" },
                    new() { Name = "place", Label = "Place", Type = AIActionFieldType.Text, Required = true, MaxLength = 50 },
                    new() { Name = "scheduleMemo", Label = "Schedule Memo", Type = AIActionFieldType.Text, MaxLength = 20000, MultiLine = true }
                ]
            },
            new()
            {
                Code = "CreateWorshipTeam",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Worship Team",
                Description = "Creates a worship team of the parish (a name and an optional description). It adds no members: the user adds them on the page.",
                Route = "api/v1/WorshipTeam/SaveWorshipTeam",
                FeatureId = AIActionFeatureIds.Parish.TeamsAndRoles,
                PageTitle = "Teams And Roles",
                Nouns = ["worship team", "worship teams", "equipo de culto", "equipos de culto"],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "name", Label = "Team Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true }
                ]
            },
            new()
            {
                Code = "CreateMassRequest",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Mass Request",
                Description = "Creates a mass request for a VISITOR (name, e-mail, mobile, the intention and one or two preferred dates); a request for a family or a member is made on the page. It carries no offering.",
                Route = "api/v1/MassRequest/SaveMassRequest",
                FeatureId = AIActionFeatureIds.Parish.MassRequests,
                PageTitle = "Mass Requests",
                Nouns = ["intention", "intentions", "intencion", "intenciones"],
                TitleField = "intention",
                DateOrders = [new() { Later = "secondChoiceDate", Earlier = "firstChoiceDate" }],
                Fields =
                [
                    new() { Name = "requesterKind", Label = "Requested By", Type = AIActionFieldType.Choice, Required = true, Options = [new() { Label = "Visitor", Value = 2 }], DefaultValue = "Visitor" },
                    new() { Name = "firstName", Label = "First Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "lastName", Label = "Last Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "email", Label = "Email", Type = AIActionFieldType.Text, Required = true, MaxLength = 255, Pattern = ParishMoreEmailPattern, PatternHint = "name@example.org" },
                    new() { Name = "mobile", Label = "Mobile", Type = AIActionFieldType.Text, Required = true, MaxLength = 20, Pattern = ParishMorePhonePattern, PatternHint = "(999) 999-9999" },
                    new() { Name = "dedicatedTo", Label = "Dedicated To", Type = AIActionFieldType.Text, MaxLength = 100 },
                    new() { Name = "intention", Label = "Intention", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "firstChoiceDate", Label = "First Choice Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "secondChoiceDate", Label = "Second Choice Date", Type = AIActionFieldType.Date },
                    new() { Name = "additionalInformation", Label = "Additional Information", Type = AIActionFieldType.Text, MaxLength = 255, MultiLine = true }
                ]
            },
            new()
            {
                Code = "SavePastorMessage",
                Portal = AIChatLimits.ParishPortal,
                Title = "Change Pastor Message",
                Description = "Replaces the pastor message shown for the parish with the given text; the previous message is overwritten, so the user must approve it.",
                Route = "api/v1/PastorMessage/SavePastorMessage",
                FeatureId = AIActionFeatureIds.Parish.PastorMessage,
                PageTitle = "Pastor Message",
                Nouns = ["pastor message", "mensaje del pastor"],
                TitleField = "message",
                Fields =
                [
                    new() { Name = "message", Label = "Message", Type = AIActionFieldType.Text, Required = true, MaxLength = 5000, MultiLine = true, SendAsRichText = true }
                ]
            }
        ];
    }
}
