namespace CatholicConnect.AIAssistant.Application.Models.AIAction
{
    /// <summary>
    /// The kind of value one field of an action holds. The value is always kept as text in the frozen payload; the kind decides how it is checked and how it is sent to the portal API.
    /// </summary>
    public enum AIActionFieldType
    {
        /// <summary>Plain text (one line, or several lines when the field is multi-line).</summary>
        Text = 1,

        /// <summary>A whole number inside a range.</summary>
        Number = 2,

        /// <summary>True or false.</summary>
        Bool = 3,

        /// <summary>A calendar date, written yyyy-MM-dd.</summary>
        Date = 4,

        /// <summary>One of a fixed list of options (each option has a label the user reads and a number the API takes).</summary>
        Choice = 5,

        /// <summary>
        /// A list of people with a role (the members of a ministry body). The model gives only names (<see cref="AIActionMemberRequest"/>); the server looks each person up in the portal and keeps, as the canonical text of the
        /// field, the resolved rows (<see cref="AIActionMemberRow"/>) as one JSON array.
        /// </summary>
        Members = 6
    }

    /// <summary>
    /// The HTTP method of a call to a portal API. A create is a POST; a change of an existing record that the chat composes from what the portal holds (adding members) is a PUT of the full record; a GET is a read the
    /// server makes at proposal time to resolve names (never an action).
    /// </summary>
    public enum AIPortalApiMethod
    {
        /// <summary>A POST (the create of an action).</summary>
        Post = 1,

        /// <summary>A GET (a read at proposal time).</summary>
        Get = 2,

        /// <summary>A PUT (the composed add-members action).</summary>
        Put = 3
    }

    /// <summary>
    /// One option of a choice field: the label the model and the card use and the number the portal API receives.
    /// </summary>
    public sealed class AIActionOption
    {
        /// <summary>Gets the label (Title Case), the text the user and the model use.</summary>
        public required string Label { get; init; }

        /// <summary>Gets the number the portal API receives for this option.</summary>
        public required int Value { get; init; }
    }

    /// <summary>
    /// One field of an action, mirrored from the DTO and the FluentValidation validator of the real portal endpoint (the portal still validates again; the AI service only refuses early what the portal would refuse).
    /// </summary>
    public sealed class AIActionField
    {
        /// <summary>Gets the name the model writes in the JSON line (camel case, letters only).</summary>
        public required string Name { get; init; }

        /// <summary>Gets the label of the field on the approval card (Title Case).</summary>
        public required string Label { get; init; }

        /// <summary>Gets the kind of value.</summary>
        public required AIActionFieldType Type { get; init; }

        /// <summary>Gets a value indicating whether the portal needs the field.</summary>
        public bool Required { get; init; }

        /// <summary>Gets the longest text accepted (text fields).</summary>
        public int MaxLength { get; init; }

        /// <summary>Gets a value indicating whether the text may hold several lines (a line break is kept as a paragraph).</summary>
        public bool MultiLine { get; init; }

        /// <summary>Gets the regular expression the whole text must match, or null.</summary>
        public string? Pattern { get; init; }

        /// <summary>Gets the format the model is told to write when there is a pattern (for example "(999) 999-9999"), or null.</summary>
        public string? PatternHint { get; init; }

        /// <summary>Gets the lowest number accepted (number fields).</summary>
        public int Min { get; init; }

        /// <summary>Gets the highest number accepted (number fields).</summary>
        public int Max { get; init; }

        /// <summary>Gets a value indicating whether a date may not be later than today.</summary>
        public bool NotInFuture { get; init; }

        /// <summary>Gets the options of a choice field.</summary>
        public IReadOnlyList<AIActionOption> Options { get; init; } = [];

        /// <summary>Gets a value indicating whether the text is sent to the portal as rich text (each line becomes an encoded paragraph) instead of plain text.</summary>
        public bool SendAsRichText { get; init; }

        /// <summary>Gets a value indicating whether a choice is sent inside a list of one (the portal property is a list).</summary>
        public bool SendAsList { get; init; }

        /// <summary>Gets the name of the property of the portal DTO when it differs from <see cref="Name"/>, or null.</summary>
        public string? BodyName { get; init; }

        /// <summary>Gets the word that stands for true in a flag field, as the user and the card say it ("Active"); true and yes are always accepted too.</summary>
        public string TrueLabel { get; init; } = "Yes";

