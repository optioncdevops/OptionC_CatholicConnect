namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The further add and edit actions of the Diocese portal (every page except the sacrament registers, member and family records, report builders and the store).
    /// </summary>
    public static partial class AIActionCatalog
    {
        /// <summary>The web address format of the Diocese forms (an http or https address); the portal validates it again.</summary>
        private const string DioceseWebsitePattern = @"^https?://\S+$";

        /// <summary>The longest search text a list of a portal accepts (<c>Paging.MaxSearchLength</c>): the longest name the chat can look a record up by.</summary>
        private const int DioceseFindMaxLength = 100;

        /// <summary>The two kinds of institute by the people who manage it (<c>InstituteLimits.ManageByMen</c>, <c>ManageByWomen</c>). A property, not a field, so it never depends on the order of the static fields of the other files.</summary>
        private static IReadOnlyList<AIActionOption> DioceseInstituteManagers =>
        [
            new() { Label = "Men", Value = 1 },
            new() { Label = "Women", Value = 2 }
        ];

        /// <summary>The canonical rights of a congregation (<c>CongregationCanonicalRight</c>).</summary>
        private static IReadOnlyList<AIActionOption> DioceseCanonicalRights =>
        [
            new() { Label = "Pontifical", Value = 1 },
            new() { Label = "Diocesan", Value = 2 }
        ];

        /// <summary>The forms of an institute of consecrated life (<c>CongregationInstituteForm</c>).</summary>
        private static IReadOnlyList<AIActionOption> DioceseInstituteForms =>
        [
            new() { Label = "Religious Institute", Value = 1 },
            new() { Label = "Society Of Apostolic Life", Value = 2 }
        ];

        /// <summary>The only scope of a parish notification the chat prepares: every parish of the diocese (<c>ParishNotificationScope.EveryParish</c>); a vicariate or chosen parishes need ids the chat never gives.</summary>
        private static IReadOnlyList<AIActionOption> DioceseNotificationScopes =>
        [
            new() { Label = "Every Parish", Value = 1 }
        ];

        /// <summary>
        /// The further actions of the Diocese portal. An expression-bodied property (not a field), so it is read when <see cref="All"/> is built and never depends on the order of the static fields of the other files.
        /// </summary>
        private static IReadOnlyList<AIActionDefinition> DioceseMore =>
        [
            new()
            {
                Code = "CreateInstitute",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Institute",
                Description = "Adds a religious institute of the diocese (a code, a name and whether men or women manage it).",
                Route = "api/v1/Institute/SaveInstitute",
                FeatureId = AIActionFeatureIds.Diocese.Institutes,
                PageTitle = "Institutes",
                Nouns = ["institute", "institutes", "instituto", "institutos"],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "code", Label = "Institute Code", Type = AIActionFieldType.Text, Required = true, MaxLength = 15 },
                    new() { Name = "name", Label = "Institute Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 250, Pattern = @"^\D+$", PatternHint = "no digits" },
                    new() { Name = "manageBy", Label = "Managed By", Type = AIActionFieldType.Choice, Required = true, Options = DioceseInstituteManagers },
                    new() { Name = "isActive", Label = "Status", Type = AIActionFieldType.Bool, TrueOnly = true, TrueLabel = "Active", FalseLabel = "Inactive", DefaultValue = "true" }
                ]
            },
            new()
            {
                Code = "UpdateInstitute",
                Portal = AIChatLimits.DiocesePortal,
                Title = "Change Institute",
                Description = "Changes an EXISTING religious institute (give find, its current name, and ONLY the values that change).",
                Route = "api/v1/Institute/UpdateInstitute",
                Method = AIPortalApiMethod.Put,
                FeatureId = AIActionFeatureIds.Diocese.Institutes,
                PageTitle = "Institutes",
                Nouns = ["institute", "institutes", "instituto", "institutos"],
                TitleField = AIActionEdit.FindField,
                Edit = new AIActionEdit { ListRoute = "api/v1/Institute/GetInstitutes", DetailRoute = "api/v1/Institute/GetInstitute", Noun = "institute" },
                Fields =
                [
                    new() { Name = AIActionEdit.IdField, Label = "Institute Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionEdit.FindField, Label = "Institute", Type = AIActionFieldType.Text, Required = true, MaxLength = DioceseFindMaxLength, NotSent = true },
                    new() { Name = "code", Label = "Institute Code", Type = AIActionFieldType.Text, MaxLength = 15 },
                    new() { Name = "name", Label = "New Name", Type = AIActionFieldType.Text, MaxLength = 250, Pattern = @"^\D+$", PatternHint = "no digits" },
                    new() { Name = "manageBy", Label = "Managed By (1 Men, 2 Women)", Type = AIActionFieldType.Number, Min = 1, Max = 2 },
                    new() { Name = "isActive", Label = "Status", Type = AIActionFieldType.Bool, Required = true, Derived = true, CardHidden = true, TrueLabel = "Active", FalseLabel = "Inactive" },
                    new() { Name = AIActionPayload.HeldField, Label = "Held", Type = AIActionFieldType.Text, Derived = true, CardHidden = true, NotSent = true, MaxLength = 64 }
                ]
            },
            new()
            {
                Code = "CreateProgram",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Program",
                Description = "Creates a program of the diocese (a name, the establishment date and an optional vision, mission and description).",
                Route = "api/v1/Program/SaveProgram",
                FeatureId = AIActionFeatureIds.Diocese.Programs,
                PageTitle = "Programs",
                Nouns = ["program", "programs", "programa", "programas"],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "name", Label = "Program Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, Required = true, NotInFuture = true },
                    new() { Name = "vision", Label = "Vision", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "mission", Label = "Mission", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true }
                ]
            },
            new()
            {
                Code = "UpdateProgram",
                Portal = AIChatLimits.DiocesePortal,
                Title = "Change Program",
                Description = "Changes an EXISTING program of the diocese (give find, its current name, and ONLY the values that change).",
                Route = "api/v1/Program/UpdateProgram",
                Method = AIPortalApiMethod.Put,
                FeatureId = AIActionFeatureIds.Diocese.Programs,
                PageTitle = "Programs",
                Nouns = ["program", "programs", "programa", "programas"],
                TitleField = AIActionEdit.FindField,
                Edit = new AIActionEdit { ListRoute = "api/v1/Program/GetPrograms", DetailRoute = "api/v1/Program/GetProgram", Noun = "program" },
                Fields =
                [
                    new() { Name = AIActionEdit.IdField, Label = "Program Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionEdit.FindField, Label = "Program", Type = AIActionFieldType.Text, Required = true, MaxLength = DioceseFindMaxLength, NotSent = true },
                    new() { Name = "name", Label = "New Name", Type = AIActionFieldType.Text, MaxLength = 100 },
                    new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, NotInFuture = true },
                    new() { Name = "status", Label = "Status", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = 3 },
                    new() { Name = "vision", Label = "Vision", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "mission", Label = "Mission", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = AIActionPayload.HeldField, Label = "Held", Type = AIActionFieldType.Text, Derived = true, CardHidden = true, NotSent = true, MaxLength = 64 }
                ]
            },
            new()
            {
                Code = "UpdateInstitution",
                Portal = AIChatLimits.DiocesePortal,
                Title = "Change Institution",
                Description = "Changes an EXISTING institution (a school, hospital or charity; give find, its current name, and ONLY the values that change); it does not change its type or owner.",
                Route = "api/v1/Institution/UpdateInstitution",
                Method = AIPortalApiMethod.Put,
                FeatureId = AIActionFeatureIds.Diocese.Institutions,
                PageTitle = "Institutions",
                Nouns = ["institution", "institutions", "institucion", "instituciones"],
                TitleField = AIActionEdit.FindField,
                Edit = new AIActionEdit { ListRoute = "api/v1/Institution/GetInstitutions", DetailRoute = "api/v1/Institution/GetInstitution", Noun = "institution" },
                Fields =
                [
                    new() { Name = AIActionEdit.IdField, Label = "Institution Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionEdit.FindField, Label = "Institution", Type = AIActionFieldType.Text, Required = true, MaxLength = DioceseFindMaxLength, NotSent = true },
                    new() { Name = "name", Label = "New Name", Type = AIActionFieldType.Text, MaxLength = 200 },
                    new() { Name = "code", Label = "Code", Type = AIActionFieldType.Text, MaxLength = 20 },
                    new() { Name = "institutionTypeId", Label = "Type", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "sponsorKind", Label = "Managed By", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = byte.MaxValue },
                    new() { Name = "locatedInParishId", Label = "Located In Parish", Type = AIActionFieldType.Number, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "catholicRecognitionOn", Label = "Catholic Recognition Date", Type = AIActionFieldType.Date, NotInFuture = true },
                    new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, NotInFuture = true },
                    new() { Name = AIActionPayload.HeldField, Label = "Held", Type = AIActionFieldType.Text, Derived = true, CardHidden = true, NotSent = true, MaxLength = 64 }
                ]
            },
            new()
            {
                Code = "CreateMenCongregationRequest",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Congregation Request",
                Description = "Requests that a religious congregation of men be added to the diocese list (a name, its canonical right, its form and whether it is clerical or lay).",
                Route = "api/v1/MenCongregationRequest/SaveRequest",
                FeatureId = AIActionFeatureIds.Diocese.ReligiousMenCongregations,
                PageTitle = "Religious Men Congregations",
                Nouns = ["congregation", "congregations", "congregation request", "religious men congregation", "congregacion", "congregaciones", "solicitud de congregacion"],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "name", Label = "Congregation Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 250 },
                    new() { Name = "abbreviation", Label = "Abbreviation", Type = AIActionFieldType.Text, MaxLength = 20 },
                    new() { Name = "provinceName", Label = "Province", Type = AIActionFieldType.Text, MaxLength = 150 },
                    new() { Name = "website", Label = "Website", Type = AIActionFieldType.Text, MaxLength = 255, Pattern = DioceseWebsitePattern, PatternHint = "https://example.org" },
                    new() { Name = "canonicalRight", Label = "Canonical Right", Type = AIActionFieldType.Choice, Required = true, Options = DioceseCanonicalRights },
                    new() { Name = "instituteForm", Label = "Institute Form", Type = AIActionFieldType.Choice, Required = true, Options = DioceseInstituteForms },
                    new() { Name = "isClerical", Label = "Clerical Or Lay", Type = AIActionFieldType.Bool, Required = true, TrueLabel = "Clerical", FalseLabel = "Lay" },
                    new() { Name = "notes", Label = "Notes", Type = AIActionFieldType.Text, MaxLength = 1000, MultiLine = true }
                ]
            },
            new()
            {
                Code = "CreateWomenCongregationRequest",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Congregation Request",
                Description = "Requests that a religious congregation of women be added to the diocese list (a name, its canonical right and its form).",
                Route = "api/v1/WomenCongregationRequest/SaveRequest",
                FeatureId = AIActionFeatureIds.Diocese.ReligiousWomenCongregations,
                PageTitle = "Religious Women Congregations",
                Nouns = ["congregation", "congregations", "congregation request", "religious women congregation", "congregacion", "congregaciones", "solicitud de congregacion"],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "name", Label = "Congregation Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 250 },
                    new() { Name = "abbreviation", Label = "Abbreviation", Type = AIActionFieldType.Text, MaxLength = 20 },
                    new() { Name = "provinceName", Label = "Province", Type = AIActionFieldType.Text, MaxLength = 150 },
                    new() { Name = "website", Label = "Website", Type = AIActionFieldType.Text, MaxLength = 255, Pattern = DioceseWebsitePattern, PatternHint = "https://example.org" },
                    new() { Name = "canonicalRight", Label = "Canonical Right", Type = AIActionFieldType.Choice, Required = true, Options = DioceseCanonicalRights },
                    new() { Name = "instituteForm", Label = "Institute Form", Type = AIActionFieldType.Choice, Required = true, Options = DioceseInstituteForms },
                    new() { Name = "notes", Label = "Notes", Type = AIActionFieldType.Text, MaxLength = 1000, MultiLine = true }
                ]
            },
            new()
            {
                Code = "CreateParishNotification",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Notification",
                Description = "Sends a notification of the diocese to every parish (a title, the text, the dates it is shown and whether administrators, staff or both receive it).",
                Route = "api/v1/ParishNotification/SaveParishNotification",
                FeatureId = AIActionFeatureIds.Diocese.Notifications,
                PageTitle = "Notifications",
                Nouns = ["notification", "notifications", "notificacion", "notificaciones"],
                TitleField = "title",
                DateOrders = [new() { Later = "endDate", Earlier = "startDate" }],
                Fields =
                [
                    new() { Name = "title", Label = "Notification Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "content", Label = "Notification", Type = AIActionFieldType.Text, Required = true, MaxLength = 2000, MultiLine = true },
                    new() { Name = "startDate", Label = "Start Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "endDate", Label = "End Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "toAdministrators", Label = "Send To Administrators", Type = AIActionFieldType.Bool, Required = true },
                    new() { Name = "toStaff", Label = "Send To Staff", Type = AIActionFieldType.Bool, Required = true },
                    new() { Name = "scope", Label = "Send To", Type = AIActionFieldType.Choice, Required = true, Options = DioceseNotificationScopes, DefaultValue = "Every Parish" }
                ]
            }
        ];
    }
}
