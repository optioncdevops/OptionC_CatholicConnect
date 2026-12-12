namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// The members field of an action: the canonical text of the resolved rows, the checks of the real endpoint's member rules, the lines of the approval card and the part of the body that is sent. Pure functions, no state.
    /// A row is the portal's own data (its account and role ids, the names it shows, the dates and the status); the model never writes an id: it names people and the server resolves them (<see cref="AIActionResolver"/>).
    /// </summary>
    public static class AIActionMembers
    {
        /// <summary>The longest person name kept in a row (a name the portal shows).</summary>
        public const int PersonMaxLength = 200;

        /// <summary>The longest role name kept in a row.</summary>
        public const int RoleMaxLength = 100;

        /// <summary>The member status Active (the status of every member the chat adds).</summary>
        public const int StatusActive = 1;

        /// <summary>The member status Exit (an exit date is then required).</summary>
        public const int StatusExit = 3;

        /// <summary>The label of the card row that counts the existing members that stay as they are.</summary>
        public const string KeptLabel = "Existing Members Kept";

        /// <summary>The way rows are written: camel case names in the order of the class, a missing id or exit date left out. The same options write the frozen text and read it back, so the text is canonical.</summary>
        public static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            MaxDepth = AIActionRouter.MaxJsonDepth
        };

        /// <summary>
        /// Writes the canonical text of a list of rows: one JSON array.
        /// </summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The JSON text.</returns>
        public static string Serialize(IReadOnlyList<AIActionMemberRow> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            return JsonSerializer.Serialize(rows, JsonOptions);
        }

        /// <summary>
        /// Reads the rows of a canonical text.
        /// </summary>
        /// <param name="text">The JSON array text.</param>
        /// <returns>The rows; null when the text is not an array of rows.</returns>
        public static List<AIActionMemberRow>? Parse(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            try
            {
                var rows = JsonSerializer.Deserialize<List<AIActionMemberRow>>(text, JsonOptions);
                return rows is not null && rows.All(row => row is not null) ? rows : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Checks the rows of a members field against the rules of the real endpoint (<c>MinistryBaseDTOValidator</c> and <c>MinistryMemberDTOValidator</c> of the Diocese API): at most the field's rows, a person, a role, a date of
        /// joining that is neither in the future nor before the establishment date, a status of 1 to 3 and an exit date exactly with the Exit status (neither in the future nor before joining), and no person twice in the same role.
        /// The portal still decides whether a person may be a member and whether a role is valid.
        /// </summary>
        /// <param name="rows">The rows.</param>
        /// <param name="field">The members field (its name and its row limit).</param>
        /// <param name="establishedOn">The establishment date of the body, or null when it is not known.</param>
        /// <param name="today">The latest date a joining or exit date may hold.</param>
        /// <returns>One line per problem; empty when the rows are acceptable.</returns>
        public static List<string> Check(IReadOnlyList<AIActionMemberRow> rows, AIActionField field, DateOnly? establishedOn, DateOnly today)
        {
            ArgumentNullException.ThrowIfNull(rows);
            ArgumentNullException.ThrowIfNull(field);
            var problems = new List<string>();
            if (rows.Count == 0)
            {
                problems.Add($"{field.Name}: no people");
                return problems;
            }

            if (rows.Count > field.MaxItems)
            {
                problems.Add($"{field.Name}: at most {field.MaxItems.ToString(CultureInfo.InvariantCulture)} people");
                return problems;
            }

            var pairs = new HashSet<(int, int)>();
            var ids = new HashSet<int>();
            for (int index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                string at = $"{field.Name}[{(index + 1).ToString(CultureInfo.InvariantCulture)}]";
                bool datesOk = ConversionHelper.TryParseTypedDate(row.DateFrom, out var from) && string.Equals(row.DateFrom, from.ToString(AIActionRequestLimits.DateFormat, CultureInfo.InvariantCulture), StringComparison.Ordinal);
                DateOnly exit = default;
                bool hasExit = row.DateTo is not null;
                bool exitOk = !hasExit || (ConversionHelper.TryParseTypedDate(row.DateTo, out exit) && string.Equals(row.DateTo, exit.ToString(AIActionRequestLimits.DateFormat, CultureInfo.InvariantCulture), StringComparison.Ordinal));
                if (row.UserId <= 0 || row.RoleId <= 0 || (row.Id is not null && row.Id <= 0))
                {
                    problems.Add($"{at}: the person and the role must be the portal's own");
                }
                else if (string.IsNullOrWhiteSpace(row.Person) || row.Person.Length > PersonMaxLength || string.IsNullOrWhiteSpace(row.Role) || row.Role.Length > RoleMaxLength || HasControl(row.Person) || HasControl(row.Role))
                {
                    problems.Add($"{at}: the names are not usable");
                }
                else if (!datesOk || !exitOk)
                {
                    problems.Add($"{at}: the dates must be written {AIActionRequestLimits.DateFormat}");
                }
                else if (from > today || (establishedOn is not null && from < establishedOn))
                {
                    problems.Add($"{at}: the date of joining may not be in the future or before the establishment date");
                }
                else if (row.Status is < StatusActive or > StatusExit || hasExit != (row.Status == StatusExit) || (hasExit && (exit > today || exit < from)))
                {
                    problems.Add($"{at}: the status and the date of exit do not match");
                }
                else if (!pairs.Add((row.UserId, row.RoleId)) || (row.Id is not null && !ids.Add(row.Id.Value)))
                {
                    problems.Add($"{at}: the same person twice in the same role");
                }
            }

            return problems;
        }

        /// <summary>
        /// Collapses the white space of a name (a run of spaces, tabs or line breaks becomes one space) so two spellings of the same name compare equal.
        /// </summary>
        /// <param name="text">The text, or null.</param>
        /// <returns>The trimmed text with single spaces; empty for null.</returns>
        public static string NormalizeName(string? text)
        {
            return text is null ? string.Empty : string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>
        /// Matches a name the model gave to the people the portal's options list returned for that search. A person whose whole name equals it (ignoring case and spaces) wins when there is exactly one; with none equal, the one
        /// person the portal found is taken when it found exactly one and did not fill its page (a full page may hide others); otherwise there is no single match and the candidates are returned for the user to choose.
        /// </summary>
        /// <param name="name">The name the model gave.</param>
        /// <param name="people">The people the portal returned for the search.</param>
        /// <param name="pageSize">The size of the page that was asked (a result that fills it may be cut short).</param>
        /// <returns>The one person, or null with the candidates in the second element (none when the portal found nobody).</returns>
        public static (AIPortalPersonOption? Match, List<AIPortalPersonOption> Candidates) MatchPerson(string name, IReadOnlyList<AIPortalPersonOption> people, int pageSize)
        {
            ArgumentNullException.ThrowIfNull(people);
            string wanted = NormalizeName(name);
            var exact = people.Where(person => string.Equals(NormalizeName(person.Name), wanted, StringComparison.OrdinalIgnoreCase)).ToList();
            if (exact.Count == 1)
            {
                return (exact[0], exact);
            }

            if (exact.Count == 0 && people.Count == 1 && pageSize > 1)
            {
                return (people[0], [.. people]);
            }

            return (null, exact.Count > 1 ? exact : [.. people]);
        }

        /// <summary>
        /// Matches a role name the model gave to the portal's office-bearer roles: the whole name (ignoring case and spaces), else the one role that starts with it.
        /// </summary>
        /// <param name="name">The role the model gave.</param>
        /// <param name="roles">The portal's roles.</param>
        /// <returns>The role, or null when none or several fit.</returns>
        public static AIPortalRoleOption? MatchRole(string name, IReadOnlyList<AIPortalRoleOption> roles)
        {
            ArgumentNullException.ThrowIfNull(roles);
            string wanted = NormalizeName(name);
            var exact = roles.Where(role => string.Equals(NormalizeName(role.Name), wanted, StringComparison.OrdinalIgnoreCase)).ToList();
            if (exact.Count == 1)
            {
                return exact[0];
            }

            var starting = exact.Count > 1 ? [] : roles.Where(role => NormalizeName(role.Name).StartsWith(wanted, StringComparison.OrdinalIgnoreCase)).ToList();
            return starting.Count == 1 ? starting[0] : null;
        }

        /// <summary>
        /// Tells whether a text holds a control character (a line break, a tab and the like), which a name never does.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>True when the text holds a control character.</returns>
        public static bool HasControl(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            return text.Any(char.IsControl);
        }

        /// <summary>
        /// Writes the lines of the new members for the card: one line per member, the person's name and the role ("Mary Jones - Secretary").
        /// </summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The lines of the rows that are added (a row without an id), in order.</returns>
        public static List<string> BuildAddedLines(IReadOnlyList<AIActionMemberRow> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            return [.. rows.Where(row => row.Id is null).Select(row => $"{row.Person} - {row.Role}")];
        }

        /// <summary>
        /// Builds the members part of the body that is sent to the portal: each row as the portal's member object (the id of a kept member, the account, the role, the dates and the status); the names are for the card only.
        /// </summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The JSON array.</returns>
        public static JsonArray BuildBodyRows(IReadOnlyList<AIActionMemberRow> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var array = new JsonArray();
            foreach (var row in rows)
            {
                var item = new JsonObject();
                if (row.Id is not null)
                {
                    item["id"] = row.Id.Value;
                }

                item["userId"] = row.UserId;
                item["managementRoleId"] = row.RoleId;
                item["dateFrom"] = row.DateFrom;
                item["dateTo"] = row.DateTo;
                item["status"] = row.Status;
                array.Add(item);
            }

            return array;
        }
    }
}
