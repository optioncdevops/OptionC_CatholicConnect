namespace CatholicConnect.AIAssistant.Application.Services.AIDataTool
{
    /// <summary>
    /// Business-logic implementation of IAIDataAnswerService: the provider-agnostic data answer loop of the portal chat.
    /// Service Responsibility:
    /// - Calls the model through IAIModelCallService (the same path, keys, adapters and token counts as an ordinary chat message); it never talks to a provider itself.
    /// - Step 1, the router call: the prompt lists only the tools this portal and role may use and asks for either an answer or ONE strict JSON line asking for a tool. The reply is read defensively
    ///   (AIDataToolRouter): a tool that is not offered, a bad argument, junk or more than one request is never run.
    /// - Step 2, the answer call: the tool result goes to the model as a clearly delimited UNTRUSTED DATA turn; the model writes the final answer from it. A further tool may be asked for, up to
    ///   AIChat:DataToolMaxCallsPerMessage tool runs in all; every model call is one more usage row.
    /// - The scope of every tool run comes from the token inside IAIDataToolService, never from the model.
    /// - Actions (phase 4): when the user's role may make actions, the prompt also carries the actions block and a reply with ONE valid action request ends the loop with that request (AIActionRouter: the same defensive reading,
    ///   the values checked against the catalog). A request with a missing or wrong value sends the model back (at most AIActionRequestLimits.MaxRounds times) with the exact problems so it asks the user in plain text. Nothing is
    ///   created or written here: the chat stores the request as an approval card.
    /// </summary>
    public class AIDataAnswerService(IAIDataToolService tools, IAIModelCallService modelCall, UserContextData userContext, IOptions<AIChatSetting> options, IAIActionResolver resolver, TimeProvider timeProvider, ILogger<AIDataAnswerService> logger): IAIDataAnswerService
    {
        #region POST Methods

        /// <summary>
        /// Runs the data answer loop for one chat message.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the chat answer with the data of the signed-in organization through the curated tools, with no model-written SQL and with every provider.
        /// Request Flow: AIChatService.SendAIChatMessageAsync() -> AIDataAnswerService.RunAsync() -> IAIModelCallService.CallAsync() and IAIDataToolService.RunToolAsync(), in turn.
        /// Validation Details: The tools given are the ones the rights check offered to this user; the reply of the model is parsed by AIDataToolRouter.Parse against exactly those tools.
        /// Business Logic: Each round calls the model with the tools block (the calls left are named in it; with none left the model is told to answer now). No request in the reply = the answer. One valid request = the tool runs
        /// and its result is added as an assistant turn (the request in canonical form) and a user turn (the result between random markers), then the model is called again. An unusable request, or a request when no call
        /// is left, runs nothing and the reply becomes the standard "could not look it up" text in the user's language. Every call is kept for the usage rows; the tool runs are kept for the audit.
        /// Repository Interaction: None directly (the model call service and the tool service do the reads).
        /// Action requests: with actions offered, a reply with no tool request is also read for an action request. One valid request ends the loop (the request is in the result); an unusable one is answered by a feedback turn that names
        /// the problems (up to AIActionRequestLimits.MaxRounds times), then by the standard "could not prepare" text.
        /// Response Details: Every model call, the final call (a failed call ends the loop and is the final), the runs, whether tools were used and the action request, if any.
        /// </remarks>
        /// <param name="request">The model, the prompt blocks, the turns, the tools and the actions offered.</param>
        /// <returns>Every model call made, the final call, the tool runs and whether tools were used.</returns>
        public async Task<AIDataAnswerResult> RunAsync(AIDataAnswerRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            var setting = options.Value;
            int maxCalls = setting.DataToolMaxCallsPerMessage;
            int maxRows = setting.DataToolMaxRows;
            var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime.AddHours(AIActionRequestLimits.LatestUtcOffsetHours));
            var result = new AIDataAnswerResult();
            var turns = new List<AIChatTurn>(request.Turns);
            int used = 0;
            int actionRounds = 0;
            // The user's own message of this round: a chart request keeps the full card, and an overview card shows only the figures the message names
            string? question = request.Turns.LastOrDefault(turn => turn.Role == AIChatLimits.UserRole)?.Text;
            bool chartRequested = AIVisualRequest.WantsChart(question);
            bool dataRead = false;
            while (true)
            {
                var blocks = request.SystemBlocks.Select(block => new AIPromptBlock { Text = block.Text, CacheBreakpoint = block.CacheBreakpoint }).ToList();
                if (request.Tools.Count > 0)
                {
                    blocks[request.ToolsBlockIndex].Text = used < maxCalls ? AIDataToolRouter.BuildToolsBlock(request.Tools, maxRows, maxCalls - used) : AIDataToolPrompt.NoMoreTools;
                }

                if (request.Actions.Count > 0)
                {
                    blocks[request.ActionsBlockIndex].Text = AIActionRouter.BuildActionsBlock(request.Actions, request.NotAllowedActions, today);
                }

                var call = await modelCall.CallAsync(new AIModelCallRequest
                {
                    CredentialId = request.CredentialId,
                    ModelCode = request.ModelCode,
                    MaxOutputTokens = request.MaxOutputTokens,
                    SystemBlocks = blocks,
                    Turns = turns
                });
                result.Calls.Add(call);
                result.Final = call;
                if (!call.Succeeded || string.IsNullOrWhiteSpace(call.Text))
                {
                    return result;
                }

                var parsed = request.Tools.Count > 0 ? AIDataToolRouter.Parse(call.Text, request.Tools, maxRows) : new AIDataToolParseResult { Kind = AIDataToolParseKind.NoRequest };
                if (parsed.Kind == AIDataToolParseKind.NoRequest)
                {
                    result.UsedTools = used > 0;
                    var proposal = request.Actions.Count > 0 ? AIActionRouter.Parse(call.Text, request.Actions, today) : new AIActionParseResult { Kind = AIActionParseKind.NoRequest };
                    if (used > 0 && proposal.Kind is not (AIActionParseKind.NoRequest or AIActionParseKind.PlainText))
                    {
                        // Text that came from data (a message, an announcement, a name) can carry words that look like a request: when portal data was read in this message, no action or choice is taken from the answer; the user asks again
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.RequestRejected, userContext.UserId, AIActionReasons.AfterDataRead);
                        call.Text = AIActionTexts.Get(AIActionText.ProposalFailed, request.Language);
                        result.ActionFailed = true;
                        return result;
                    }

                    if (proposal.Kind == AIActionParseKind.Ask)
                    {
                        // A choice: the question is the answer and the options go with it (the model's own JSON never reaches the user)
                        call.Text = proposal.Choices!.Question;
                        result.Choices = proposal.Choices;
                        return result;
                    }

                    if (proposal.Kind == AIActionParseKind.PlainText)
                    {
                        // A choice that cannot be used whole but has a usable question: only the question is shown
                        AppLogger.LogWarning(logger, null, AIActionLogMessages.RequestRejected, userContext.UserId, proposal.Reason);
                        call.Text = proposal.Text!;
                        return result;
                    }

                    if (proposal.Kind == AIActionParseKind.Request)
                    {
                        // The people the model named are looked up in the portal with the user's own token: exactly one match each, else the model is told what to ask the user
                        var resolved = await resolver.ResolveAsync(proposal.Request!, request.Portal);
                        if (resolved.Request is not null)
                        {
                            result.Action = resolved.Request;
                            return result;
                        }

                        if (resolved.Failed)
                        {
                            call.Text = AIActionTexts.Get(AIActionText.ResolveFailed, request.Language);
                            result.ActionFailed = true;
                            return result;
                        }

                        proposal = new AIActionParseResult { Kind = AIActionParseKind.Invalid, Reason = AIActionReasons.Unresolved, Problems = resolved.Problems, ActionCode = proposal.ActionCode };
                    }

                    if (proposal.Kind == AIActionParseKind.NoRequest)
                    {
                        if (chartRequested && dataRead && !result.Visuals.Any(card => card.Charts.Count > 0))
                        {
                            // The user asked for a chart and the data read gave none (a tool with no chart, or rows that are not complete): the answer says so in a standard sentence
                            call.Text = $"{call.Text}\n\n{AIVisualTexts.Get(AIVisualText.NoChart, request.Language)}";
                        }

                        return result;
                    }

                    // The model asked for an action that cannot be prepared (a missing or wrong value, an action that is not offered): it is told exactly what is wrong, once or twice, so it asks the user for the missing
                    // value in plain text or corrects itself. Nothing is created; when it still fails, the user gets the standard text.
                    AppLogger.LogWarning(logger, null, AIActionLogMessages.RequestRejected, userContext.UserId, proposal.Reason);
                    var formAction = proposal.ActionCode is null || proposal.Reason == AIActionReasons.UnknownAction ? null : request.Actions.FirstOrDefault(action => action.Code == proposal.ActionCode && action.HasForm());
                    if (formAction is not null)
                    {
                        // An action with a form needs no question in text and no second model call: the user fills a box for each field (the form is the portal's own, so the values are checked by the same rules)
                        call.Text = AIActionTexts.Get(AIActionText.FormOpened, request.Language).Replace("{title}", formAction.Title, StringComparison.Ordinal);
                        result.FormAction = formAction;
                        return result;
                    }

                    if (actionRounds >= AIActionRequestLimits.MaxRounds)
                    {
                        call.Text = AIActionTexts.Get(AIActionText.ProposalFailed, request.Language);
                        result.ActionFailed = true;
                        return result;
                    }

                    actionRounds++;
                    turns.Add(new AIChatTurn { Role = AIChatLimits.AssistantRole, Text = ConversionHelper.ToClippedText(call.Text, AIActionRequestLimits.RejectedEchoMaxChars) });
                    turns.Add(new AIChatTurn { Role = AIChatLimits.UserRole, Text = AIActionRouter.BuildFeedback(proposal) });
                    continue;
                }

                result.UsedTools = true;
                if (parsed.Kind == AIDataToolParseKind.Invalid || used >= maxCalls || parsed.Request is null)
                {
                    if (parsed.Kind == AIDataToolParseKind.Invalid)
                    {
                        AppLogger.LogWarning(logger, null, AIChatLogMessages.DataToolRequestRejected, userContext.UserId, parsed.Reason);
                    }
                    else
                    {
                        AppLogger.LogWarning(logger, null, AIChatLogMessages.DataToolLimitReached, maxCalls, userContext.UserId);
                    }

                    call.Text = AIChatTexts.Get(AIChatText.DataLookupFailed, request.Language);
                    return result;
                }

                var run = await tools.RunToolAsync(request.Portal, parsed.Request);
                result.Runs.Add(new AIDataToolRunRecord { ToolCode = parsed.Request.Tool.Code, Status = run.Status, ResultRows = run.Result?.Rows.Count ?? 0, DurationMs = run.DurationMs });
                used++;
                dataRead |= run.Status == AIDataToolRunStatus.Success;
                if (run.Status == AIDataToolRunStatus.Success && run.Result is not null && AIVisualBuilder.Build(parsed.Request.Tool.Code, run.Result, request.Language, question) is { } visual)
                {
                    // The figures of the run are drawn as a card the server built from the rows (never from the model's words); only the last cards of the message are kept
                    if (chartRequested && AIVisualBuilder.BuildTimeline(parsed.Request.Tool.Code, run.Result, request.Language) is { } timeline)
                    {
                        // The user asked for a chart: the rows of an events or birthdays run are counted per day or week, when the rows are complete
                        visual.Charts.Add(timeline);
                    }

                    result.Visuals.Add(visual);
                    if (result.Visuals.Count > AIVisualLimits.MaxCards)
                    {
                        result.Visuals.RemoveAt(0);
                    }
                }

                turns.Add(new AIChatTurn { Role = AIChatLimits.AssistantRole, Text = AIDataToolRouter.ToCanonicalJson(parsed.Request) });
                turns.Add(new AIChatTurn { Role = AIChatLimits.UserRole, Text = AIDataToolText.BuildResultBlock(AIDataToolText.NewToken(), parsed.Request.Tool, run) });
            }
        }

        #endregion POST Methods
    }
}
