namespace CatholicConnect.AIAssistant.Application.Services.AIAction
{
    /// <summary>
    /// Business-logic implementation of IAIActionResolver: the resolve step of a proposal that names people.
    /// Service Responsibility:
    /// - Reads only from the fixed routes of the catalog entry (the options of the member form, the list and the detail of the record), with the signed-in user's OWN token, so the portal answers only what the user may already see.
    /// - The model gives names; the server finds each person and role. A person or role is accepted only when exactly one entry of the portal fits; otherwise the model is told what to ask the user (with the portal's own candidates).
    /// - The model never gives an id and never invents a person: the ids and the names on the card are the portal's. "Nobody named" (the name *) gets the first people of the portal's own list, offered to the user, never added.
    /// - An add-members action is composed here: the record is found by name (exactly one), its live members are read, the new people are appended and the complete list is frozen. A list that cannot be read is a failure; nothing
    ///   is ever removed or replaced, and the other values of the record are sent back unchanged (a text that could not be sent back unchanged refuses the action).
    /// - The values of the people (name and role) are the only personal data read; no e-mail, phone or date of birth is requested, kept or shown.
    /// </summary>
    public class AIActionResolver(IAIPortalApiClient portalApi, UserContextData userContext, TimeProvider timeProvider, ILogger<AIActionResolver> logger): IAIActionResolver
    {
        #region POST Methods

        /// <summary>
        /// Resolves a validated request: finds each person and role in the portal and, for an add-members action, the record and its members.
        /// </summary>
        /// <remarks>
        /// Purpose: Make the approval card show real people and freeze the portal's own ids, with the complete member list of a composed change.
        /// Request Flow: AIDataAnswerService.RunAsync() -> AIActionResolver.ResolveAsync() -> IAIPortalApiClient.GetAsync() (options, list, detail) -> the Diocese API.
        /// Validation Details: The request was validated by AIActionRouter; the resolved values are checked again with AIActionRouter.Canonicalize (the same rule as at approval).
        /// Business Logic: 1) No members field or nobody named on a create: nothing is read. 2) An add-members action: the record is found by its name (the whole name, else the only record found), then read with its live members;
        /// a failed read is a failure, never a guess. 3) One options read per distinct name (and one for "nobody named"); a person is the one whose whole name fits, else the only one found when the page is not full; none or several
        /// is a problem that names the candidates. 4) A role is the whole name or the one role it starts; else the roles are listed. 5) A person already in the record in that role is a problem; the same pair twice in the request
        /// is added once. 6) Joining date is today (not before the establishment date), status Active. 7) The rows are the existing members (kept with their ids) followed by the new ones; at most the portal's 200.
        /// Repository Interaction: None (portal reads only).
        /// Response Details: The resolved request; or the problems for the model; or Failed.
        /// </remarks>
        /// <param name="request">The validated request.</param>
        /// <param name="portal">The portal from the token: diocese or parish.</param>
        /// <returns>The resolved request, the problems, or a failure.</returns>
        public async Task<AIActionResolveResult> ResolveAsync(AIActionRequest request, string portal)
        {
            ArgumentNullException.ThrowIfNull(request);
            var action = request.Action;
            if (action.Edit is { } edit)
            {
                // A change of an existing record: found by its current name, read, and the complete body composed with only the given values replaced
                var editResult = new AIActionResolveResult();
                try
                {
                    var limit = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime.AddHours(AIActionRequestLimits.LatestUtcOffsetHours));
                    var given = request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal);
                    string typed = given.GetValueOrDefault(AIActionEdit.FindField) ?? string.Empty;
                    var list = await portalApi.GetAsync<AIPortalMinistryPage>(portal, edit.ListRoute, [new("pageNumber", "1"), new("pageSize", AIActionRequestLimits.LookupPageSize.ToString(CultureInfo.InvariantCulture)), new("search", typed)]);
                    if (!list.Succeeded)
                    {
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveReadFailed, action.Code, userContext.UserId, "list", list.HttpStatus);
                        editResult.Failed = true;
                        return editResult;
                    }

