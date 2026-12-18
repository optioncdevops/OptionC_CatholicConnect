namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The menu features whose Read/Write right opens an action. The numbers are the feature ids of the Diocese portal (<c>DioceseFeature</c>) and of the Parish portal (<c>ParishFeature</c>); this service never references
    /// another service's project, so the ids are repeated here and checked by a test against the portals' own lists.
    /// </summary>
    public static partial class AIActionFeatureIds
    {
        /// <summary>The Diocese portal features.</summary>
        public static partial class Diocese
        {
            /// <summary>The Announcements page.</summary>
            public const int Announcements = 5;

            /// <summary>The Vicariate page (the deaneries of the diocese).</summary>
            public const int Vicariate = 9;

            /// <summary>The Council page.</summary>
            public const int Councils = 19;

            /// <summary>The Commissions page.</summary>
            public const int Commissions = 20;

            /// <summary>The Associations page.</summary>
            public const int Associations = 21;

            /// <summary>The Communities page.</summary>
            public const int Communities = 22;
        }

        /// <summary>The Parish portal features.</summary>
        public static partial class Parish
        {
            /// <summary>The Announcements page.</summary>
            public const int Announcements = 21;

            /// <summary>The Council page.</summary>
            public const int Councils = 40;

            /// <summary>The Associations page.</summary>
            public const int Associations = 42;

            /// <summary>The Communities page.</summary>
            public const int Communities = 43;
        }
    }

    /// <summary>
    /// The code registry of the actions of the portal chat: every change the model may PREPARE, per portal, with the real endpoint it goes to, the right it needs and its fields. An action exists only here (nothing is read from
    /// the model or the database to extend the list); adding one is one entry here plus its tests. Create and add only: no update, no delete, never a sacramental, donor, giving, identification-number, password or minor's record.
    /// Each entry mirrors the DTO and the validator of the real endpoint of the Diocese or Parish API; the portal validates again and checks the user's right, so the real endpoint stays the final authority.
    /// </summary>
    public static partial class AIActionCatalog
    {
        /// <summary>The audiences an announcement of the Diocese portal may be posted to that need no diocese data (the roles of a diocese are not offered): the codes of <c>dbo.AnnouncementAudience</c>.</summary>
        public static readonly IReadOnlyList<AIActionOption> DioceseAudiences =
        [
            new() { Label = "All", Value = -1 },
            new() { Label = "Parish", Value = -3 },
            new() { Label = "Diocese Ministries Head", Value = -5 },
            new() { Label = "Parish Ministries Head", Value = -6 }
        ];

        /// <summary>The audiences an announcement of the Parish portal may be posted to that need no parish data (the roles of a parish are not offered).</summary>
        public static readonly IReadOnlyList<AIActionOption> ParishAudiences =
        [
            new() { Label = "All", Value = -1 },
            new() { Label = "Family Head", Value = -4 },
            new() { Label = "Ministries Head", Value = -6 }
        ];

        /// <summary>
        /// The four ministry bodies of the Diocese portal (association, council, commission, community). One backend, one body shape and one validator serve them all (<c>MinistryDTO</c>), so each kind gets the same two actions,
        /// a create and an add-members, that differ only by the controller, the right and the words. The tuple is the controller (also the singular name), the plural of the list action, the menu feature and the lower-case noun.
        /// </summary>
        public static readonly IReadOnlyList<(string Controller, string Plural, int FeatureId, string Noun)> MinistryKinds =
        [
            ("Association", "Associations", AIActionFeatureIds.Diocese.Associations, "association"),
            ("Council", "Councils", AIActionFeatureIds.Diocese.Councils, "council"),
            ("Commission", "Commissions", AIActionFeatureIds.Diocese.Commissions, "commission"),
            ("Community", "Communities", AIActionFeatureIds.Diocese.Communities, "community")
        ];

        /// <summary>
        /// The three ministry bodies of the Parish portal (association, council, community; the Parish portal has no commissions). One controller base and one body shape (<c>MinistryDTO</c>) serve them all; the body has no members,
        /// because the Parish API adds a member with its own call (one person per call), which the chat does not prepare. The tuple is the controller, the plural, the menu feature and the lower-case noun.
        /// </summary>
        public static readonly IReadOnlyList<(string Controller, string Plural, int FeatureId, string Noun)> ParishMinistryKinds =
        [
            ("Association", "Associations", AIActionFeatureIds.Parish.Associations, "association"),
            ("Council", "Councils", AIActionFeatureIds.Parish.Councils, "council"),
            ("Community", "Communities", AIActionFeatureIds.Parish.Communities, "community")
        ];

        /// <summary>The Spanish words (lower case, accents removed as the matching form has them) people use for each ministry kind, by controller name; the access notice looks for them.</summary>
        public static readonly IReadOnlyDictionary<string, string[]> SpanishNouns = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Association"] = ["asociacion", "asociaciones"],
            ["Council"] = ["consejo", "consejos"],
            ["Commission"] = ["comision", "comisiones"],
            ["Community"] = ["comunidad", "comunidades"]
        };

        /// <summary>
        /// Every action of both portals.
        /// </summary>
        public static IReadOnlyList<AIActionDefinition> All { get; } =
        [
            .. MinistryKinds.SelectMany(kind => new AIActionDefinition[]
            {
                new()
                {
                    Code = $"Create{kind.Controller}",
                    Portal = AIChatLimits.DiocesePortal,
                    Title = $"New {kind.Controller}",
                    Description = $"Creates a {kind.Noun} of the diocese, optionally with its first members (the people are looked up in the portal; never give an id).",
                    Route = $"api/v1/{kind.Controller}/Save{kind.Controller}",
                    FeatureId = kind.FeatureId,
                    PageTitle = kind.Plural,
                    Nouns = [kind.Noun, kind.Plural.ToLowerInvariant(), .. SpanishNouns[kind.Controller]],
                    TitleField = "name",
                    Lookup = new() { OptionsRoute = $"api/v1/{kind.Controller}/Get{kind.Controller}Options", Noun = kind.Noun },
                    Fields =
                    [
                        new() { Name = "name", Label = $"{kind.Controller} Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                        new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, Required = true, NotInFuture = true },
                        new() { Name = "isActive", Label = "Status", Type = AIActionFieldType.Bool, TrueOnly = true, TrueLabel = "Active", FalseLabel = "Inactive", DefaultValue = "true" },
                        new() { Name = "vision", Label = "Vision", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                        new() { Name = "mission", Label = "Mission", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                        new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                        new() { Name = "members", Label = "Members", Type = AIActionFieldType.Members, MaxItems = 200, JoinNotBefore = "establishedOn" }
                    ]
                },
                new()
                {
                    Code = $"Add{kind.Controller}Member",
                    Portal = AIChatLimits.DiocesePortal,
                    Title = $"Add {kind.Controller} Members",
                    Description = $"Adds people to an existing {kind.Noun} (give its name; the people are looked up in the portal). It never removes or changes a member.",
                    Route = $"api/v1/{kind.Controller}/Update{kind.Controller}",
                    Method = AIPortalApiMethod.Put,
                    FeatureId = kind.FeatureId,
                    PageTitle = kind.Plural,
                    Nouns = [kind.Noun, kind.Plural.ToLowerInvariant(), .. SpanishNouns[kind.Controller]],
                    TitleField = "name",
                    Lookup = new() { OptionsRoute = $"api/v1/{kind.Controller}/Get{kind.Controller}Options", ListRoute = $"api/v1/{kind.Controller}/Get{kind.Plural}", DetailRoute = $"api/v1/{kind.Controller}/Get{kind.Controller}", Noun = kind.Noun },
                    Fields =
                    [
                        new() { Name = "id", Label = $"{kind.Controller} Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                        new() { Name = "name", Label = $"{kind.Controller} Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                        new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, Required = true, Derived = true, CardHidden = true, NotInFuture = true },
                        new() { Name = "isActive", Label = "Status", Type = AIActionFieldType.Bool, Required = true, Derived = true, CardHidden = true, TrueLabel = "Active", FalseLabel = "Inactive" },
                        new() { Name = "vision", Label = "Vision", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true, Derived = true, CardHidden = true },
                        new() { Name = "mission", Label = "Mission", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true, Derived = true, CardHidden = true },
                        new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true, Derived = true, CardHidden = true },
                        new() { Name = "allowPriestNun", Label = "Allow Priests And Nuns", Type = AIActionFieldType.Bool, Required = true, Derived = true, CardHidden = true },
                        new() { Name = "allowStaff", Label = "Allow Staff", Type = AIActionFieldType.Bool, Required = true, Derived = true, CardHidden = true },
                        new() { Name = AIActionPayload.HeldField, Label = "Held", Type = AIActionFieldType.Text, Derived = true, CardHidden = true, NotSent = true, MaxLength = 64 },
                        new() { Name = "members", Label = "Adding", Type = AIActionFieldType.Members, Required = true, MaxItems = 200, JoinNotBefore = "establishedOn" }
                    ]
                }
            }),
            new()
            {
                Code = "CreateAnnouncement",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Announcement",
                Description = "Creates an announcement of the diocese (a title, the text, the dates it is shown and who it is posted to).",
                Route = "api/v1/Announcement/SaveAnnouncement",
                FeatureId = AIActionFeatureIds.Diocese.Announcements,
                PageTitle = "Announcements",
                Nouns = ["announcement", "announcements", "anuncio", "anuncios"],
                TitleField = "title",
                DateOrders = [new() { Later = "dateTo", Earlier = "dateFrom" }],
                Fields =
                [
                    new() { Name = "title", Label = "Announcement Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "postTo", Label = "Post To", Type = AIActionFieldType.Choice, Required = true, Options = DioceseAudiences, SendAsList = true, BodyName = "audienceIds" },
                    new() { Name = "dateFrom", Label = "Date From", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "dateTo", Label = "Date To", Type = AIActionFieldType.Date },
                    new() { Name = "content", Label = "Announcement", Type = AIActionFieldType.Text, Required = true, MaxLength = 4000, MultiLine = true }
                ]
            },
            new()
            {
                Code = "AddVicariate",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Vicariate",
                Description = "Adds a vicariate (a deanery) of the diocese with its dates and contact details. It does not name a vicar. The Id (code) is typed by the user when the diocese types its own ids; leave it empty otherwise.",
                Route = "api/v1/Vicariate/SaveVicariate",
                FeatureId = AIActionFeatureIds.Diocese.Vicariate,
                PageTitle = "Vicariate",
                Nouns = ["vicariate", "vicariates", "deanery", "deaneries", "vicariato", "vicariatos", "decanato", "decanatos"],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "code", Label = "Vicariate Id", Type = AIActionFieldType.Text, MaxLength = 20 },
                    new() { Name = "name", Label = "Vicariate Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "startedOn", Label = "Started On", Type = AIActionFieldType.Date, Required = true, NotInFuture = true },
                    new() { Name = "establishedOn", Label = "Established On", Type = AIActionFieldType.Date, Required = true, NotInFuture = true },
                    new() { Name = "mobile", Label = "Mobile", Type = AIActionFieldType.Text, Required = true, MaxLength = 20, Pattern = @"^\(\d{3}\) \d{3}-\d{4}$", PatternHint = "(999) 999-9999" },
                    new() { Name = "landline", Label = "Landline", Type = AIActionFieldType.Text, MaxLength = 20 },
                    new() { Name = "email", Label = "Email", Type = AIActionFieldType.Text, Required = true, MaxLength = 50, Pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$", PatternHint = "name@example.org" }
                ]
            },
            new()
            {
                Code = "UpdateVicariate",
                Portal = AIChatLimits.DiocesePortal,
                Title = "Change Vicariate",
                Description = "Changes values of an EXISTING vicariate (a deanery). Give find (its current name) and ONLY the fields that change; the server reads the vicariate and keeps every other value. It does not change the vicar or the notes.",
                Route = "api/v1/Vicariate/UpdateVicariate",
                Method = AIPortalApiMethod.Put,
                FeatureId = AIActionFeatureIds.Diocese.Vicariate,
                PageTitle = "Vicariate",
                Nouns = ["vicariate", "vicariates", "deanery", "deaneries", "vicariato", "vicariatos", "decanato", "decanatos"],
                TitleField = AIActionEdit.FindField,
                Edit = new AIActionEdit { ListRoute = "api/v1/Vicariate/GetVicariates", DetailRoute = "api/v1/Vicariate/GetVicariate", Noun = "vicariate" },
                Fields =
                [
                    new() { Name = AIActionEdit.IdField, Label = "Vicariate Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = AIActionEdit.FindField, Label = "Vicariate", Type = AIActionFieldType.Text, Required = true, MaxLength = 100, NotSent = true },
                    new() { Name = "name", Label = "New Name", Type = AIActionFieldType.Text, MaxLength = 100 },
                    new() { Name = "startedOn", Label = "Started On", Type = AIActionFieldType.Date, NotInFuture = true },
                    new() { Name = "establishedOn", Label = "Established On", Type = AIActionFieldType.Date, NotInFuture = true },
                    new() { Name = "mobile", Label = "Mobile", Type = AIActionFieldType.Text, MaxLength = 20, Pattern = @"^\(\d{3}\) \d{3}-\d{4}$", PatternHint = "(999) 999-9999" },
                    new() { Name = "landline", Label = "Landline", Type = AIActionFieldType.Text, MaxLength = 20 },
                    new() { Name = "email", Label = "Email", Type = AIActionFieldType.Text, MaxLength = 50, Pattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$", PatternHint = "name@example.org" },
                    new() { Name = "vicarId", Label = "Vicar", Type = AIActionFieldType.Number, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "notes", Label = "Notes", Type = AIActionFieldType.Text, MaxLength = 4000, MultiLine = true, Derived = true, CardHidden = true },
                    new() { Name = AIActionPayload.HeldField, Label = "Held", Type = AIActionFieldType.Text, Derived = true, CardHidden = true, NotSent = true, MaxLength = 64 }
                ]
            },
            new()
            {
                Code = "CreateAnnouncement",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Announcement",
                Description = "Creates an announcement of the parish (a title, the text, the dates it is shown and who it is posted to).",
                Route = "api/v1/Announcement/SaveAnnouncement",
                FeatureId = AIActionFeatureIds.Parish.Announcements,
                PageTitle = "Announcements",
                Nouns = ["announcement", "announcements", "anuncio", "anuncios"],
                TitleField = "title",
                DateOrders = [new() { Later = "dateTo", Earlier = "dateFrom" }],
                Fields =
                [
                    new() { Name = "title", Label = "Announcement Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 200 },
                    new() { Name = "postTo", Label = "Post To", Type = AIActionFieldType.Choice, Required = true, Options = ParishAudiences, SendAsList = true, BodyName = "audienceIds" },
                    new() { Name = "dateFrom", Label = "Date From", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "dateTo", Label = "Date To", Type = AIActionFieldType.Date },
                    new() { Name = "content", Label = "Announcement", Type = AIActionFieldType.Text, Required = true, MaxLength = 5000, MultiLine = true, SendAsRichText = true }
                ]
            },
            .. ParishMinistryKinds.Select(kind => new AIActionDefinition
            {
                Code = $"Create{kind.Controller}",
                Portal = AIChatLimits.ParishPortal,
                Title = $"New {kind.Controller}",
                Description = $"Creates a {kind.Noun} of the parish (a name, the establishment date and optional vision, mission and description). It adds no members: the user adds them on the page.",
                Route = $"api/v1/{kind.Controller}/SaveMinistry",
                FeatureId = kind.FeatureId,
                PageTitle = kind.Plural,
                Nouns = [kind.Noun, kind.Plural.ToLowerInvariant(), .. SpanishNouns[kind.Controller]],
                TitleField = "name",
                Fields =
                [
                    new() { Name = "name", Label = $"{kind.Controller} Name", Type = AIActionFieldType.Text, Required = true, MaxLength = 100 },
                    new() { Name = "establishedOn", Label = "Establishment Date", Type = AIActionFieldType.Date, Required = true, NotInFuture = true },
                    new() { Name = "isActive", Label = "Status", Type = AIActionFieldType.Bool, TrueOnly = true, TrueLabel = "Active", FalseLabel = "Inactive", DefaultValue = "true" },
                    new() { Name = "vision", Label = "Vision", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "mission", Label = "Mission", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 500, MultiLine = true }
                ]
            }),
            .. DioceseMore,
            .. ParishMore,
            .. DiocesePublishing,
            .. ParishPublishing
        ];

        /// <summary>
        /// Returns the actions of one portal.
        /// </summary>
        /// <param name="portal">The portal: diocese or parish.</param>
        /// <returns>The actions of the portal; empty for any other value.</returns>
        public static IReadOnlyList<AIActionDefinition> ForPortal(string? portal)
        {
            return [.. All.Where(action => string.Equals(action.Portal, portal, StringComparison.Ordinal) && AIRestrictedActivity.IsActionAllowed(action))];
        }

        /// <summary>
        /// Returns the distinct features whose Read/Write right opens at least one action of a portal, in ascending order.
        /// </summary>
        /// <param name="portal">The portal: diocese or parish.</param>
        /// <returns>The feature ids; empty for an unknown portal.</returns>
        public static IReadOnlyList<int> FeatureIdsFor(string? portal)
        {
            return [.. ForPortal(portal).Select(action => action.FeatureId).Distinct().Order()];
        }

        /// <summary>
        /// Keeps the actions whose feature the user's role may change.
        /// </summary>
        /// <param name="portal">The portal: diocese or parish.</param>
        /// <param name="writableFeatureIds">The features on which the user's role holds the Read/Write right.</param>
        /// <returns>The actions of the portal the role may make; empty when none.</returns>
        public static IReadOnlyList<AIActionDefinition> Offered(string? portal, IReadOnlyCollection<int> writableFeatureIds)
        {
            ArgumentNullException.ThrowIfNull(writableFeatureIds);
            return [.. ForPortal(portal).Where(action => writableFeatureIds.Contains(action.FeatureId))];
        }

        /// <summary>
        /// Finds one action of a portal by its code.
        /// </summary>
        /// <param name="portal">The portal: diocese or parish.</param>
        /// <param name="code">The action code.</param>
        /// <returns>The action, or null when the portal has none with that code.</returns>
        public static AIActionDefinition? Find(string? portal, string? code)
        {
            return ForPortal(portal).FirstOrDefault(action => string.Equals(action.Code, code, StringComparison.Ordinal));
        }
    }
}