        /// <summary>Gets the word that stands for false in a flag field ("Inactive"); false and no are always accepted too.</summary>
        public string FalseLabel { get; init; } = "No";

        /// <summary>Gets the value an optional field takes when the user gave none (in canonical form), or null for no value. It is shown on the card.</summary>
        public string? DefaultValue { get; init; }

        /// <summary>
        /// Gets a value indicating whether the server fills the field after it looked the record up in the portal. The model is never told about it and may not give it; it is checked again with the rest when the change is
        /// approved.
        /// </summary>
        public bool Derived { get; init; }

        /// <summary>
        /// Gets a value indicating whether a flag field the model may set can only be true. Used for a status the chat must never switch off (a new record is always created Active): a false value is a problem, and the
        /// restricted-activity registry refuses a catalog action that has a settable status flag without it. It does not apply to a derived value, which the server copies back from the portal unchanged.
        /// </summary>
        public bool TrueOnly { get; init; }

        /// <summary>Gets a value indicating whether the card leaves the field out (a value that is sent back unchanged and that the user did not ask to change).</summary>
        public bool CardHidden { get; init; }

        /// <summary>Gets the most rows a <see cref="AIActionFieldType.Members"/> field holds (the real endpoint's limit).</summary>
        public int MaxItems { get; init; }

        /// <summary>Gets the name of the date field before which a member may not join (the establishment date), or null.</summary>
        public string? JoinNotBefore { get; init; }

        /// <summary>Gets a value indicating whether the field is only used to find the record (a change of an existing record) and is not part of the body that is sent to the portal.</summary>
        public bool NotSent { get; init; }

        /// <summary>
        /// Gets a value indicating whether the server fills the field with the current UTC instant (<c>yyyy-MM-ddTHH:mm:ssZ</c>) when the request is resolved (the "published from" instant of a draft). Only a derived text field
        /// may carry it; the model never gives it.
        /// </summary>
        public bool FillNow { get; init; }
    }

    /// <summary>
    /// A field the user names in words and the server turns into the portal's own record: the model gives the NAME of a category, publication or issuer, the server reads the portal's own options list with the user's token and
    /// keeps the id of the one record whose name fits. The id is a derived field of the action (never given by the model); the card shows the portal's own name.
    /// </summary>
    public sealed class AIActionNameLookup
    {
        /// <summary>Gets the name of the text field the model fills (the card shows it; it is not sent to the portal).</summary>
        public required string NameField { get; init; }

        /// <summary>Gets the name of the derived number field that receives the id of the record found (it is sent to the portal).</summary>
        public required string IdField { get; init; }

        /// <summary>Gets the route of the portal's options list (GET, no query); fixed in the catalog like every route.</summary>
        public required string OptionsRoute { get; init; }

        /// <summary>Gets the property of the options answer that holds the list (for example <c>categories</c>), matched without regard to case.</summary>
        public required string ListProperty { get; init; }

        /// <summary>Gets the lower-case singular word for the kind of record in the messages to the model ("category").</summary>
        public required string Noun { get; init; }
    }

    /// <summary>
    /// How the chat changes an EXISTING record of a page: the record is found by its current name in the portal's own list, read with the user's own token, and the complete body of the portal's update endpoint is composed from
    /// what the portal holds with only the values the user gave replaced. The routes are fixed in the catalog like the route of the change.
    /// </summary>
    public sealed class AIActionEdit
    {
        /// <summary>The name of the field that holds the current name of the record to change (the model gives it; it is not sent to the portal).</summary>
        public const string FindField = "find";

        /// <summary>The name of the field that holds the id of the record (filled by the server from the portal's own list).</summary>
        public const string IdField = "id";

        /// <summary>Gets the route that lists the records by a search text (GET, query pageNumber, pageSize and search).</summary>
        public required string ListRoute { get; init; }

        /// <summary>Gets the route that reads one record with all the values of its update body (GET, query id).</summary>
        public required string DetailRoute { get; init; }

        /// <summary>Gets the lower-case singular word for the kind of record in the messages to the model ("vicariate").</summary>
        public required string Noun { get; init; }
    }

    /// <summary>
    /// The routes the server reads, with the user's own token, to resolve what the model named: the people and the roles of the portal and, for a change of an existing record, the record itself. They are fixed in the
    /// catalog like the route of the change.
    /// </summary>
    public sealed class AIActionLookup
    {
        /// <summary>Gets the route that lists the roles and searches the active people a member may be chosen from (GET, query search and pageSize).</summary>
        public required string OptionsRoute { get; init; }

