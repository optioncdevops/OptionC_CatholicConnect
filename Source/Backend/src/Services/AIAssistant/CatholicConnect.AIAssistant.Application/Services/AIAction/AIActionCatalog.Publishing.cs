namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The publishing actions of both portals (news, events, circulars, newsletters): each creates a DRAFT only. The category, issuer or publication is named in words and the server finds the portal's own record
    /// (<see cref="AIActionNameLookup"/>); the audience, the dates of publication and the status are never chosen from the chat: a draft reaches nobody, and the person publishes it on the portal page after reading it.
    /// </summary>
    public static partial class AIActionCatalog
    {
        /// <summary>The e-mail format of the publishing forms (one at sign and a dot after it); the portal validates it again.</summary>
        private const string PublishingEmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

        /// <summary>The web address format of the publishing forms (an http or https address); the portal validates it again.</summary>
        private const string PublishingUrlPattern = @"^https?://\S+$";

        /// <summary>The 24-hour time format of the publishing forms (<c>HH:mm</c>).</summary>
        private const string PublishingTimePattern = @"^([01]\d|2[0-3]):[0-5]\d$";

        /// <summary>The only status the chat gives a new item (<c>NewsLimits.StatusDraft</c>): a draft is seen by nobody until a person publishes it on the page. A property, not a field, so it never depends on the order of the static fields of the other files.</summary>
        private static IReadOnlyList<AIActionOption> PublishingDraftStatus =>
        [
            new() { Label = "Draft", Value = 1 }
        ];

        /// <summary>The two ways a newsletter issue is given (<c>NewsletterLimits.SourceTypeFile</c>, <c>SourceTypeExternalLink</c>).</summary>
        private static IReadOnlyList<AIActionOption> PublishingNewsletterSources =>
        [
            new() { Label = "File", Value = 1 },
            new() { Label = "External Link", Value = 2 }
        ];

        /// <summary>
        /// The publishing actions of the Diocese portal. An expression-bodied property (not a field), so it is read when <see cref="All"/> is built and never depends on the order of the static fields of the other files.
        /// </summary>
        private static IReadOnlyList<AIActionDefinition> DiocesePublishing =>
        [
            new()
            {
                Code = "CreateNews",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New News Item",
                Description = "Saves a news item of the diocese as a DRAFT (category by name, title, date, short description and an optional text). It is not published: the user publishes it on the News page.",
                Route = "api/v1/News/SaveNews",
                FeatureId = AIActionFeatureIds.Diocese.News,
                PageTitle = "News",
                Nouns = ["news", "news item", "news story", "noticia", "noticias"],
                TitleField = "title",
                NameLookups = [new AIActionNameLookup { NameField = "category", IdField = "categoryId", OptionsRoute = "api/v1/News/GetNewsOptions", ListProperty = "categories", Noun = "news category" }],
                Fields =
                [
                    new() { Name = "category", Label = "Category", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "categoryId", Label = "Category Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "newsType", Label = "News Type", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 2, Max = 2, DefaultValue = "2" },
                    new() { Name = "title", Label = "Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 200 },
                    new() { Name = "newsDate", Label = "News Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "newsTime", Label = "News Time", Type = AIActionFieldType.Text, MaxLength = 5, Pattern = PublishingTimePattern, PatternHint = "HH:mm, 24-hour" },
                    new() { Name = "author", Label = "Author", Type = AIActionFieldType.Text, MaxLength = 150 },
                    new() { Name = "shortDescription", Label = "Short Description", Type = AIActionFieldType.Text, Required = true, MaxLength = 500 },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 5000, MultiLine = true, SendAsRichText = true },
                    new() { Name = "status", Label = "Status", Type = AIActionFieldType.Choice, Required = true, Derived = true, Options = PublishingDraftStatus, DefaultValue = "Draft" },
                    new() { Name = "publishAt", Label = "Published From", Type = AIActionFieldType.Text, Required = true, Derived = true, CardHidden = true, FillNow = true, MaxLength = 20 },
                    new() { Name = "allParishes", Label = "Reaches", Type = AIActionFieldType.Bool, Required = true, Derived = true, TrueLabel = "Every Parish", FalseLabel = "Selected Parishes", DefaultValue = "true" }
                ]
            },
            new()
            {
                Code = "CreateEvent",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Event",
                Description = "Saves an event of the diocese as a DRAFT (category by name, title, first and last day, optional times, place and contact). A one-day event has the same last day. An event lasts at most 31 days. It is not published: the user publishes it on the Events page.",
                Route = "api/v1/ChurchEvent/SaveEvent",
                FeatureId = AIActionFeatureIds.Diocese.Events,
                PageTitle = "Events",
                Nouns = ["event", "events", "church event", "evento", "eventos"],
                TitleField = "title",
                NameLookups = [new AIActionNameLookup { NameField = "category", IdField = "categoryId", OptionsRoute = "api/v1/ChurchEvent/GetEventOptions", ListProperty = "categories", Noun = "event category" }],
                DateOrders = [new AIActionDateOrder { Later = "endDate", Earlier = "startDate" }],
                Fields =
                [
                    new() { Name = "category", Label = "Category", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "categoryId", Label = "Category Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "title", Label = "Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 200 },
                    new() { Name = "startDate", Label = "First Day", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "endDate", Label = "Last Day", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "isAllDay", Label = "All Day", Type = AIActionFieldType.Bool, DefaultValue = "false" },
                    new() { Name = "timeFrom", Label = "Start Time", Type = AIActionFieldType.Text, MaxLength = 5, Pattern = PublishingTimePattern, PatternHint = "HH:mm, 24-hour" },
                    new() { Name = "timeTo", Label = "End Time", Type = AIActionFieldType.Text, MaxLength = 5, Pattern = PublishingTimePattern, PatternHint = "HH:mm, 24-hour" },
                    new() { Name = "venueName", Label = "Venue", Type = AIActionFieldType.Text, MaxLength = 200 },
                    new() { Name = "address", Label = "Address", Type = AIActionFieldType.Text, MaxLength = 500 },
                    new() { Name = "shortDescription", Label = "Short Description", Type = AIActionFieldType.Text, Required = true, MaxLength = 500 },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 5000, MultiLine = true, SendAsRichText = true },
                    new() { Name = "costInfo", Label = "Cost", Type = AIActionFieldType.Text, MaxLength = 500 },
                    new() { Name = "contactName", Label = "Contact Name", Type = AIActionFieldType.Text, MaxLength = 150 },
                    new() { Name = "contactEmail", Label = "Contact E-Mail", Type = AIActionFieldType.Text, MaxLength = 256, Pattern = PublishingEmailPattern, PatternHint = "name@example.com" },
                    new() { Name = "contactPhone", Label = "Contact Phone", Type = AIActionFieldType.Text, MaxLength = 30 },
                    new() { Name = "status", Label = "Status", Type = AIActionFieldType.Choice, Required = true, Derived = true, Options = PublishingDraftStatus, DefaultValue = "Draft" },
                    new() { Name = "publishAt", Label = "Published From", Type = AIActionFieldType.Text, Required = true, Derived = true, CardHidden = true, FillNow = true, MaxLength = 20 },
                    new() { Name = "allParishes", Label = "Reaches", Type = AIActionFieldType.Bool, Required = true, Derived = true, TrueLabel = "Every Parish", FalseLabel = "Selected Parishes", DefaultValue = "true" }
                ]
            },
            new()
            {
                Code = "CreateCircular",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Circular",
                Description = "Saves a circular of the diocese as a DRAFT (title, issue date, who issues it and the category by name, short description and an optional text). The circular file is uploaded on the page. It is not published: the user publishes it on the Circulars page.",
                Route = "api/v1/Circular/SaveCircular",
                FeatureId = AIActionFeatureIds.Diocese.Circulars,
                PageTitle = "Circulars",
                Nouns = ["circular", "circulars", "circulares"],
                TitleField = "title",
                NameLookups =
                [
                    new AIActionNameLookup { NameField = "issuer", IdField = "issuedById", OptionsRoute = "api/v1/Circular/GetCircularOptions", ListProperty = "issuers", Noun = "circular issuer" },
                    new AIActionNameLookup { NameField = "category", IdField = "categoryId", OptionsRoute = "api/v1/Circular/GetCircularOptions", ListProperty = "categories", Noun = "circular category" }
                ],
                DateOrders = [new AIActionDateOrder { Later = "effectiveDate", Earlier = "issueDate" }],
                Fields =
                [
                    new() { Name = "circularNumber", Label = "Circular Number", Type = AIActionFieldType.Text, MaxLength = 50 },
                    new() { Name = "title", Label = "Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 200 },
                    new() { Name = "issueDate", Label = "Issue Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "issuer", Label = "Issued By", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "issuedById", Label = "Issuer Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "category", Label = "Category", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "categoryId", Label = "Category Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "shortDescription", Label = "Short Description", Type = AIActionFieldType.Text, Required = true, MaxLength = 500 },
                    new() { Name = "content", Label = "Content", Type = AIActionFieldType.Text, MaxLength = 5000, MultiLine = true, SendAsRichText = true },
                    new() { Name = "effectiveDate", Label = "Effective Date", Type = AIActionFieldType.Date },
                    new() { Name = "readOutInstruction", Label = "Read-Out Instruction", Type = AIActionFieldType.Text, MaxLength = 300 },
                    new() { Name = "status", Label = "Status", Type = AIActionFieldType.Choice, Required = true, Derived = true, Options = PublishingDraftStatus, DefaultValue = "Draft" },
                    new() { Name = "publishAt", Label = "Published From", Type = AIActionFieldType.Text, Required = true, Derived = true, CardHidden = true, FillNow = true, MaxLength = 20 },
                    new() { Name = "allParishes", Label = "Reaches", Type = AIActionFieldType.Bool, Required = true, Derived = true, TrueLabel = "Every Parish", FalseLabel = "Selected Parishes", DefaultValue = "true" }
                ]
            },
            new()
            {
                Code = "CreateNewsletter",
                Portal = AIChatLimits.DiocesePortal,
                Title = "New Newsletter",
                Description = "Saves a newsletter issue of the diocese as a DRAFT (publication by name, title, issue date, and either a file or an external link). A file is uploaded on the page; an external link is required when the source is External Link. It is not published: the user publishes it on the Newsletter page.",
                Route = "api/v1/Newsletter/SaveNewsletter",
                FeatureId = AIActionFeatureIds.Diocese.Newsletter,
                PageTitle = "Newsletter",
                Nouns = ["newsletter", "newsletters", "boletin", "boletines"],
                TitleField = "title",
                NameLookups = [new AIActionNameLookup { NameField = "publication", IdField = "publicationId", OptionsRoute = "api/v1/Newsletter/GetNewsletterOptions", ListProperty = "publications", Noun = "newsletter publication" }],
                Fields =
                [
                    new() { Name = "publication", Label = "Publication", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "publicationId", Label = "Publication Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "title", Label = "Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 200 },
                    new() { Name = "issuePeriod", Label = "Issue Period", Type = AIActionFieldType.Text, MaxLength = 100 },
                    new() { Name = "issueDate", Label = "Issue Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "shortDescription", Label = "Short Description", Type = AIActionFieldType.Text, MaxLength = 500 },
                    new() { Name = "sourceType", Label = "Source", Type = AIActionFieldType.Choice, Options = PublishingNewsletterSources, DefaultValue = "File" },
                    new() { Name = "externalUrl", Label = "External Link", Type = AIActionFieldType.Text, MaxLength = 500, Pattern = PublishingUrlPattern, PatternHint = "https://..." },
                    new() { Name = "status", Label = "Status", Type = AIActionFieldType.Choice, Required = true, Derived = true, Options = PublishingDraftStatus, DefaultValue = "Draft" },
                    new() { Name = "publishAt", Label = "Published From", Type = AIActionFieldType.Text, Required = true, Derived = true, CardHidden = true, FillNow = true, MaxLength = 20 },
                    new() { Name = "allParishes", Label = "Reaches", Type = AIActionFieldType.Bool, Required = true, Derived = true, TrueLabel = "Every Parish", FalseLabel = "Selected Parishes", DefaultValue = "true" }
                ]
            }
        ];

        /// <summary>
        /// The publishing actions of the Parish portal (an item of a parish reaches its own parish only, so there is no audience field). An expression-bodied property, never a static field.
        /// </summary>
        private static IReadOnlyList<AIActionDefinition> ParishPublishing =>
        [
            new()
            {
                Code = "CreateNews",
                Portal = AIChatLimits.ParishPortal,
                Title = "New News Item",
                Description = "Saves a news item of the parish as a DRAFT (category by name, title, date, short description and an optional text). It is not published: the user publishes it on the News page.",
                Route = "api/v1/News/SaveNews",
                FeatureId = AIActionFeatureIds.Parish.News,
                PageTitle = "News",
                Nouns = ["news", "news item", "news story", "noticia", "noticias"],
                TitleField = "title",
                NameLookups = [new AIActionNameLookup { NameField = "category", IdField = "categoryId", OptionsRoute = "api/v1/News/GetNewsOptions", ListProperty = "categories", Noun = "news category" }],
                Fields =
                [
                    new() { Name = "category", Label = "Category", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "categoryId", Label = "Category Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "newsType", Label = "News Type", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 3, Max = 3, DefaultValue = "3" },
                    new() { Name = "title", Label = "Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 200 },
                    new() { Name = "newsDate", Label = "News Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "newsTime", Label = "News Time", Type = AIActionFieldType.Text, MaxLength = 5, Pattern = PublishingTimePattern, PatternHint = "HH:mm, 24-hour" },
                    new() { Name = "author", Label = "Author", Type = AIActionFieldType.Text, MaxLength = 150 },
                    new() { Name = "shortDescription", Label = "Short Description", Type = AIActionFieldType.Text, Required = true, MaxLength = 500 },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 5000, MultiLine = true, SendAsRichText = true },
                    new() { Name = "status", Label = "Status", Type = AIActionFieldType.Choice, Required = true, Derived = true, Options = PublishingDraftStatus, DefaultValue = "Draft" },
                    new() { Name = "publishAt", Label = "Published From", Type = AIActionFieldType.Text, Required = true, Derived = true, CardHidden = true, FillNow = true, MaxLength = 20 }
                ]
            },
            new()
            {
                Code = "CreateEvent",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Event",
                Description = "Saves an event of the parish as a DRAFT (category by name, title, first and last day, optional times, place and contact). A one-day event has the same last day. An event lasts at most 31 days. It is not published: the user publishes it on the Events page.",
                Route = "api/v1/ChurchEvent/SaveEvent",
                FeatureId = AIActionFeatureIds.Parish.Events,
                PageTitle = "Events",
                Nouns = ["event", "events", "church event", "evento", "eventos"],
                TitleField = "title",
                NameLookups = [new AIActionNameLookup { NameField = "category", IdField = "categoryId", OptionsRoute = "api/v1/ChurchEvent/GetEventOptions", ListProperty = "categories", Noun = "event category" }],
                DateOrders = [new AIActionDateOrder { Later = "endDate", Earlier = "startDate" }],
                Fields =
                [
                    new() { Name = "category", Label = "Category", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "categoryId", Label = "Category Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "title", Label = "Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 200 },
                    new() { Name = "startDate", Label = "First Day", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "endDate", Label = "Last Day", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "isAllDay", Label = "All Day", Type = AIActionFieldType.Bool, DefaultValue = "false" },
                    new() { Name = "timeFrom", Label = "Start Time", Type = AIActionFieldType.Text, MaxLength = 5, Pattern = PublishingTimePattern, PatternHint = "HH:mm, 24-hour" },
                    new() { Name = "timeTo", Label = "End Time", Type = AIActionFieldType.Text, MaxLength = 5, Pattern = PublishingTimePattern, PatternHint = "HH:mm, 24-hour" },
                    new() { Name = "venueName", Label = "Venue", Type = AIActionFieldType.Text, MaxLength = 200 },
                    new() { Name = "address", Label = "Address", Type = AIActionFieldType.Text, MaxLength = 500 },
                    new() { Name = "shortDescription", Label = "Short Description", Type = AIActionFieldType.Text, Required = true, MaxLength = 500 },
                    new() { Name = "description", Label = "Description", Type = AIActionFieldType.Text, MaxLength = 5000, MultiLine = true, SendAsRichText = true },
                    new() { Name = "costInfo", Label = "Cost", Type = AIActionFieldType.Text, MaxLength = 500 },
                    new() { Name = "contactName", Label = "Contact Name", Type = AIActionFieldType.Text, MaxLength = 150 },
                    new() { Name = "contactEmail", Label = "Contact E-Mail", Type = AIActionFieldType.Text, MaxLength = 256, Pattern = PublishingEmailPattern, PatternHint = "name@example.com" },
                    new() { Name = "contactPhone", Label = "Contact Phone", Type = AIActionFieldType.Text, MaxLength = 30 },
                    new() { Name = "status", Label = "Status", Type = AIActionFieldType.Choice, Required = true, Derived = true, Options = PublishingDraftStatus, DefaultValue = "Draft" },
                    new() { Name = "publishAt", Label = "Published From", Type = AIActionFieldType.Text, Required = true, Derived = true, CardHidden = true, FillNow = true, MaxLength = 20 }
                ]
            },
            new()
            {
                Code = "CreateCircular",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Circular",
                Description = "Saves a circular of the parish as a DRAFT (title, issue date, who issues it and the category by name, short description and an optional text). The circular file is uploaded on the page. It is not published: the user publishes it on the Circulars page.",
                Route = "api/v1/Circular/SaveCircular",
                FeatureId = AIActionFeatureIds.Parish.Circulars,
                PageTitle = "Circulars",
                Nouns = ["circular", "circulars", "circulares"],
                TitleField = "title",
                NameLookups =
                [
                    new AIActionNameLookup { NameField = "issuer", IdField = "issuedById", OptionsRoute = "api/v1/Circular/GetCircularOptions", ListProperty = "issuers", Noun = "circular issuer" },
                    new AIActionNameLookup { NameField = "category", IdField = "categoryId", OptionsRoute = "api/v1/Circular/GetCircularOptions", ListProperty = "categories", Noun = "circular category" }
                ],
                DateOrders = [new AIActionDateOrder { Later = "effectiveDate", Earlier = "issueDate" }],
                Fields =
                [
                    new() { Name = "circularNumber", Label = "Circular Number", Type = AIActionFieldType.Text, MaxLength = 50 },
                    new() { Name = "title", Label = "Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 200 },
                    new() { Name = "issueDate", Label = "Issue Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "issuer", Label = "Issued By", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "issuedById", Label = "Issuer Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "category", Label = "Category", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "categoryId", Label = "Category Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "shortDescription", Label = "Short Description", Type = AIActionFieldType.Text, Required = true, MaxLength = 500 },
                    new() { Name = "content", Label = "Content", Type = AIActionFieldType.Text, MaxLength = 5000, MultiLine = true, SendAsRichText = true },
                    new() { Name = "effectiveDate", Label = "Effective Date", Type = AIActionFieldType.Date },
                    new() { Name = "readOutInstruction", Label = "Read-Out Instruction", Type = AIActionFieldType.Text, MaxLength = 300 },
                    new() { Name = "status", Label = "Status", Type = AIActionFieldType.Choice, Required = true, Derived = true, Options = PublishingDraftStatus, DefaultValue = "Draft" },
                    new() { Name = "publishAt", Label = "Published From", Type = AIActionFieldType.Text, Required = true, Derived = true, CardHidden = true, FillNow = true, MaxLength = 20 }
                ]
            },
            new()
            {
                Code = "CreateNewsletter",
                Portal = AIChatLimits.ParishPortal,
                Title = "New Newsletter",
                Description = "Saves a newsletter issue of the parish as a DRAFT (publication by name, title, issue date, and either a file or an external link). A file is uploaded on the page; an external link is required when the source is External Link. It is not published: the user publishes it on the Newsletters page.",
                Route = "api/v1/Newsletter/SaveNewsletter",
                FeatureId = AIActionFeatureIds.Parish.Newsletters,
                PageTitle = "Newsletters",
                Nouns = ["newsletter", "newsletters", "boletin", "boletines"],
                TitleField = "title",
                NameLookups = [new AIActionNameLookup { NameField = "publication", IdField = "publicationId", OptionsRoute = "api/v1/Newsletter/GetNewsletterOptions", ListProperty = "publications", Noun = "newsletter publication" }],
                Fields =
                [
                    new() { Name = "publication", Label = "Publication", Type = AIActionFieldType.Text, Required = true, MaxLength = 200, NotSent = true },
                    new() { Name = "publicationId", Label = "Publication Id", Type = AIActionFieldType.Number, Required = true, Derived = true, CardHidden = true, Min = 1, Max = int.MaxValue },
                    new() { Name = "title", Label = "Title", Type = AIActionFieldType.Text, Required = true, MaxLength = 200 },
                    new() { Name = "issuePeriod", Label = "Issue Period", Type = AIActionFieldType.Text, MaxLength = 100 },
                    new() { Name = "issueDate", Label = "Issue Date", Type = AIActionFieldType.Date, Required = true },
                    new() { Name = "shortDescription", Label = "Short Description", Type = AIActionFieldType.Text, MaxLength = 500 },
                    new() { Name = "sourceType", Label = "Source", Type = AIActionFieldType.Choice, Options = PublishingNewsletterSources, DefaultValue = "File" },
                    new() { Name = "externalUrl", Label = "External Link", Type = AIActionFieldType.Text, MaxLength = 500, Pattern = PublishingUrlPattern, PatternHint = "https://..." },
                    new() { Name = "status", Label = "Status", Type = AIActionFieldType.Choice, Required = true, Derived = true, Options = PublishingDraftStatus, DefaultValue = "Draft" },
                    new() { Name = "publishAt", Label = "Published From", Type = AIActionFieldType.Text, Required = true, Derived = true, CardHidden = true, FillNow = true, MaxLength = 20 }
                ]
            }
        ];
    }
}
