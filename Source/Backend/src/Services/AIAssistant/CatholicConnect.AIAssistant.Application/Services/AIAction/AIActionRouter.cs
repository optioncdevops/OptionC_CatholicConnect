namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The provider-agnostic router of the actions: it writes the actions block of the prompt (only the actions this portal and role may make) and reads the model's reply defensively. The model is asked either to answer
    /// (also to ask the user for a missing value) or to reply with ONE strict JSON line naming an action and its fields; nothing depends on the native function calling of any provider. The parser tolerates code fences and text around
    /// the line, and refuses everything else: an action that is not offered, a field that is not the action's, a missing required value, a value of the wrong kind, too long or outside its format or range, a duplicate, or more than
    /// one request. A request that cannot be read with certainty creates nothing. Pure functions, no state.
    /// </summary>
    public static partial class AIActionRouter
    {
        /// <summary>The time a pattern match may take, in milliseconds.</summary>
        public const int MatchTimeoutMilliseconds = 250;

        /// <summary>The deepest nesting of an action request that is read (the request has two levels).</summary>
        public const int MaxJsonDepth = 8;

        /// <summary>A reply that holds a quoted "action" or "ask" key (double, single or back quotes): it looks like an action request or a choice even when it cannot be read.</summary>
        [GeneratedRegex(@"[""'`](action|ask)[""'`]\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex ActionKeyRegex { get; }

        /// <summary>Markup, an address or a link in a text the user would read as a question or an option: not plain text.</summary>
        [GeneratedRegex(@"[<>]|://|\bwww\.|\bmailto:|\bjavascript:|\]\(", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex LinkOrMarkupRegex { get; }

        /// <summary>
        /// Builds the actions block of the prompt: when and how to prepare an action, the date of today, the actions this user may make with their fields, and the changes the user's role may not make.
        /// </summary>
        /// <param name="offered">The actions offered to this user (not empty).</param>
        /// <param name="notAllowed">The actions of the portal the user's role may not make; may be empty.</param>
        /// <param name="today">The date of today.</param>
        /// <returns>The text of the block.</returns>
        public static string BuildActionsBlock(IReadOnlyList<AIActionDefinition> offered, IReadOnlyList<AIActionDefinition> notAllowed, DateOnly today)
        {
            ArgumentNullException.ThrowIfNull(offered);
            ArgumentNullException.ThrowIfNull(notAllowed);
            var lines = new List<string>
            {
                AIActionPrompt.ActionsLead,
                $"{AIActionPrompt.TodayLead}{today.ToString(AIActionRequestLimits.DateFormat, CultureInfo.InvariantCulture)}{AIActionPrompt.TodayTail}",
                AIActionPrompt.ActionListLead
            };
            lines.AddRange(offered.Select(action => $"- {action.Code}{(action.HasForm() ? AIActionPrompt.FormMark : string.Empty)}: {action.Description} Fields: {string.Join("; ", action.Fields.Where(field => !field.Derived).Select(DescribeField))}."));
            if (notAllowed.Count > 0)
            {
                lines.Add($"{AIActionPrompt.NotAllowedLead}{string.Join(", ", notAllowed.Select(action => action.Title))}.");
            }

            return string.Join('\n', lines);
        }

        /// <summary>
        /// Describes one field in one short phrase for the actions block: its name, its kind and limits, and whether it is required.
        /// </summary>
        /// <param name="field">The field.</param>
        /// <returns>The phrase, for example "title (text, at most 200 characters, required)".</returns>
        public static string DescribeField(AIActionField field)
        {
            ArgumentNullException.ThrowIfNull(field);
            string need = field.Required ? "required" : "optional";
            string detail = field.Type switch
            {
                AIActionFieldType.Text => $"text, at most {field.MaxLength.ToString(CultureInfo.InvariantCulture)} characters{(field.MultiLine ? ", may have several lines" : string.Empty)}{(field.PatternHint is null ? string.Empty : $", written like {field.PatternHint}")}",
                AIActionFieldType.Number => $"whole number from {field.Min.ToString(CultureInfo.InvariantCulture)} to {field.Max.ToString(CultureInfo.InvariantCulture)}",
                AIActionFieldType.Bool when field.DefaultValue is null && field.TrueLabel == AIActionRequestLimits.DefaultTrueLabel => "true or false",
                AIActionFieldType.Bool when field.TrueOnly => $"{field.TrueLabel} only (always {field.TrueLabel}; leave it out)",
                AIActionFieldType.Bool => $"one of: {field.TrueLabel}, {field.FalseLabel}{(field.DefaultValue is null ? string.Empty : $", default {(field.DefaultValue == AIActionRequestLimits.TrueText ? field.TrueLabel : field.FalseLabel)}")}",
                AIActionFieldType.Date => $"date as the user wrote it{(field.NotInFuture ? ", not later than today" : string.Empty)}",
                AIActionFieldType.Choice => $"one of: {string.Join(", ", field.Options.Select(option => option.Label))}",
                AIActionFieldType.Members => $"list of {{\"name\":\"person's full name\",\"role\":\"office-bearer role\"}}, at most {AIActionRequestLimits.MaxNewMembers.ToString(CultureInfo.InvariantCulture)}",
                _ => string.Empty
            };
            return $"{field.Name} ({detail}, {need})";
        }

        /// <summary>
        /// Reads a reply of the model. A reply with no action request is an ordinary answer (NoRequest), also a question to the user. A reply with exactly one valid request for an offered action gives the validated request with
        /// the canonical value of every field. A reply that looks like an action request but cannot be used is Invalid with a reason code and, for a request that names an offered action, the problems found (one line per field),
        /// and nothing is created.
        /// </summary>
        /// <param name="text">The reply of the model.</param>
        /// <param name="offered">The actions offered to this user.</param>
        /// <param name="today">The date of today (the latest date a "not in the future" field may hold).</param>
        /// <returns>What the reply is, the request when valid, and the reason and the problems when invalid.</returns>
        public static AIActionParseResult Parse(string? text, IReadOnlyList<AIActionDefinition> offered, DateOnly today)
        {
            ArgumentNullException.ThrowIfNull(offered);
            if (string.IsNullOrWhiteSpace(text))
            {
                return new AIActionParseResult { Kind = AIActionParseKind.NoRequest };
            }

            bool looksLikeRequest = ActionKeyRegex.IsMatch(text);
            if (text.Length > AIActionRequestLimits.RequestMaxLength)
            {
                return looksLikeRequest ? Invalid(AIActionReasons.Malformed) : new AIActionParseResult { Kind = AIActionParseKind.NoRequest };
            }

            var candidates = new List<JsonDocument>();
            try
            {
                foreach (string objectText in AIDataToolRouter.FindJsonObjects(text))
                {
                    try
                    {
                        var document = JsonDocument.Parse(objectText, new JsonDocumentOptions { MaxDepth = MaxJsonDepth });
                        if (document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.EnumerateObject().Any(property => property.Name.Equals(AIActionRequestLimits.ActionProperty, StringComparison.OrdinalIgnoreCase) || property.Name.Equals(AIActionRequestLimits.AskProperty, StringComparison.OrdinalIgnoreCase)))
                        {
                            candidates.Add(document);
                        }
                        else
                        {
                            document.Dispose();
                        }
                    }
                    catch (JsonException)
                    {
                        looksLikeRequest |= ActionKeyRegex.IsMatch(objectText);
                    }
                }

                if (candidates.Count == 0)
                {
                    return looksLikeRequest ? Invalid(AIActionReasons.Malformed) : new AIActionParseResult { Kind = AIActionParseKind.NoRequest };
                }

                return candidates.Count > 1 ? Invalid(AIActionReasons.Multiple) : Validate(candidates[0].RootElement, offered, today);
            }
            finally
            {
                foreach (var document in candidates)
                {
                    document.Dispose();
                }
            }
        }

        /// <summary>
        /// Checks one parsed request object against the offered actions: only the properties action and fields, an action that is offered, only the fields the action lists, each once, and every value checked by
        /// <see cref="Canonicalize"/>.
        /// </summary>
        /// <param name="root">The root object of the request.</param>
        /// <param name="offered">The actions offered to this user.</param>
        /// <param name="today">The date of today.</param>
        /// <returns>The valid request, or Invalid with the reason code and the problems.</returns>
        public static AIActionParseResult Validate(JsonElement root, IReadOnlyList<AIActionDefinition> offered, DateOnly today)
        {
            ArgumentNullException.ThrowIfNull(offered);
            if (root.EnumerateObject().Any(property => property.Name == AIActionRequestLimits.AskProperty))
            {
                return ValidateAsk(root);
            }

            string? actionName = null;
            JsonElement? fields = null;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in root.EnumerateObject())
            {
                if (!seen.Add(property.Name))
                {
                    return Invalid(AIActionReasons.UnknownProperty);
                }

                if (property.Name == AIActionRequestLimits.ActionProperty)
                {
                    if (property.Value.ValueKind != JsonValueKind.String)
                    {
                        return Invalid(AIActionReasons.UnknownAction);
                    }

                    actionName = property.Value.GetString();
                }
                else if (property.Name == AIActionRequestLimits.FieldsProperty)
                {
                    if (property.Value.ValueKind is not (JsonValueKind.Object or JsonValueKind.Null))
                    {
                        return Invalid(AIActionReasons.InvalidField);
                    }

                    fields = property.Value.ValueKind == JsonValueKind.Object ? property.Value : null;
                }
                else
                {
                    return Invalid(AIActionReasons.UnknownProperty);
                }
            }

            var action = offered.FirstOrDefault(item => string.Equals(item.Code, actionName, StringComparison.Ordinal));
            if (action is null)
            {
                return Invalid(AIActionReasons.UnknownAction);
            }

            var raw = new Dictionary<string, string?>(StringComparer.Ordinal);
            var problems = new List<string>();
            var seenFields = new HashSet<string>(StringComparer.Ordinal);
            List<JsonProperty> given = fields is null ? [] : [.. fields.Value.EnumerateObject()];
            string reason = AIActionReasons.InvalidField;
            var membersField = action.GetMembersField();
            var memberRequests = new List<AIActionMemberRequest>();
            foreach (var field in given)
            {
                if (!seenFields.Add(field.Name))
                {
                    problems.Add($"{field.Name}: given twice");
                }
                else if (!action.Fields.Any(item => !item.Derived && string.Equals(item.Name, field.Name, StringComparison.Ordinal)))
                {
                    problems.Add($"{field.Name}: is not a field of {action.Code}");
                    reason = AIActionReasons.UnknownField;
                }
                else if (membersField is not null && string.Equals(membersField.Name, field.Name, StringComparison.Ordinal))
                {
                    if (field.Value.ValueKind == JsonValueKind.Array)
                    {
                        problems.AddRange(ReadMemberRequests(field.Name, field.Value, memberRequests));
                    }
                    else if (field.Value.ValueKind != JsonValueKind.Null)
                    {
                        problems.Add($"{field.Name}: must be a list of people, each with a name and a role");
                    }
                }
                else
                {
                    var kind = field.Value.ValueKind;
                    if (kind == JsonValueKind.String)
                    {
                        raw[field.Name] = field.Value.GetString();
                    }
                    else if (kind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
                    {
                        raw[field.Name] = field.Value.GetRawText();
                    }
                    else if (kind != JsonValueKind.Null)
                    {
                        problems.Add($"{field.Name}: must be one single value");
                    }
                }
            }

            var checkedValues = Canonicalize(action.ToRequestView(), raw, today);
            problems.AddRange(checkedValues.Problems);
            if (membersField is { Required: true } && memberRequests.Count == 0 && !problems.Any(problem => problem.StartsWith($"{membersField.Name}", StringComparison.Ordinal)))
            {
                problems.Add($"{membersField.Name}: required, missing");
            }

            if (problems.Count > 0)
            {
                return new AIActionParseResult { Kind = AIActionParseKind.Invalid, Reason = reason, Problems = problems, ActionCode = action.Code };
            }

            return new AIActionParseResult { Kind = AIActionParseKind.Request, Request = new AIActionRequest { Action = action, Fields = checkedValues.Values, Members = memberRequests }, ActionCode = action.Code };
        }

        /// <summary>
        /// Reads the list of people the model named for a members field: an array of objects that hold exactly a name and a role, both plain short text, at most <see cref="AIActionRequestLimits.MaxNewMembers"/> of them. The names
        /// are words, never ids: the server resolves them against the portal.
        /// </summary>
        /// <param name="fieldName">The name of the field (for the problems).</param>
        /// <param name="array">The JSON array.</param>
        /// <param name="requests">The list the valid people are added to.</param>
        /// <returns>One line per problem; empty when the list is usable.</returns>
        public static List<string> ReadMemberRequests(string fieldName, JsonElement array, List<AIActionMemberRequest> requests)
        {
            ArgumentNullException.ThrowIfNull(requests);
            var problems = new List<string>();
            int count = array.GetArrayLength();
            if (count is 0 or > AIActionRequestLimits.MaxNewMembers)
            {
                problems.Add($"{fieldName}: give from 1 to {AIActionRequestLimits.MaxNewMembers.ToString(CultureInfo.InvariantCulture)} people");
                return problems;
            }

            int position = 0;
            foreach (var item in array.EnumerateArray())
            {
                position++;
                string at = $"{fieldName}[{position.ToString(CultureInfo.InvariantCulture)}]";
                string? name = null;
                string? role = null;
                bool shapeOk = item.ValueKind == JsonValueKind.Object;
                if (shapeOk)
                {
                    foreach (var property in item.EnumerateObject())
                    {
                        if (property.Name == "name" && property.Value.ValueKind == JsonValueKind.String && name is null)
                        {
                            name = property.Value.GetString();
                        }
                        else if (property.Name == "role" && property.Value.ValueKind == JsonValueKind.String && role is null)
                        {
                            role = property.Value.GetString();
                        }
                        else
                        {
                            shapeOk = false;
                        }
                    }
                }

                name = name is null ? null : string.Join(' ', name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                role = role is null ? null : string.Join(' ', role.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                if (!shapeOk || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(role))
                {
                    problems.Add($"{at}: must be an object with exactly a \"name\" and a \"role\"");
                }
                else if (name.Length > AIActionRequestLimits.MemberWordMaxLength || role.Length > AIActionRequestLimits.MemberWordMaxLength || AIActionMembers.HasControl(name) || AIActionMembers.HasControl(role) || LinkOrMarkupRegex.IsMatch(name) || LinkOrMarkupRegex.IsMatch(role))
                {
                    problems.Add($"{at}: the name and the role must be short plain text");
                }
                else
                {
                    requests.Add(new AIActionMemberRequest { Name = name, Role = role });
                }
            }

            return problems;
        }

        /// <summary>
        /// Checks the choice the model offered: the root holds only the "ask" property, and that is an object with a question and two to four options. A valid choice gives kind Ask. A choice that is not valid but has a usable
        /// question (plain text, at most 200 characters) is dropped to that question as plain text (kind PlainText); anything else is Invalid. A choice is plain text only: no markup, no link, no control character.
        /// </summary>
        /// <param name="root">The root object of the reply.</param>
        /// <returns>The valid choice, the plain question, or Invalid.</returns>
        public static AIActionParseResult ValidateAsk(JsonElement root)
        {
            string? question = null;
            JsonElement? options = null;
            JsonElement? ask = null;
            foreach (var property in root.EnumerateObject())
            {
                if (property.Name != AIActionRequestLimits.AskProperty || ask is not null)
                {
                    return Invalid(AIActionReasons.UnknownProperty);
                }

                ask = property.Value;
            }

            if (ask is not { ValueKind: JsonValueKind.Object })
            {
                return Invalid(AIActionReasons.InvalidChoices);
            }

            bool shapeOk = true;
            foreach (var property in ask.Value.EnumerateObject())
            {
                if (property.Name == "question" && property.Value.ValueKind == JsonValueKind.String && question is null)
                {
                    question = property.Value.GetString();
                }
                else if (property.Name == "options" && property.Value.ValueKind == JsonValueKind.Array && options is null)
                {
                    options = property.Value;
                }
                else
                {
                    shapeOk = false;
                }
            }

            question = question is null ? null : string.Join(' ', question.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if (string.IsNullOrEmpty(question) || question.Length > AIActionRequestLimits.AskQuestionMaxLength || AIActionMembers.HasControl(question) || LinkOrMarkupRegex.IsMatch(question))
            {
                return Invalid(AIActionReasons.InvalidChoices);
            }

            var parsed = new List<AIChoiceOptionResult>();
            bool optionsOk = shapeOk && options is not null && options.Value.GetArrayLength() is >= AIActionRequestLimits.AskMinOptions and <= AIActionRequestLimits.AskMaxOptions;
            if (optionsOk)
            {
                foreach (var item in options!.Value.EnumerateArray())
                {
                    string? label = null;
                    string? description = null;
                    bool recommended = false;
                    bool itemOk = item.ValueKind == JsonValueKind.Object;
                    if (itemOk)
                    {
                        foreach (var property in item.EnumerateObject())
                        {
                            if (property.Name == "label" && property.Value.ValueKind == JsonValueKind.String && label is null)
                            {
                                label = property.Value.GetString();
                            }
                            else if (property.Name == "description" && property.Value.ValueKind == JsonValueKind.String && description is null)
                            {
                                description = property.Value.GetString();
                            }
                            else if (property.Name == "recommended" && property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                            {
                                recommended = property.Value.GetBoolean();
                            }
                            else
                            {
                                itemOk = false;
                            }
                        }
                    }

                    label = label is null ? null : string.Join(' ', label.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                    description = description is null ? string.Empty : string.Join(' ', description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                    if (!itemOk || string.IsNullOrEmpty(label) || label.Length > AIActionRequestLimits.AskLabelMaxLength || description.Length > AIActionRequestLimits.AskDescriptionMaxLength
                        || AIActionMembers.HasControl(label) || AIActionMembers.HasControl(description) || LinkOrMarkupRegex.IsMatch(label) || LinkOrMarkupRegex.IsMatch(description))
                    {
                        optionsOk = false;
                        break;
                    }

                    parsed.Add(new AIChoiceOptionResult { Label = label, Description = description, Recommended = recommended });
                }
            }

            if (!optionsOk || parsed.Count(option => option.Recommended) > 1 || parsed.Select(option => option.Label).Distinct(StringComparer.OrdinalIgnoreCase).Count() != parsed.Count)
            {
                return new AIActionParseResult { Kind = AIActionParseKind.PlainText, Text = question, Reason = AIActionReasons.InvalidChoices };
            }

            return new AIActionParseResult { Kind = AIActionParseKind.Ask, Choices = new AIChoiceSetResult { Question = question, Options = parsed } };
        }

        /// <summary>
        /// Checks the values of an action against its field definitions and writes the canonical form: text trimmed and its line breaks normalised, a date as yyyy-MM-dd, a number or flag in invariant text, a choice as its label.
        /// Used for the reply of the model and again for the frozen payload before it is sent, so the rule is the same at both moments. A missing required value, a value of the wrong kind, too long, outside its format or range, a
        /// date in the future where that is not allowed, and a date before the date it must follow are each one problem.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="raw">The values by field name as text; a field that is absent or null is missing.</param>
        /// <param name="today">The date of today.</param>
        /// <returns>The canonical values of the fields that have one, and the problems (one line each).</returns>
        public static AIActionCanonicalResult Canonicalize(AIActionDefinition action, IReadOnlyDictionary<string, string?> raw, DateOnly today)
        {
            ArgumentNullException.ThrowIfNull(action);
            ArgumentNullException.ThrowIfNull(raw);
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            var problems = new List<string>();
            var dates = new Dictionary<string, DateOnly>(StringComparer.Ordinal);
            foreach (var field in action.Fields)
            {
                raw.TryGetValue(field.Name, out string? given);
                string text = given is null ? string.Empty : given.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();
                if (text.Length == 0)
                {
                    if (field.DefaultValue is not null)
                    {
                        values[field.Name] = field.DefaultValue;
                    }
                    else if (field.Required)
                    {
                        problems.Add($"{field.Name}: required, missing");
                    }

                    continue;
                }

                switch (field.Type)
                {
                    case AIActionFieldType.Text:
                        text = string.Join('\n', text.Split('\n').Select(line => line.Trim()));
                        while (text.Contains("\n\n\n", StringComparison.Ordinal))
                        {
                            text = text.Replace("\n\n\n", "\n\n", StringComparison.Ordinal);
                        }

                        if (text.Any(character => (character == '\n' && !field.MultiLine) || (character != '\n' && char.IsControl(character)) || char.GetUnicodeCategory(character) is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator))
                        {
                            problems.Add($"{field.Name}: must be plain text{(field.MultiLine ? string.Empty : " on one line")}");
                        }
                        else if (!field.Derived && text.AsSpan().ContainsAny(AIActionRequestLimits.MarkupCharacters))
                        {
                            problems.Add($"{field.Name}: must be plain text without the characters < and >");
                        }
                        else if (text.Length > field.MaxLength)
                        {
                            problems.Add($"{field.Name}: too long ({text.Length.ToString(CultureInfo.InvariantCulture)} characters, at most {field.MaxLength.ToString(CultureInfo.InvariantCulture)})");
                        }
                        else if (field.Pattern is not null && !Regex.IsMatch(text, field.Pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(MatchTimeoutMilliseconds)))
                        {
                            problems.Add($"{field.Name}: not in the expected format{(field.PatternHint is null ? string.Empty : $" {field.PatternHint}")}");
                        }
                        else
                        {
                            values[field.Name] = text;
                        }

                        break;
                    case AIActionFieldType.Number:
                        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) || number < field.Min || number > field.Max)
                        {
                            problems.Add($"{field.Name}: must be a whole number from {field.Min.ToString(CultureInfo.InvariantCulture)} to {field.Max.ToString(CultureInfo.InvariantCulture)}");
                        }
                        else
                        {
                            values[field.Name] = number.ToString(CultureInfo.InvariantCulture);
                        }

                        break;
                    case AIActionFieldType.Bool:
                        if (text.Equals(AIActionRequestLimits.TrueText, StringComparison.OrdinalIgnoreCase) || text.Equals("yes", StringComparison.OrdinalIgnoreCase) || text.Equals(field.TrueLabel, StringComparison.OrdinalIgnoreCase))
                        {
                            values[field.Name] = AIActionRequestLimits.TrueText;
                        }
                        else if (field.TrueOnly && !field.Derived && (text.Equals(AIActionRequestLimits.FalseText, StringComparison.OrdinalIgnoreCase) || text.Equals("no", StringComparison.OrdinalIgnoreCase) || text.Equals(field.FalseLabel, StringComparison.OrdinalIgnoreCase)))
                        {
                            problems.Add($"{field.Name}: the chat always creates it {field.TrueLabel}; it cannot be set to {field.FalseLabel} (the user can change it on the portal page)");
                        }
                        else if (text.Equals(AIActionRequestLimits.FalseText, StringComparison.OrdinalIgnoreCase) || text.Equals("no", StringComparison.OrdinalIgnoreCase) || text.Equals(field.FalseLabel, StringComparison.OrdinalIgnoreCase))
                        {
                            values[field.Name] = AIActionRequestLimits.FalseText;
                        }
                        else
                        {
                            problems.Add(field.TrueLabel == AIActionRequestLimits.DefaultTrueLabel ? $"{field.Name}: must be true or false" : $"{field.Name}: must be {field.TrueLabel} or {field.FalseLabel}");
                        }

                        break;
                    case AIActionFieldType.Members:
                        var rows = AIActionMembers.Parse(text);
                        var rowProblems = rows is null ? [$"{field.Name}: not a valid list of members"] : AIActionMembers.Check(rows, field, field.JoinNotBefore is not null && dates.TryGetValue(field.JoinNotBefore, out var joinFloor) ? joinFloor : null, today);
                        if (rows is null || rowProblems.Count > 0 || !string.Equals(AIActionMembers.Serialize(rows), text, StringComparison.Ordinal))
                        {
                            problems.AddRange(rowProblems.Count > 0 ? rowProblems : [$"{field.Name}: not in the canonical form"]);
                        }
                        else
                        {
                            values[field.Name] = text;
                        }

                        break;
                    case AIActionFieldType.Date:
                        if (!ConversionHelper.TryParseTypedDate(text, out var date))
                        {
                            problems.Add($"{field.Name}: must be a date written MM/dd/yyyy, dd-MMM-yyyy or {AIActionRequestLimits.DateFormat}");
                        }
                        else if (field.NotInFuture && date > today)
                        {
                            problems.Add($"{field.Name}: may not be later than today");
                        }
                        else
                        {
                            values[field.Name] = date.ToString(AIActionRequestLimits.DateFormat, CultureInfo.InvariantCulture);
                            dates[field.Name] = date;
                        }

                        break;
                    case AIActionFieldType.Choice:
                        var option = field.Options.FirstOrDefault(item => string.Equals(item.Label, text, StringComparison.OrdinalIgnoreCase));
                        if (option is null)
                        {
                            problems.Add($"{field.Name}: must be one of {string.Join(", ", field.Options.Select(item => item.Label))}");
                        }
                        else
                        {
                            values[field.Name] = option.Label;
                        }

                        break;
                    default:
                        break;
                }
            }

            foreach (var order in action.DateOrders)
            {
                if (dates.TryGetValue(order.Later, out var later) && dates.TryGetValue(order.Earlier, out var earlier) && later < earlier)
                {
                    problems.Add($"{order.Later}: may not be before {order.Earlier}");
                }
            }

            return new AIActionCanonicalResult { Values = values, Problems = problems };
        }

        /// <summary>
        /// Writes the feedback that goes to the model as a user turn when its action request was not usable: what was wrong, and that nothing was prepared. It names the problems field by field so the model asks the user for exactly
        /// the missing values.
        /// </summary>
        /// <param name="result">The parse result (kind Invalid).</param>
        /// <returns>The text of the feedback.</returns>
        public static string BuildFeedback(AIActionParseResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            if (result.Reason == AIActionReasons.UnknownAction)
            {
                return AIActionPrompt.FeedbackUnknownAction;
            }

            if (result.Reason == AIActionReasons.InvalidChoices)
            {
                return AIActionPrompt.FeedbackChoicesUnusable;
            }

            if (result.ActionCode is null || result.Problems.Count == 0)
            {
                return AIActionPrompt.FeedbackUnreadable;
            }

            return $"{AIActionPrompt.FeedbackLead}{result.ActionCode}{AIActionPrompt.FeedbackMid}{string.Join("; ", result.Problems)}.{AIActionPrompt.FeedbackClosing}";
        }

        /// <summary>
        /// Builds an Invalid parse result.
        /// </summary>
        /// <param name="reason">The reason code (<see cref="AIActionReasons"/>).</param>
        /// <returns>The result.</returns>
        public static AIActionParseResult Invalid(string reason)
        {
            return new AIActionParseResult { Kind = AIActionParseKind.Invalid, Reason = reason };
        }
    }
}