        /// <summary>Gets the route that lists the records by a search text (GET, query pageNumber, pageSize and search), or null when the action creates a record.</summary>
        public string? ListRoute { get; init; }

        /// <summary>Gets the route that reads one record with its members (GET, query id), or null when the action creates a record.</summary>
        public string? DetailRoute { get; init; }

        /// <summary>Gets the lower-case singular word for the kind of record in the messages to the model ("commission").</summary>
        public required string Noun { get; init; }
    }

    /// <summary>
    /// One person the model named for a members field: the name as the user said it and the office-bearer role, both still words (the server resolves them).
    /// </summary>
    public sealed class AIActionMemberRequest
    {
        /// <summary>Gets the name of the person as the model wrote it.</summary>
        public required string Name { get; init; }

        /// <summary>Gets the name of the office-bearer role as the model wrote it.</summary>
        public required string Role { get; init; }
    }

    /// <summary>
    /// One member of a members field after it was resolved: the portal's own ids and the names the card shows. A row with an <see cref="Id"/> is an existing member that is kept; a row without one is added. This is the
    /// canonical form that is frozen, hashed and sent.
    /// </summary>
    public sealed class AIActionMemberRow
    {
        /// <summary>Gets or sets the id of an existing member row (kept with its history), or null for a new member.</summary>
        public int? Id { get; set; }

        /// <summary>Gets or sets the account of the person, as the portal's options list gave it.</summary>
        public int UserId { get; set; }

        /// <summary>Gets or sets the name of the person as the portal shows it.</summary>
        public string Person { get; set; } = string.Empty;

        /// <summary>Gets or sets the office-bearer role, as the portal's options list gave it.</summary>
        public int RoleId { get; set; }

        /// <summary>Gets or sets the name of the role as the portal shows it.</summary>
        public string Role { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of joining, yyyy-MM-dd.</summary>
        public string DateFrom { get; set; } = string.Empty;

        /// <summary>Gets or sets the date of exit, yyyy-MM-dd, or null (present exactly when the status is Exit).</summary>
        public string? DateTo { get; set; }

        /// <summary>Gets or sets the status: 1 Active, 2 Inactive, 3 Exit.</summary>
        public int Status { get; set; } = 1;
    }

    /// <summary>
    /// A rule between two date fields: the later one may not be before the earlier one.
    /// </summary>
    public sealed class AIActionDateOrder
    {
        /// <summary>Gets the field that may not be earlier.</summary>
        public required string Later { get; init; }

        /// <summary>Gets the field it is compared with.</summary>
        public required string Earlier { get; init; }
    }

    /// <summary>
    /// One action in the code registry (<c>AIActionCatalog</c>): a create or add of the real portal API, the right it needs and its fields. An action exists only here; the model can name nothing else. There is no update and no
    /// delete action.
    /// </summary>
    public sealed class AIActionDefinition
    {
        /// <summary>Gets the action code, the name the model uses (letters only).</summary>
        public required string Code { get; init; }

        /// <summary>Gets the portal the action belongs to: diocese or parish.</summary>
        public required string Portal { get; init; }

        /// <summary>Gets the title of the approval card (Title Case), for example "New Announcement".</summary>
        public required string Title { get; init; }

        /// <summary>Gets the one-line purpose, in English, written for the model.</summary>
        public required string Description { get; init; }

        /// <summary>Gets the route of the real portal endpoint, relative to the API address (for example api/v1/Announcement/SaveAnnouncement).</summary>
        public required string Route { get; init; }

        /// <summary>Gets the HTTP method of the call that makes the action: a POST for a create, a PUT for the composed add-members action.</summary>
        public AIPortalApiMethod Method { get; init; } = AIPortalApiMethod.Post;

        /// <summary>Gets the lookups the server makes at proposal time to resolve the people the model named, or null when the action has no members field.</summary>
        public AIActionLookup? Lookup { get; init; }

        /// <summary>Gets how an existing record is found and read when the action changes one, or null for a create or add.</summary>
        public AIActionEdit? Edit { get; init; }

        /// <summary>Gets the fields the user names in words that the server resolves against the portal's own options lists (a category, a publication, an issuer); empty when the action has none.</summary>
        public IReadOnlyList<AIActionNameLookup> NameLookups { get; init; } = [];