                    var found = list.Value!.Items;
                    var sameName = found.Where(item => string.Equals(AIActionMembers.NormalizeName(item.Name), AIActionMembers.NormalizeName(typed), StringComparison.OrdinalIgnoreCase)).ToList();
                    var chosen = sameName.Count == 1 ? sameName[0] : sameName.Count == 0 && found.Count == 1 && list.Value.TotalCount <= 1 ? found[0] : null;
                    if (chosen is null)
                    {
                        editResult.Problems.Add(found.Count == 0
                            ? string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveEditRecordNone, edit.Noun, typed)
                            : string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveEditRecordSeveral, edit.Noun, typed, string.Join("; ", found.Take(AIActionRequestLimits.CandidateCount).Select(item => AIDataToolText.Clean(item.Name, AIActionRequestLimits.MemberWordMaxLength)))));
                        return editResult;
                    }

                    var detail = await portalApi.GetAsync<JsonObject>(portal, edit.DetailRoute, [new("id", chosen.Id.ToString(CultureInfo.InvariantCulture))]);
                    var heldId = detail.Succeeded ? detail.Value!.FirstOrDefault(pair => string.Equals(pair.Key, AIActionEdit.IdField, StringComparison.OrdinalIgnoreCase)).Value : null;
                    if (!detail.Succeeded || heldId is null || heldId.GetValue<int>() != chosen.Id)
                    {
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveReadFailed, action.Code, userContext.UserId, "detail", detail.HttpStatus);
                        editResult.Failed = true;
                        return editResult;
                    }

                    var held = new Dictionary<string, string?>(StringComparer.Ordinal) { [AIActionEdit.IdField] = chosen.Id.ToString(CultureInfo.InvariantCulture), [AIActionEdit.FindField] = chosen.Name };
                    held[AIActionPayload.HeldField] = AIActionPayload.FingerprintJson(detail.Value!);
                    var merged = new Dictionary<string, string?>(held, StringComparer.Ordinal);
                    var carriedText = new List<string>();
                    foreach (var field in action.Fields.Where(item => !item.NotSent && !string.Equals(item.Name, AIActionEdit.IdField, StringComparison.Ordinal)))
                    {
                        var node = detail.Value!.FirstOrDefault(pair => string.Equals(pair.Key, field.BodyName ?? field.Name, StringComparison.OrdinalIgnoreCase)).Value;
                        string heldText = node is null ? string.Empty : field.Type switch
                        {
                            AIActionFieldType.Date => ConversionHelper.FormatIsoDate(node.GetValue<DateTime>()),
                            AIActionFieldType.Number => node.GetValue<int>().ToString(CultureInfo.InvariantCulture),
                            AIActionFieldType.Bool => node.GetValue<bool>() ? AIActionRequestLimits.TrueText : AIActionRequestLimits.FalseText,
                            AIActionFieldType.Text or AIActionFieldType.Choice or AIActionFieldType.Members => node.GetValue<string>() ?? string.Empty,
                            _ => node.GetValue<string>() ?? string.Empty
                        };
                        held[field.Name] = heldText;
                        string? wanted = given.GetValueOrDefault(field.Name);
                        merged[field.Name] = string.IsNullOrEmpty(wanted) ? heldText : wanted;
                        if (string.IsNullOrEmpty(wanted) && field.Type == AIActionFieldType.Text && heldText.Length > 0)
                        {
                            carriedText.Add(field.Name);
                        }
                    }

                    bool anyGiven = action.Fields.Any(item => !item.NotSent && !item.Derived && !string.IsNullOrEmpty(given.GetValueOrDefault(item.Name)));
                    var canonicalHeld = AIActionRouter.Canonicalize(action, held, limit);
                    var canonicalMerged = AIActionRouter.Canonicalize(action, merged, limit);
                    if (!anyGiven)
                    {
                        editResult.Problems.Add(AIActionPrompt.ResolveNoChangeGiven);
                        return editResult;
                    }

                    // A value the portal holds that cannot be sent back exactly as it is (a text the check would trim or collapse) refuses the change: never a silent change of an existing value
                    bool notExact = canonicalMerged.Problems.Count > 0 || carriedText.Any(name => !string.Equals((held[name] ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Trim(), canonicalMerged.Values.GetValueOrDefault(name) ?? string.Empty, StringComparison.Ordinal));
                    if (notExact)
                    {
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveNotExact, action.Code, userContext.UserId);
                        editResult.Failed = true;
                        return editResult;
                    }

                    if (!action.Fields.Any(item => !item.NotSent && !item.Derived && !string.Equals(canonicalMerged.Values.GetValueOrDefault(item.Name), canonicalHeld.Values.GetValueOrDefault(item.Name), StringComparison.Ordinal)))
                    {
                        editResult.Problems.Add(AIActionPrompt.ResolveNothingToChange);
                        return editResult;
                    }

                    editResult.Request = new AIActionRequest { Action = action, Fields = canonicalMerged.Values };
                    return editResult;
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(logger, ex, AIActionLogMessages.ResolveFailed, action.Code, userContext.UserId);
                    return new AIActionResolveResult { Failed = true };
                }
            }

            if (action.NameLookups.Count > 0)
            {
                // A create with fields the user named in words (a category, a publication, an issuer): each name is matched against the portal's own options list, read with the user's token; the server keeps the portal's id and name
                var named = new AIActionResolveResult();
                try
                {
                    var now = timeProvider.GetUtcNow().UtcDateTime;
                    var limit = DateOnly.FromDateTime(now.AddHours(AIActionRequestLimits.LatestUtcOffsetHours));
                    var values = request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal);
                    var answers = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
                    var lookupProblems = new List<string>();
                    foreach (var nameLookup in action.NameLookups)
                    {
                        if (!answers.TryGetValue(nameLookup.OptionsRoute, out var answer))
                        {
                            var read = await portalApi.GetAsync<JsonObject>(portal, nameLookup.OptionsRoute, []);
                            if (!read.Succeeded)
                            {
                                AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveReadFailed, action.Code, userContext.UserId, "options", read.HttpStatus);
                                named.Failed = true;
                                return named;
                            }

                            answer = read.Value!;
                            answers[nameLookup.OptionsRoute] = answer;
                        }

                        var items = AIActionNameLookups.ReadItems(answer, nameLookup.ListProperty);
                        string typedName = values.GetValueOrDefault(nameLookup.NameField) ?? string.Empty;
                        var (found, candidates, several) = AIActionNameLookups.Match(typedName, items);
                        if (found is null && candidates.Count == 0)
                        {
                            // The portal offers nothing to choose from: there is nothing to ask the user
                            AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveReadFailed, action.Code, userContext.UserId, "empty", 0);
                            named.Failed = true;
                            return named;
                        }

                        if (found is null)
                        {
                            lookupProblems.Add(several
                                ? string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveLookupSeveral, nameLookup.NameField, typedName, string.Join("; ", candidates))
                                : string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveLookupNone, nameLookup.NameField, nameLookup.Noun, string.Join("; ", candidates)));
                            continue;
                        }

                        values[nameLookup.NameField] = found.Name;
                        values[nameLookup.IdField] = found.Id.ToString(CultureInfo.InvariantCulture);
                    }

                    if (lookupProblems.Count > 0)
                    {
                        named.Problems = lookupProblems;
                        return named;
                    }

                    foreach (var field in action.Fields.Where(item => item.FillNow))
                    {
                        values[field.Name] = now.ToString(AIActionRequestLimits.InstantFormat, CultureInfo.InvariantCulture);
                    }

                    var canonicalNamed = AIActionRouter.Canonicalize(action, values, limit);
                    if (canonicalNamed.Problems.Count > 0)
                    {
                        // A name the portal holds that cannot be sent back as it is (too long, markup): nothing is prepared
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveNotExact, action.Code, userContext.UserId);
                        named.Failed = true;
                        return named;
                    }

                    named.Request = new AIActionRequest { Action = action, Fields = canonicalNamed.Values };
                    return named;
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(logger, ex, AIActionLogMessages.ResolveFailed, action.Code, userContext.UserId);
                    return new AIActionResolveResult { Failed = true };
                }
            }

            var membersField = action.GetMembersField();
            var lookup = action.Lookup;
            if (membersField is null || lookup is null || (request.Members.Count == 0 && lookup.DetailRoute is null))
            {
                return new AIActionResolveResult { Request = request };
            }

            var result = new AIActionResolveResult();
            try
            {
                var now = timeProvider.GetUtcNow().UtcDateTime;
                var todayUtc = DateOnly.FromDateTime(now);
                var limit = DateOnly.FromDateTime(now.AddHours(AIActionRequestLimits.LatestUtcOffsetHours));
                var values = request.Fields.ToDictionary(item => item.Key, item => (string?)item.Value, StringComparer.Ordinal);
                AIPortalMinistry? record = null;
                if (lookup.DetailRoute is not null)
                {
                    string typed = values.GetValueOrDefault("name") ?? string.Empty;
                    var list = await portalApi.GetAsync<AIPortalMinistryPage>(portal, lookup.ListRoute!, [new("pageNumber", "1"), new("pageSize", AIActionRequestLimits.LookupPageSize.ToString(CultureInfo.InvariantCulture)), new("search", typed)]);
                    if (!list.Succeeded)
                    {
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveReadFailed, action.Code, userContext.UserId, "list", list.HttpStatus);
                        result.Failed = true;
                        return result;
                    }

                    var found = list.Value!.Items;
                    var sameName = found.Where(item => string.Equals(AIActionMembers.NormalizeName(item.Name), AIActionMembers.NormalizeName(typed), StringComparison.OrdinalIgnoreCase)).ToList();
                    var chosen = sameName.Count == 1 ? sameName[0] : sameName.Count == 0 && found.Count == 1 && list.Value.TotalCount <= 1 ? found[0] : null;
                    if (chosen is null)
                    {
                        result.Problems.Add(found.Count == 0
                            ? string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveRecordNone, lookup.Noun, typed)
                            : string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveRecordSeveral, lookup.Noun, typed, string.Join("; ", found.Take(AIActionRequestLimits.CandidateCount).Select(item => AIDataToolText.Clean(item.Name, AIActionRequestLimits.MemberWordMaxLength)))));
                        return result;
                    }

                    var detail = await portalApi.GetAsync<AIPortalMinistry>(portal, lookup.DetailRoute, [new("id", chosen.Id.ToString(CultureInfo.InvariantCulture))]);
                    if (!detail.Succeeded || detail.Value!.Members is null || detail.Value.Id != chosen.Id)
                    {
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveReadFailed, action.Code, userContext.UserId, "detail", detail.HttpStatus);
                        result.Failed = true;
                        return result;
                    }

                    record = detail.Value;
                }

                var established = record is not null ? DateOnly.FromDateTime(record.EstablishedOn) : ConversionHelper.TryParseTypedDate(values.GetValueOrDefault("establishedOn"), out var typedDate) ? typedDate : todayUtc;
                string joinDate = (established > todayUtc ? established : todayUtc).ToString(AIActionRequestLimits.DateFormat, CultureInfo.InvariantCulture);
                var rows = new List<AIActionMemberRow>();
                if (record is not null)
                {
                    rows.AddRange(record.Members!.Select(member => new AIActionMemberRow
                    {
                        Id = member.Id,
                        UserId = member.UserId,
                        Person = member.PersonName,
                        RoleId = member.ManagementRoleId,
                        Role = member.ManagementRoleName,
                        DateFrom = member.DateFrom.ToString(AIActionRequestLimits.DateFormat, CultureInfo.InvariantCulture),
                        DateTo = member.DateTo?.ToString(AIActionRequestLimits.DateFormat, CultureInfo.InvariantCulture),
                        Status = member.Status
                    }));
                }

                int keptCount = rows.Count;
                string pageSize = AIActionRequestLimits.LookupPageSize.ToString(CultureInfo.InvariantCulture);
                var optionsBySearch = new Dictionary<string, AIPortalMemberOptions>(StringComparer.OrdinalIgnoreCase);
                var problems = new List<string>();
                int anyWanted = request.Members.Count(member => member.Name == AIActionRequestLimits.AnyPerson);
                for (int index = 0; index < request.Members.Count; index++)
                {
                    var member = request.Members[index];
                    string search = member.Name == AIActionRequestLimits.AnyPerson ? string.Empty : AIActionMembers.NormalizeName(member.Name);
                    if (!optionsBySearch.TryGetValue(search, out var options))
                    {
                        var read = await portalApi.GetAsync<AIPortalMemberOptions>(portal, lookup.OptionsRoute, search.Length == 0 ? [new("pageSize", pageSize)] : [new("search", search), new("pageSize", pageSize)]);
                        if (!read.Succeeded)
                        {
                            AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveReadFailed, action.Code, userContext.UserId, "options", read.HttpStatus);
                            result.Failed = true;
                            return result;
                        }

                        options = read.Value!;
                        optionsBySearch[search] = options;
                    }

                    string at = (index + 1).ToString(CultureInfo.InvariantCulture);
                    if (member.Name == AIActionRequestLimits.AnyPerson)
                    {
                        if (index == request.Members.ToList().FindIndex(item => item.Name == AIActionRequestLimits.AnyPerson))
                        {
                            var candidates = options.People.Where(person => !rows.Any(row => row.UserId == person.Id)).Take(AIActionRequestLimits.CandidateCount).ToList();
                            problems.Add(candidates.Count == 0
                                ? AIActionPrompt.ResolveNoPeople
                                : string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveCandidates, string.Join(", ", candidates.Select(person => string.IsNullOrWhiteSpace(person.PersonGroup) ? AIDataToolText.Clean(person.Name, AIActionRequestLimits.MemberWordMaxLength) : $"{AIDataToolText.Clean(person.Name, AIActionRequestLimits.MemberWordMaxLength)} ({person.PersonGroup})")), anyWanted.ToString(CultureInfo.InvariantCulture)));
                        }

                        continue;
                    }

                    var (match, candidatesFound) = AIActionMembers.MatchPerson(member.Name, options.People, AIActionRequestLimits.LookupPageSize);
                    var role = AIActionMembers.MatchRole(member.Role, options.Roles);
                    if (match is null)
                    {
                        problems.Add(candidatesFound.Count == 0
                            ? string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolvePersonNone, at, member.Name)
                            : string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolvePersonSeveral, at, member.Name, string.Join(", ", candidatesFound.Take(AIActionRequestLimits.CandidateCount).Select(person => string.IsNullOrWhiteSpace(person.PersonGroup) ? AIDataToolText.Clean(person.Name, AIActionRequestLimits.MemberWordMaxLength) : $"{AIDataToolText.Clean(person.Name, AIActionRequestLimits.MemberWordMaxLength)} ({person.PersonGroup})"))));
                    }

                    if (role is null)
                    {
                        problems.Add(string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveRoleNone, at, member.Role, string.Join(", ", options.Roles.Select(item => AIDataToolText.Clean(item.Name, AIActionRequestLimits.MemberWordMaxLength)))));
                    }

                    if (match is null || role is null)
                    {
                        continue;
                    }

                    var same = rows.FirstOrDefault(row => row.UserId == match.Id && row.RoleId == role.Id);
                    if (same is not null && same.Id is not null)
                    {
                        problems.Add(string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveAlreadyMember, at, same.Person, same.Role, lookup.Noun));
                    }
                    else if (same is null)
                    {
                        rows.Add(new AIActionMemberRow { UserId = match.Id, Person = match.Name, RoleId = role.Id, Role = role.Name, DateFrom = joinDate, Status = AIActionMembers.StatusActive });
                    }
                }

                if (rows.Count > membersField.MaxItems)
                {
                    problems.Add(string.Format(CultureInfo.InvariantCulture, AIActionPrompt.ResolveTooManyMembers, membersField.MaxItems.ToString(CultureInfo.InvariantCulture)));
                }

                if (problems.Count > 0)
                {
                    result.Problems = problems;
                    return result;
                }

                if (rows.Count == keptCount && request.Members.Count > 0)
                {
                    // Nothing new to add (every person is already in the record in that role)
                    result.Problems.Add(AIActionPrompt.ResolveNothingToAdd);
                    return result;
                }

                values[membersField.Name] = AIActionMembers.Serialize(rows);
                if (record is not null)
                {
                    values["id"] = record.Id.ToString(CultureInfo.InvariantCulture);
                    values["name"] = record.Name;
                    values["establishedOn"] = established.ToString(AIActionRequestLimits.DateFormat, CultureInfo.InvariantCulture);
                    values["isActive"] = record.IsActive ? AIActionRequestLimits.TrueText : AIActionRequestLimits.FalseText;
                    values["vision"] = record.Vision;
                    values["mission"] = record.Mission;
                    values["description"] = record.Description;
                    values["allowPriestNun"] = record.AllowPriestNun ? AIActionRequestLimits.TrueText : AIActionRequestLimits.FalseText;
                    values["allowStaff"] = record.AllowStaff ? AIActionRequestLimits.TrueText : AIActionRequestLimits.FalseText;
                    values[AIActionPayload.HeldField] = AIActionPayload.FingerprintRecord(record);
                }

                var canonical = AIActionRouter.Canonicalize(action, values, limit);
                string[] carried = ["vision", "mission", "description"];
                bool textChanged = record is not null && carried.Any(name => !string.Equals((values.GetValueOrDefault(name) ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Trim(), canonical.Values.GetValueOrDefault(name) ?? string.Empty, StringComparison.Ordinal));
                if (canonical.Problems.Count > 0 || textChanged)
                {
                    // The values the portal holds cannot be sent back exactly as they are: nothing is prepared (never a silent change of an existing text)
                    AppLogger.LogWarning(logger, null, AIActionLogMessages.ResolveNotExact, action.Code, userContext.UserId);
                    result.Failed = true;
                    return result;
                }

                result.Request = new AIActionRequest { Action = action, Fields = canonical.Values };
                return result;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, AIActionLogMessages.ResolveFailed, action.Code, userContext.UserId);
                return new AIActionResolveResult { Failed = true };
            }
        }

        #endregion POST Methods
    }
}
