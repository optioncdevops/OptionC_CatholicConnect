namespace CatholicConnect.AIAssistant.Application.Services.AIDataTool
{
    /// <summary>
    /// The provider-agnostic router of the data tools: it writes the tools block of the prompt (only the tools this portal and role may use) and reads the model's reply defensively. The model is asked either to answer
    /// or to reply with ONE strict JSON line naming a tool; nothing depends on the native function calling of any provider. The parser tolerates code fences and text around the line, and refuses everything else: a tool
    /// that is not offered, a property or an argument that is not allowed, a value of the wrong type, a duplicate, or more than one request. A request that cannot be read with certainty is never run. Pure functions, no state.
    /// </summary>
    public static partial class AIDataToolRouter
    {
        /// <summary>The time a pattern match may take, in milliseconds.</summary>
        public const int MatchTimeoutMilliseconds = 250;

        /// <summary>The deepest nesting of a tool request that is read (the request has two levels).</summary>
        public const int MaxJsonDepth = 8;

        /// <summary>A reply that holds a quoted "tool" key (double, single or back quotes): it looks like a tool request even when it cannot be read.</summary>
        [GeneratedRegex(@"[""'`]tool[""'`]\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex ToolKeyRegex { get; }

        /// <summary>The characters a search text may hold: letters, accents, digits, spaces, dots, commas, apostrophes and hyphens (no wildcard, bracket, quote or control character).</summary>
        [GeneratedRegex(@"^[\p{L}\p{M}\p{N} .,'’\-]+$", RegexOptions.CultureInvariant, MatchTimeoutMilliseconds)]
        private static partial Regex SearchPatternRegex { get; }

        /// <summary>
        /// Builds the tools block of the prompt: when and how to ask for a tool, how many calls are left, and the tools this user may use with their arguments. The block is built per portal and role (the list is the
        /// result of the rights check), so a tool the role cannot read is not even named.
        /// </summary>
        /// <param name="tools">The tools offered to this user (not empty).</param>
        /// <param name="maxRows">The most rows a tool gives (the setting DataToolMaxRows).</param>
        /// <param name="callsLeft">How many tool calls the model may still make for this message.</param>
        /// <returns>The text of the block.</returns>
        public static string BuildToolsBlock(IReadOnlyList<AIDataToolDefinition> tools, int maxRows, int callsLeft)
        {
            ArgumentNullException.ThrowIfNull(tools);
            var lines = new List<string>
            {
                AIDataToolPrompt.ToolsLead,
                $"{AIDataToolPrompt.CallsLead}{callsLeft.ToString(CultureInfo.InvariantCulture)}{AIDataToolPrompt.CallsTail}",
                AIDataToolPrompt.ToolListLead
            };
            lines.AddRange(tools.Select(tool => $"- {tool.Code}: {tool.Description} Arguments: {DescribeArguments(tool, maxRows)}."));
            return string.Join('\n', lines);
        }

        /// <summary>
        /// Describes the arguments of a tool in one short phrase for the tools block.
        /// </summary>
        /// <param name="tool">The tool.</param>
        /// <param name="maxRows">The most rows a tool gives.</param>
        /// <returns>The phrase: none, or the arguments with their values.</returns>
        public static string DescribeArguments(AIDataToolDefinition tool, int maxRows)
        {
            ArgumentNullException.ThrowIfNull(tool);
            var parts = new List<string>();
            if (tool.DefaultPeriod is not null)
            {
                parts.Add($"{AIDataToolRequestLimits.PeriodArgument} ({string.Join(", ", AIDataToolRequestLimits.Periods)}; default {tool.DefaultPeriod})");
            }

            if (tool.AcceptsLimit)
            {
                parts.Add($"{AIDataToolRequestLimits.LimitArgument} (a number from 1 to {maxRows.ToString(CultureInfo.InvariantCulture)})");
            }

            if (tool.Search != AIDataToolSearchMode.None)
            {
                string need = tool.Search == AIDataToolSearchMode.Required ? "required" : "optional";
                parts.Add($"{AIDataToolRequestLimits.SearchArgument} (text of {AIDataToolRequestLimits.SearchMinLength.ToString(CultureInfo.InvariantCulture)} to {AIDataToolRequestLimits.SearchMaxLength.ToString(CultureInfo.InvariantCulture)} characters, {need})");
            }

            return parts.Count == 0 ? "none" : string.Join(", ", parts);
        }

        /// <summary>
        /// Finds the top-level JSON objects in a text: each is the substring from a opening brace to its matching closing brace, braces inside a JSON string are not counted. Code fences and any other text around
        /// the objects are ignored. An object that is never closed ends the search.
        /// </summary>
        /// <param name="text">The text, or null.</param>
        /// <returns>The object texts in order; empty when there is none.</returns>
        public static IReadOnlyList<string> FindJsonObjects(string? text)
        {
            var found = new List<string>();
            if (string.IsNullOrEmpty(text))
            {
                return found;
            }

            for (int start = 0; start < text.Length; start++)
            {
                if (text[start] != '{')
                {
                    continue;
                }

                int depth = 0;
                bool inString = false;
                bool escaped = false;
                int end = -1;
                for (int index = start; index < text.Length && end < 0; index++)
                {
                    char current = text[index];
                    if (inString)
                    {
                        if (escaped)
                        {
                            escaped = false;
                        }
                        else if (current == '\\')
                        {
                            escaped = true;
                        }
                        else if (current == '"')
                        {
                            inString = false;
                        }
                    }
                    else if (current == '"')
                    {
                        inString = true;
                    }
                    else if (current == '{')
                    {
                        depth++;
                    }
                    else if (current == '}' && --depth == 0)
                    {
                        end = index;
                    }
                }

                if (end < 0)
                {
                    break;
                }

                found.Add(text[start..(end + 1)]);
                start = end;
            }

            return found;
        }

        /// <summary>
        /// Reads a reply of the model. A reply with no tool request is an ordinary answer (NoRequest). A reply with exactly one valid request for an offered tool gives the validated request. A reply that looks like a
        /// tool request but cannot be used (junk, a tool that is not offered, an unknown or duplicate property or argument, a wrong type, a missing required argument, more than one request) is Invalid with a reason code,
        /// and nothing is run. The limit argument above the maximum is lowered to it; every other doubt refuses.
        /// </summary>
        /// <param name="text">The reply of the model.</param>
        /// <param name="offered">The tools offered to this user.</param>
        /// <param name="maxRows">The most rows a tool gives (the setting DataToolMaxRows).</param>
        /// <returns>What the reply is, the request when valid, and the reason when invalid.</returns>
        public static AIDataToolParseResult Parse(string? text, IReadOnlyList<AIDataToolDefinition> offered, int maxRows)
        {
            ArgumentNullException.ThrowIfNull(offered);
            if (string.IsNullOrWhiteSpace(text))
            {
                return new AIDataToolParseResult { Kind = AIDataToolParseKind.NoRequest };
            }

            bool looksLikeRequest = ToolKeyRegex.IsMatch(text);
            if (text.Length > AIDataToolRequestLimits.RequestMaxLength)
            {
                return looksLikeRequest ? Invalid(AIDataToolReasons.Malformed) : new AIDataToolParseResult { Kind = AIDataToolParseKind.NoRequest };
            }

            var candidates = new List<JsonDocument>();
            try
            {
                foreach (string objectText in FindJsonObjects(text))
                {
                    try
                    {
                        var document = JsonDocument.Parse(objectText, new JsonDocumentOptions { MaxDepth = MaxJsonDepth });
                        if (document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.EnumerateObject().Any(property => property.Name.Equals(AIDataToolRequestLimits.ToolProperty, StringComparison.OrdinalIgnoreCase)))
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
                        looksLikeRequest |= ToolKeyRegex.IsMatch(objectText);
                    }
                }

                if (candidates.Count == 0)
                {
                    return looksLikeRequest ? Invalid(AIDataToolReasons.Malformed) : new AIDataToolParseResult { Kind = AIDataToolParseKind.NoRequest };
                }

                if (candidates.Count > 1)
                {
                    return Invalid(AIDataToolReasons.Multiple);
                }

                return Validate(candidates[0].RootElement, offered, maxRows);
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
        /// Checks one parsed request object against the offered tools: only the properties tool and args, a tool that is offered, only the arguments the tool takes, each once and of the right type and range.
        /// </summary>
        /// <param name="root">The root object of the request.</param>
        /// <param name="offered">The tools offered to this user.</param>
        /// <param name="maxRows">The most rows a tool gives.</param>
        /// <returns>The valid request, or Invalid with the reason code.</returns>
        public static AIDataToolParseResult Validate(JsonElement root, IReadOnlyList<AIDataToolDefinition> offered, int maxRows)
        {
            ArgumentNullException.ThrowIfNull(offered);
            string? toolName = null;
            JsonElement? args = null;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in root.EnumerateObject())
            {
                if (!seen.Add(property.Name))
                {
                    return Invalid(AIDataToolReasons.Duplicate);
                }

                if (property.Name == AIDataToolRequestLimits.ToolProperty)
                {
                    if (property.Value.ValueKind != JsonValueKind.String)
                    {
                        return Invalid(AIDataToolReasons.BadArgument);
                    }

                    toolName = property.Value.GetString();
                }
                else if (property.Name == AIDataToolRequestLimits.ArgsProperty)
                {
                    if (property.Value.ValueKind is not (JsonValueKind.Object or JsonValueKind.Null))
                    {
                        return Invalid(AIDataToolReasons.BadArgument);
                    }

                    args = property.Value.ValueKind == JsonValueKind.Object ? property.Value : null;
                }
                else
                {
                    return Invalid(AIDataToolReasons.UnknownProperty);
                }
            }

            var tool = offered.FirstOrDefault(item => string.Equals(item.Code, toolName, StringComparison.Ordinal));
            if (tool is null)
            {
                return Invalid(AIDataToolReasons.UnknownTool);
            }

            string? period = null;
            int? limit = null;
            string? search = null;
            var seenArguments = new HashSet<string>(StringComparer.Ordinal);
            List<JsonProperty> arguments = args is null ? [] : [.. args.Value.EnumerateObject()];
            foreach (var argument in arguments)
            {
                if (!seenArguments.Add(argument.Name))
                {
                    return Invalid(AIDataToolReasons.Duplicate);
                }

                if (argument.Name == AIDataToolRequestLimits.PeriodArgument && tool.DefaultPeriod is not null)
                {
                    period = argument.Value.ValueKind == JsonValueKind.String ? argument.Value.GetString()?.Trim().ToLowerInvariant() : null;
                    if (period is null || !AIDataToolRequestLimits.Periods.Contains(period))
                    {
                        return Invalid(AIDataToolReasons.BadArgument);
                    }
                }
                else if (argument.Name == AIDataToolRequestLimits.LimitArgument && tool.AcceptsLimit)
                {
                    if (argument.Value.ValueKind != JsonValueKind.Number || !argument.Value.TryGetInt32(out int number) || number < 1)
                    {
                        return Invalid(AIDataToolReasons.BadArgument);
                    }

                    limit = Math.Min(number, maxRows);
                }
                else if (argument.Name == AIDataToolRequestLimits.SearchArgument && tool.Search != AIDataToolSearchMode.None)
                {
                    search = argument.Value.ValueKind == JsonValueKind.String ? argument.Value.GetString()?.Trim() : null;
                    if (search is null || search.Length < AIDataToolRequestLimits.SearchMinLength || search.Length > AIDataToolRequestLimits.SearchMaxLength || !SearchPatternRegex.IsMatch(search))
                    {
                        return Invalid(AIDataToolReasons.BadArgument);
                    }
                }
                else
                {
                    return Invalid(AIDataToolReasons.UnknownArgument);
                }
            }

            if (tool.Search == AIDataToolSearchMode.Required && search is null)
            {
                return Invalid(AIDataToolReasons.MissingArgument);
            }

            return new AIDataToolParseResult { Kind = AIDataToolParseKind.Request, Request = new AIDataToolRequest { Tool = tool, Period = period, Limit = limit, Search = search } };
        }

        /// <summary>
        /// Writes a validated request as the canonical one-line JSON that goes into the conversation as the assistant's turn, so the model sees its own request in a clean form (never the raw text it wrote).
        /// </summary>
        /// <param name="request">The validated request.</param>
        /// <returns>The JSON line.</returns>
        public static string ToCanonicalJson(AIDataToolRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var args = new JsonObject();
            if (request.Period is not null)
            {
                args[AIDataToolRequestLimits.PeriodArgument] = request.Period;
            }

            if (request.Limit is not null)
            {
                args[AIDataToolRequestLimits.LimitArgument] = request.Limit.Value;
            }

            if (request.Search is not null)
            {
                args[AIDataToolRequestLimits.SearchArgument] = request.Search;
            }

            var root = new JsonObject { [AIDataToolRequestLimits.ToolProperty] = request.Tool.Code, [AIDataToolRequestLimits.ArgsProperty] = args };
            return root.ToJsonString();
        }

        /// <summary>
        /// Builds an Invalid parse result.
        /// </summary>
        /// <param name="reason">The reason code (<see cref="AIDataToolReasons"/>).</param>
        /// <returns>The result.</returns>
        public static AIDataToolParseResult Invalid(string reason)
        {
            return new AIDataToolParseResult { Kind = AIDataToolParseKind.Invalid, Reason = reason };
        }
    }
}