        /// <summary>Gets the menu feature of the portal on which the user's role needs the Read/Write right.</summary>
        public required int FeatureId { get; init; }

        /// <summary>Gets the name of the portal page (Title Case) a person opens to make the same change by hand; the access notice names it when the role has no Read/Write right on it.</summary>
        public string PageTitle { get; init; } = string.Empty;

        /// <summary>Gets the lower-case words people use for what the action changes (for example announcement, deanery); the access notice looks for them in a message that asks for a change.</summary>
        public IReadOnlyList<string> Nouns { get; init; } = [];

        /// <summary>Gets the fields, in the order of the form and of the card.</summary>
        public required IReadOnlyList<AIActionField> Fields { get; init; }

        /// <summary>Gets the name of the field whose value follows the title on the card; null for the title alone.</summary>
        public string? TitleField { get; init; }

        /// <summary>Gets the date rules between fields.</summary>
        public IReadOnlyList<AIActionDateOrder> DateOrders { get; init; } = [];

        /// <summary>
        /// Returns the fields the model may give as single values: not the fields the server derives and not the members field (the model names the people in a list of its own, <see cref="AIActionMemberRequest"/>).
        /// </summary>
        /// <returns>The fields the model writes as single values.</returns>
        public IReadOnlyList<AIActionField> GetRequestedFields()
        {
            return [.. Fields.Where(field => !field.Derived && field.Type != AIActionFieldType.Members)];
        }

        /// <summary>
        /// Returns a copy of the action that holds only the fields the model writes as single values (see <see cref="GetRequestedFields"/>), so the values the model gave can be checked before the server resolves the people and
        /// derives the rest.
        /// </summary>
        /// <returns>The action with the requested fields only.</returns>
        public AIActionDefinition ToRequestView()
        {
            return new AIActionDefinition { Code = Code, Portal = Portal, Title = Title, Description = Description, Route = Route, Method = Method, Lookup = Lookup, Edit = Edit, NameLookups = NameLookups, FeatureId = FeatureId, Fields = GetRequestedFields(), TitleField = TitleField, DateOrders = DateOrders };
        }

        /// <summary>
        /// Returns whether a person can fill the action in on an in-chat form: every field is a single value the user types or picks. An action with a members field or a field the server derives needs the portal lookups of the
        /// chat and is only prepared through the conversation.
        /// </summary>
        /// <returns>True when the action has a form.</returns>
        public bool HasForm()
        {
            return Lookup is null && Edit is null && Fields.All(field => !field.Derived && field.Type != AIActionFieldType.Members);
        }

        /// <summary>
        /// Returns the field that holds the members, or null when the action has none.
        /// </summary>
        /// <returns>The members field, or null.</returns>
        public AIActionField? GetMembersField()
        {
            return Fields.FirstOrDefault(field => field.Type == AIActionFieldType.Members);
        }
    }

    /// <summary>
    /// A validated proposal: the action and the canonical value of every field that has one (text, as the frozen payload keeps it).
    /// </summary>
    public sealed class AIActionRequest
    {
        /// <summary>Gets the action the model asked for (an action that is offered to the user).</summary>
        public required AIActionDefinition Action { get; init; }

        /// <summary>Gets the canonical values by field name: text trimmed, a date as yyyy-MM-dd, a number or flag in invariant text, a choice as its label, the members as the JSON text of their resolved rows.</summary>
        public required IReadOnlyDictionary<string, string> Fields { get; init; }

        /// <summary>Gets the people the model named for the members field, not yet resolved; empty once the request is resolved (the resolved rows are then in <see cref="Fields"/>).</summary>
        public IReadOnlyList<AIActionMemberRequest> Members { get; init; } = [];
    }

    /// <summary>
    /// The result of checking the values of an action: the canonical value of every field that passed, and one line per problem.
    /// </summary>
    public sealed class AIActionCanonicalResult
    {
        /// <summary>Gets or sets the canonical values by field name.</summary>
        public required IReadOnlyDictionary<string, string> Values { get; set; }

        /// <summary>Gets or sets the problems, one line each; empty when every value is acceptable.</summary>
        public required List<string> Problems { get; set; }
    }

    /// <summary>
    /// What the reply of the model is, as far as actions go.
    /// </summary>
    public enum AIActionParseKind
    {
        /// <summary>The reply holds no action request: an ordinary answer (or a question to the user).</summary>
        NoRequest = 0,

