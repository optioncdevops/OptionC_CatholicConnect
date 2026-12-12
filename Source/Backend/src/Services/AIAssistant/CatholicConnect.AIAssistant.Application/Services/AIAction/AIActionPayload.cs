namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The frozen payload of a proposal and everything derived from it: the canonical JSON that is stored and hashed, the rows of the approval card, the title of the card and the body that is sent to the portal API. The card and
    /// the body are both built from the SAME canonical values and the same catalog entry, so what the user approves is what is sent; the hash taken at creation is compared again before the call. Pure functions, no state.
    /// </summary>
    public static class AIActionPayload
    {
        /// <summary>The name of the property that holds the canonical field values in the stored payload.</summary>
        public const string FieldsProperty = "fields";

        /// <summary>
        /// Writes the canonical payload text of a validated request: one object with the field values as text, in the order of the catalog entry. This text is what is stored, hashed and later read back.
        /// </summary>
        /// <param name="request">The validated request.</param>
        /// <returns>The JSON text.</returns>
        public static string BuildPayloadJson(AIActionRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var fields = new JsonObject();
            foreach (var field in request.Action.Fields)
            {
                if (request.Fields.TryGetValue(field.Name, out string? value))
                {
                    fields[field.Name] = value;
                }
            }

            return new JsonObject { [FieldsProperty] = fields }.ToJsonString();
        }

        /// <summary>
        /// Reads the field values back from a stored payload text.
        /// </summary>
        /// <param name="payloadJson">The stored payload text.</param>
        /// <returns>The values by field name; null when the text is not a payload of the expected shape.</returns>
        public static Dictionary<string, string?>? ReadPayloadValues(string? payloadJson)
        {
            if (string.IsNullOrWhiteSpace(payloadJson))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(payloadJson, new JsonDocumentOptions { MaxDepth = AIActionRouter.MaxJsonDepth });
                if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty(FieldsProperty, out var fields) || fields.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                var values = new Dictionary<string, string?>(StringComparer.Ordinal);
                foreach (var property in fields.EnumerateObject())
                {
                    if (property.Value.ValueKind != JsonValueKind.String || !values.TryAdd(property.Name, property.Value.GetString()))
                    {
                        return null;
                    }
                }

                return values;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Computes the hash of a payload text that is stored with the proposal.
        /// </summary>
        /// <param name="payloadJson">The payload text.</param>
        /// <returns>The SHA-256 of the text.</returns>
        public static byte[] ComputeHash(string payloadJson)
        {
            ArgumentNullException.ThrowIfNull(payloadJson);
            return HashEncryption.Sha256Bytes(payloadJson);
        }

        /// <summary>
        /// Tells whether a stored payload still matches the hash taken when it was frozen (a constant-time comparison).
        /// </summary>
        /// <param name="payloadJson">The stored payload text.</param>
        /// <param name="storedHash">The stored hash.</param>
        /// <returns>True when the payload hashes to the stored value.</returns>
        public static bool HashMatches(string? payloadJson, byte[]? storedHash)
        {
            return payloadJson is not null && storedHash is { Length: AIActionLimits.PayloadHashLength } && CryptographicOperations.FixedTimeEquals(ComputeHash(payloadJson), storedHash);
        }

        /// <summary>The name of the hidden field that holds the fingerprint of the record as it was when the change was composed (the server fills it; the model never gives it; it is not sent to the portal).</summary>
        public const string HeldField = "held";

        /// <summary>
        /// Takes the fingerprint of a ministry record (council, commission, association, community) as the portal holds it: every value of its update body and every member row. The same value is taken again when the
        /// change is approved; when it differs, somebody changed the record in between and nothing is sent.
        /// </summary>
        /// <param name="record">The record read from the portal.</param>
        /// <returns>The lower-case hexadecimal SHA-256 of the values.</returns>
        public static string FingerprintRecord(AIPortalMinistry record)
        {
            ArgumentNullException.ThrowIfNull(record);
            string members = string.Join(';', (record.Members ?? []).OrderBy(member => member.Id).Select(member => FormattableString.Invariant($"{member.Id}:{member.UserId}:{member.ManagementRoleId}:{member.DateFrom:O}:{member.DateTo:O}:{member.Status}")));
            return Convert.ToHexStringLower(HashEncryption.Sha256Bytes(FormattableString.Invariant($"{record.Id}|{record.Name}|{record.EstablishedOn:O}|{record.IsActive}|{record.Vision}|{record.Mission}|{record.Description}|{record.AllowPriestNun}|{record.AllowStaff}|{members}")));
        }

        /// <summary>
        /// Takes the fingerprint of a record read as a JSON object (the detail of a record that a change composes whole): the SHA-256 of its text exactly as the portal wrote it.
        /// </summary>
        /// <param name="record">The record read from the portal.</param>
        /// <returns>The lower-case hexadecimal SHA-256 of the text.</returns>
        public static string FingerprintJson(JsonObject record)
        {
            ArgumentNullException.ThrowIfNull(record);
            return Convert.ToHexStringLower(HashEncryption.Sha256Bytes(record.ToJsonString()));
        }

        /// <summary>
        /// Builds the rows of the approval card: the label and the final value of every field that has one, in the order of the catalog entry (a choice shows its label, a date its ISO text, a text as plain text).
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="values">The canonical values.</param>
        /// <returns>The rows.</returns>
        public static List<AIActionCardRowResult> BuildCardRows(AIActionDefinition action, IReadOnlyDictionary<string, string?> values)
        {
            ArgumentNullException.ThrowIfNull(action);
            ArgumentNullException.ThrowIfNull(values);
            var rows = new List<AIActionCardRowResult>();
            foreach (var field in action.Fields.Where(field => !field.CardHidden && values.TryGetValue(field.Name, out string? value) && !string.IsNullOrEmpty(value)))
            {
                string text = values[field.Name]!;
                if (field.Type == AIActionFieldType.Members)
                {
                    // The people are shown as readable lines (the person and the role), never as ids; the existing members of a composed change are only counted
                    var members = AIActionMembers.Parse(text) ?? [];
                    var added = AIActionMembers.BuildAddedLines(members);
                    int kept = members.Count(member => member.Id is not null);
                    if (added.Count > 0)
                    {
                        rows.Add(new AIActionCardRowResult { Label = field.Label, Value = string.Join('\n', added) });
                    }

                    if (kept > 0)
                    {
                        rows.Add(new AIActionCardRowResult { Label = AIActionMembers.KeptLabel, Value = kept.ToString(CultureInfo.InvariantCulture) });
                    }
                }
                else
                {
                    rows.Add(new AIActionCardRowResult { Label = field.Label, Value = field.Type == AIActionFieldType.Bool ? string.Equals(text, AIActionRequestLimits.TrueText, StringComparison.Ordinal) ? field.TrueLabel : field.FalseLabel : text });
                }
            }

            return rows;
        }

        /// <summary>
        /// Builds the text that is screened for secrets, identification numbers and other organizations' names before a proposal is stored: the values the user will read (the people as their names and roles, not as ids), one per line.
        /// </summary>
        /// <param name="request">The validated and resolved request.</param>
        /// <returns>The text to screen.</returns>
        public static string BuildScreenText(AIActionRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var lines = new List<string>();
            foreach (var field in request.Action.Fields.Where(field => request.Fields.ContainsKey(field.Name) && field.Type != AIActionFieldType.Number && field.Type != AIActionFieldType.Bool))
            {
                string text = request.Fields[field.Name];
                if (field.Type == AIActionFieldType.Members)
                {
                    lines.AddRange(AIActionMembers.BuildAddedLines(AIActionMembers.Parse(text) ?? []));
                }
                else if (!field.Derived)
                {
                    lines.Add(text);
                }
            }

            return string.Join('\n', lines);
        }

        /// <summary>
        /// Builds the title of the approval card: the title of the action, then the value of its title field when it has one ("New Announcement: Welcome").
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="values">The canonical values.</param>
        /// <returns>The title, at most as long as the title column.</returns>
        public static string BuildCardTitle(AIActionDefinition action, IReadOnlyDictionary<string, string?> values)
        {
            ArgumentNullException.ThrowIfNull(action);
            ArgumentNullException.ThrowIfNull(values);
            string? named = action.TitleField is not null && values.TryGetValue(action.TitleField, out string? value) ? ConversionHelper.ToClippedText(value, AIActionRequestLimits.CardTitleValueMaxChars) : null;
            string title = string.IsNullOrWhiteSpace(named) ? action.Title : $"{action.Title}: {named}";
            return ConversionHelper.ToClippedText(title, AIActionLimits.TitleMaxLength);
        }

        /// <summary>
        /// Builds the approval card of a stored proposal: the title, the rows built from the frozen payload and the catalog, how the proposal stands and, for a decided one, the message of the portal API unchanged (or the standard
        /// text of a rejected or expired one). The UTC marker is put on the stored times.
        /// </summary>
        /// <param name="row">The stored proposal.</param>
        /// <returns>The card.</returns>
        public static AIActionCardResult BuildCard(AIPendingActionResult row)
        {
            ArgumentNullException.ThrowIfNull(row);
            var action = AIActionCatalog.Find(row.PortalCode, row.ActionCode);
            var values = ReadPayloadValues(row.PayloadJson);
            return new AIActionCardResult
            {
                Id = row.Id,
                ConversationId = row.ConversationId,
                MessageId = row.MessageId,
                ActionCode = row.ActionCode,
                Title = row.Title,
                Rows = action is null || values is null ? [] : BuildCardRows(action, values),
                Status = row.Status,
                ExpiresAt = DateTime.SpecifyKind(row.ExpiresAt, DateTimeKind.Utc),
                CreatedAt = DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc),
                ResultMessage = row.Status switch
                {
                    AIActionLimits.StatusRejected => AIActionMessages.Rejected,
                    AIActionLimits.StatusExpired => AIActionMessages.Expired,
                    _ => row.ResultMessage
                },
                HttpStatus = row.HttpStatus,
                ResultRef = row.ResultRef
            };
        }

        /// <summary>
        /// Maps what the portal API answered to the status code this service answers with: a 2xx is Success; 401 and 403 are Forbidden (never 401, which would sign the user out of the portal); 409 is Conflict; 408 is Request
        /// Timeout; any other 4xx is Unprocessable Entity; no answer or a 5xx is Service Unavailable.
        /// </summary>
        /// <param name="answered">Whether the portal answered at all.</param>
        /// <param name="httpStatus">The HTTP status it answered.</param>
        /// <returns>The status code.</returns>
        public static int MapStatusCode(bool answered, int httpStatus)
        {
            if (!answered)
            {
                return AIAssistantErrorCodes.ServiceUnavailable;
            }

            return httpStatus switch
            {
                >= 200 and < 300 => ErrorCodes.Success,
                401 or 403 => ErrorCodes.Forbidden,
                409 => ErrorCodes.Conflict,
                408 => ErrorCodes.RequestTimeOut,
                >= 400 and < 500 => ErrorCodes.UnprocessableEntity,
                _ => AIAssistantErrorCodes.ServiceUnavailable
            };
        }

        /// <summary>
        /// Builds the JSON body that is sent to the portal API from the canonical values and the catalog entry: each property takes the name of the portal DTO, a date stays yyyy-MM-dd, a choice becomes its number (inside a list
        /// when the portal property is a list) and a rich-text field becomes encoded paragraphs. An optional field with no value is left out.
        /// </summary>
        /// <param name="action">The action.</param>
        /// <param name="values">The canonical values.</param>
        /// <returns>The JSON text of the body.</returns>
        public static string BuildBody(AIActionDefinition action, IReadOnlyDictionary<string, string?> values)
        {
            ArgumentNullException.ThrowIfNull(action);
            ArgumentNullException.ThrowIfNull(values);
            var body = new JsonObject();
            foreach (var field in action.Fields)
            {
                if (field.NotSent || !values.TryGetValue(field.Name, out string? value) || string.IsNullOrEmpty(value))
                {
                    continue;
                }

                JsonNode? node = field.Type switch
                {
                    AIActionFieldType.Members => AIActionMembers.BuildBodyRows(AIActionMembers.Parse(value) ?? []),
                    AIActionFieldType.Number => JsonValue.Create(int.Parse(value, CultureInfo.InvariantCulture)),
                    AIActionFieldType.Bool => JsonValue.Create(bool.Parse(value)),
                    AIActionFieldType.Choice => JsonValue.Create(field.Options.First(option => string.Equals(option.Label, value, StringComparison.Ordinal)).Value),
                    AIActionFieldType.Text when field.SendAsRichText => JsonValue.Create(ConversionHelper.PlainTextToRichText(value)),
                    AIActionFieldType.Text => JsonValue.Create(value),
                    AIActionFieldType.Date => JsonValue.Create(value),
                    _ => JsonValue.Create(value)
                };
                body[field.BodyName ?? field.Name] = field.SendAsList ? new JsonArray(node) : node;
            }

            return body.ToJsonString();
        }
    }
}