        /// <summary>The reply holds exactly one valid request.</summary>
        Request = 1,

        /// <summary>The reply looks like an action request but cannot be used; nothing is created.</summary>
        Invalid = 2,

        /// <summary>The reply holds exactly one valid choice (a question with two to four options) for the user.</summary>
        Ask = 3,

        /// <summary>The reply held a choice that is not fully valid but has a usable question: only the question is shown, as plain text.</summary>
        PlainText = 4
    }

    /// <summary>
    /// The result of reading a reply of the model for an action request.
    /// </summary>
    public sealed class AIActionParseResult
    {
        /// <summary>Gets or sets what the reply is.</summary>
        public AIActionParseKind Kind { get; set; }

        /// <summary>Gets or sets the valid request (kind Request only).</summary>
        public AIActionRequest? Request { get; set; }

        /// <summary>Gets or sets the reason code (kind Invalid only, <see cref="AIActionReasons"/>).</summary>
        public string? Reason { get; set; }

        /// <summary>Gets or sets what is wrong, one line per field, written for the model (kind Invalid only; empty for a reply that cannot be read at all).</summary>
        public List<string> Problems { get; set; } = [];

        /// <summary>Gets or sets the action the reply named, when it is an offered one (so the feedback can name it).</summary>
        public string? ActionCode { get; set; }

        /// <summary>Gets or sets the valid choice (kind Ask only).</summary>
        public AIChoiceSetResult? Choices { get; set; }

        /// <summary>Gets or sets the text to show instead of the reply (kind PlainText only: the question of a choice that could not be used whole).</summary>
        public string? Text { get; set; }
    }

    /// <summary>
    /// What the service needs to store one proposal as an approval card.
    /// </summary>
    public sealed class AIActionProposalRequest
    {
        /// <summary>Gets or sets the AI account of the user.</summary>
        public int AccountId { get; set; }

        /// <summary>Gets or sets the conversation the proposal belongs to.</summary>
        public long ConversationId { get; set; }

        /// <summary>Gets or sets the assistant message the card follows, or null.</summary>
        public long? MessageId { get; set; }

        /// <summary>Gets or sets the portal from the token: diocese or parish.</summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>Gets or sets the validated request.</summary>
        public required AIActionRequest Request { get; set; }
    }

    /// <summary>
    /// What the portal API answered to an approved change: its HTTP status and, read from its ResultArgs envelope, its own message and the new id. The message is the API's, shown to the user unchanged.
    /// </summary>
    public sealed class AIPortalApiResponse
    {
        /// <summary>Gets or sets a value indicating whether the portal answered at all (false for a timeout, a refused connection or an unusable answer).</summary>
        public bool Answered { get; set; }

        /// <summary>Gets or sets the HTTP status the portal answered, or 0 when it did not answer.</summary>
        public int HttpStatus { get; set; }

        /// <summary>Gets or sets the message of the portal API, or null when the answer held none.</summary>
        public string? Message { get; set; }

        /// <summary>Gets or sets the new id read from the answer data, or null.</summary>
        public string? NewId { get; set; }

        /// <summary>Gets or sets the answer data (the resultData of the envelope) as JSON text when it is an object or an array, or null. Only the reads of the server use it.</summary>
        public string? Data { get; set; }

        /// <summary>Gets a value indicating whether the portal accepted the change (an answer with a 2xx status).</summary>
        public bool Succeeded => Answered && HttpStatus is >= 200 and < 300;
    }

    /// <summary>
    /// What the portal API client sends: the portal, the fixed route of a catalog action and the JSON body built from the frozen payload.
    /// </summary>
    public sealed class AIPortalApiRequest
    {
        /// <summary>Gets or sets the portal from the token: diocese or parish.</summary>
        public string Portal { get; set; } = string.Empty;

        /// <summary>Gets or sets the route of the catalog action (relative to the address of the portal API).</summary>
        public string Route { get; set; } = string.Empty;

        /// <summary>Gets or sets the HTTP method (a POST unless the catalog says otherwise).</summary>
        public AIPortalApiMethod Method { get; set; } = AIPortalApiMethod.Post;

        /// <summary>Gets or sets the JSON body (empty for a GET).</summary>
        public string Body { get; set; } = string.Empty;

        /// <summary>Gets or sets the query string values of a GET; each value is encoded when the address is built.</summary>
        public IReadOnlyList<KeyValuePair<string, string>> Query { get; set; } = [];
    }
}
