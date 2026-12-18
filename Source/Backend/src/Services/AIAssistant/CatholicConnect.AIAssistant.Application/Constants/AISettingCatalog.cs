namespace CatholicConnect.AIAssistant.Application.Constants
{
    /// <summary>
    /// The value types of a setting of the AI Settings page. The text is what the API returns in the type column and what the page uses to choose a control.
    /// </summary>
    public static class AISettingTypes
    {
        /// <summary>A whole number.</summary>
        public const string Int = "Int";

        /// <summary>A decimal number.</summary>
        public const string Decimal = "Decimal";

        /// <summary>On or off (true or false).</summary>
        public const string Bool = "Bool";

        /// <summary>A short text: letters, digits, dots, dashes and underscores.</summary>
        public const string Text = "Text";

        /// <summary>The stored and returned text of an on flag.</summary>
        public const string TrueText = "true";

        /// <summary>The stored and returned text of an off flag.</summary>
        public const string FalseText = "false";
    }

    /// <summary>
    /// The settings class a setting belongs to (the section of appsettings that supplies its base value).
    /// </summary>
    public static class AISettingTargets
    {
        /// <summary>The AIChat section, class <see cref="AIChatSetting"/>.</summary>
        public const string Chat = AIChatSetting.SectionName;

        /// <summary>The AIRetention section, class <see cref="AIRetentionSetting"/>.</summary>
        public const string Retention = AIRetentionSetting.SectionName;
    }

    /// <summary>
    /// The groups of the AI Settings page, in the order the page shows them.
    /// </summary>
    public static class AISettingGroups
    {
        /// <summary>The answer the assistant gives.</summary>
        public const string Answers = "Answers";

        /// <summary>The conversation history sent with a message.</summary>
        public const string History = "History";

        /// <summary>The per-day limits.</summary>
        public const string Limits = "Limits";

        /// <summary>The per-minute limits of the chat.</summary>
        public const string RateLimits = "Rate Limits";

        /// <summary>The calls to the AI provider.</summary>
        public const string ProviderCalls = "Provider Calls";

        /// <summary>The prompt cache.</summary>
        public const string Cache = "Cache";

        /// <summary>The FAQ answer store and the question statistics.</summary>
        public const string Faq = "FAQ";

        /// <summary>The data answers: the read-only data tools of the chat.</summary>
        public const string DataAnswers = "Data Answers";

        /// <summary>The changes the chat proposes and the user approves.</summary>
        public const string Actions = "Actions";

        /// <summary>The daily retention job.</summary>
        public const string Retention = "Retention";
    }

    /// <summary>
    /// The result of checking one value against the catalog.
    /// </summary>
    public enum AISettingCheckOutcome
    {
        /// <summary>The code is known and the value fits its type and range.</summary>
        Valid = 0,

        /// <summary>The code is not in the catalog (or is one of the settings that stay in appsettings).</summary>
        UnknownCode = 1,

        /// <summary>The value is not of the type of the setting.</summary>
        InvalidValue = 2,

        /// <summary>The value is of the right type but outside the allowed range (for a text: its length).</summary>
        OutOfRange = 3
    }

    /// <summary>
    /// The description of one setting of the AI Settings page: what the page shows and what the server accepts. The code is the property name of the settings class named by <see cref="Target"/>.
    /// </summary>
    public sealed class AISettingDefinition
    {
        /// <summary>Gets the setting code: the property name of the settings class.</summary>
        public required string Code { get; init; }

        /// <summary>Gets the settings class the property belongs to (<see cref="AISettingTargets"/>).</summary>
        public required string Target { get; init; }

        /// <summary>Gets the group the page shows the setting under (<see cref="AISettingGroups"/>).</summary>
        public required string Group { get; init; }

        /// <summary>Gets the label of the field, in Title Case.</summary>
        public required string Label { get; init; }

        /// <summary>Gets the description of the setting, in sentence case.</summary>
        public required string Description { get; init; }

        /// <summary>Gets the value type (<see cref="AISettingTypes"/>).</summary>
        public required string Type { get; init; }

        /// <summary>Gets the lowest allowed value; for a text, the shortest length; null for a flag.</summary>
        public decimal? Min { get; init; }

        /// <summary>Gets the highest allowed value; for a text, the longest length; null for a flag.</summary>
        public decimal? Max { get; init; }

        /// <summary>Gets the default of the code as text (the value the settings class has when nothing sets it).</summary>
        public required string DefaultValue { get; init; }

        /// <summary>Gets a value indicating whether the running service uses a changed value without a restart.</summary>
        public bool AppliesLive { get; init; }
    }

    /// <summary>
    /// The catalog of the settings that can be kept in the database (table AIAssistant.SettingOverride): every property of <see cref="AIChatSetting"/> and <see cref="AIRetentionSetting"/> except the three
    /// security pins AllowedProviderHosts, AllowedReplyHosts and AnthropicBaseUrl, which stay in appsettings only (staff cannot widen the outbound or reply allow-lists from the database or the page).
    /// The catalog is the server's rule set for a value (type, range, unknown code); the settings classes still normalise what they are given, so they stay the single place of the defaults.
    /// </summary>
    public static partial class AISettingCatalog
    {
        /// <summary>
        /// The settings in the order the page shows them (group, then the order here).
        /// </summary>
        public static IReadOnlyList<AISettingDefinition> All { get; } =
        [
            new() { Code = nameof(AIChatSetting.MaxOutputTokens), Target = AISettingTargets.Chat, Group = AISettingGroups.Answers, Label = "Maximum Answer Tokens", Description = "The most tokens one chat answer may have. A larger value allows longer answers and costs more.", Type = AISettingTypes.Int, Min = 1, Max = 64000, DefaultValue = "1024", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.ConciseAnswers), Target = AISettingTargets.Chat, Group = AISettingGroups.Answers, Label = "Ask For Short Answers", Description = "Asks the model for short, plain steps. Changing it changes the cached start of the prompt once for every user.", Type = AISettingTypes.Bool, DefaultValue = "true", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.ConciseWordLimit), Target = AISettingTargets.Chat, Group = AISettingGroups.Answers, Label = "Short Answer Word Limit", Description = "The number of words a short answer should stay under. It is a request to the model, not a cut: the maximum answer tokens stay the hard limit.", Type = AISettingTypes.Int, Min = 20, Max = 1000, DefaultValue = "120", AppliesLive = true },

            new() { Code = nameof(AIChatSetting.HistoryMessages), Target = AISettingTargets.Chat, Group = AISettingGroups.History, Label = "Messages Of History Sent", Description = "How many earlier messages of a conversation are read for a new message. Use an even number to keep the questions and answers paired.", Type = AISettingTypes.Int, Min = 2, Max = 100, DefaultValue = "6", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.HistoryOlderMessageChars), Target = AISettingTargets.Chat, Group = AISettingGroups.History, Label = "Older Message Length", Description = "The longest an older message of the history may be when it is sent to the model, in characters. The newest exchange is sent in full.", Type = AISettingTypes.Int, Min = 50, Max = 5000, DefaultValue = "300", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.HistoryMaxChars), Target = AISettingTargets.Chat, Group = AISettingGroups.History, Label = "History Size Limit", Description = "The most characters the whole history may have when it is sent to the model. The oldest messages are dropped first.", Type = AISettingTypes.Int, Min = 200, Max = 100000, DefaultValue = "4000", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.ConversationMessages), Target = AISettingTargets.Chat, Group = AISettingGroups.History, Label = "Messages Shown When Reopening", Description = "How many messages a reopened conversation shows.", Type = AISettingTypes.Int, Min = 1, Max = 500, DefaultValue = "500", AppliesLive = true },

            new() { Code = nameof(AIChatSetting.MessagesPerUserPerDay), Target = AISettingTargets.Chat, Group = AISettingGroups.Limits, Label = "Messages Per User Per Day", Description = "The most messages one user may send to the model in one UTC day. 0 turns the limit off. Answers from the FAQ are not counted.", Type = AISettingTypes.Int, Min = 0, Max = 1000000, DefaultValue = "200", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.ModelCallsPerAccountPerDay), Target = AISettingTargets.Chat, Group = AISettingGroups.Limits, Label = "Model Calls Per Customer Per Day", Description = "The most model calls one customer (a diocese or a parish) may make in one UTC day, all its users together. 0 turns the limit off. Answers from the FAQ are not counted.", Type = AISettingTypes.Int, Min = 0, Max = 10000000, DefaultValue = "2000", AppliesLive = true },

            new() { Code = nameof(AIChatSetting.MaxConcurrentSendsPerUser), Target = AISettingTargets.Chat, Group = AISettingGroups.RateLimits, Label = "Messages In Flight Per User", Description = "The most messages one user may have waiting for an answer at the same time. A further message is refused until the first has its answer.", Type = AISettingTypes.Int, Min = 1, Max = 50, DefaultValue = "1", AppliesLive = false },
            new() { Code = nameof(AIChatSetting.SendsPerMinutePerUser), Target = AISettingTargets.Chat, Group = AISettingGroups.RateLimits, Label = "Messages Per User Per Minute", Description = "The most messages one user may send in one minute.", Type = AISettingTypes.Int, Min = 1, Max = 1000, DefaultValue = "20", AppliesLive = false },
            new() { Code = nameof(AIChatSetting.ConversationStartsPerMinutePerUser), Target = AISettingTargets.Chat, Group = AISettingGroups.RateLimits, Label = "Conversations Started Per User Per Minute", Description = "The most conversations one user may start in one minute.", Type = AISettingTypes.Int, Min = 1, Max = 1000, DefaultValue = "10", AppliesLive = false },

            new() { Code = nameof(AIChatSetting.RequestTimeoutSeconds), Target = AISettingTargets.Chat, Group = AISettingGroups.ProviderCalls, Label = "Provider Call Timeout In Seconds", Description = "How long a call to the AI provider may take before it is stopped.", Type = AISettingTypes.Int, Min = 1, Max = 600, DefaultValue = "60", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.MaxResponseBytes), Target = AISettingTargets.Chat, Group = AISettingGroups.ProviderCalls, Label = "Largest Provider Answer In Bytes", Description = "The largest answer of the AI provider the service reads. A larger answer is refused.", Type = AISettingTypes.Int, Min = 1024, Max = 100000000, DefaultValue = "1000000", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.AnthropicVersion), Target = AISettingTargets.Chat, Group = AISettingGroups.ProviderCalls, Label = "Anthropic Version Header", Description = "The value of the anthropic-version header sent with every Anthropic call. Letters, digits, dots, dashes and underscores only.", Type = AISettingTypes.Text, Min = 1, Max = 40, DefaultValue = "2023-06-01", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.ConnectionTestMaxTokens), Target = AISettingTargets.Chat, Group = AISettingGroups.ProviderCalls, Label = "Connection Test Answer Tokens", Description = "The most tokens the answer of a key connection test may have. It is a cap, not a cost. Keep it at 256 or more: a reasoning model uses part of it for hidden thinking and fails the test when it is too small.", Type = AISettingTypes.Int, Min = 1, Max = 1000, DefaultValue = "256", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.TestMessageMaxTokens), Target = AISettingTargets.Chat, Group = AISettingGroups.ProviderCalls, Label = "Test Message Answer Tokens", Description = "The most tokens the answer to a staff test message may have. It is a cap, not a cost.", Type = AISettingTypes.Int, Min = 1, Max = 4000, DefaultValue = "512", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.TruncatedAnswerRetryFactor), Target = AISettingTargets.Chat, Group = AISettingGroups.ProviderCalls, Label = "Cut-Short Answer Retry Factor", Description = "When an OpenAI style model (for example a reasoning model on OpenRouter) uses the whole answer limit on hidden thinking and gives no text, the call is repeated once with the limit multiplied by this number. 1 turns the repeat off.", Type = AISettingTypes.Int, Min = 1, Max = 16, DefaultValue = "4", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.TruncatedAnswerRetryMaxTokens), Target = AISettingTargets.Chat, Group = AISettingGroups.ProviderCalls, Label = "Cut-Short Answer Retry Maximum Tokens", Description = "The largest answer limit the repeat of a cut-short call may ask for.", Type = AISettingTypes.Int, Min = 1, Max = 64000, DefaultValue = "8192", AppliesLive = true },

            new() { Code = nameof(AIChatSetting.CacheMinPrefixTokens), Target = AISettingTargets.Chat, Group = AISettingGroups.Cache, Label = "Prompt Cache Minimum Tokens", Description = "The fewest estimated tokens the fixed start of the prompt must have before the provider is asked to cache it. Set it to the real minimum of the model, usually 1024.", Type = AISettingTypes.Int, Min = 1, Max = 1000000, DefaultValue = "1024", AppliesLive = true },

            new() { Code = nameof(AIChatSetting.FaqEnabled), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "Answer From FAQ", Description = "Answers a question that matches an active FAQ entry with no model call and no tokens. Off sends every question to the model.", Type = AISettingTypes.Bool, DefaultValue = "true", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqSimilarityThreshold), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "FAQ Similarity Threshold", Description = "The lowest keyword overlap, from 0.01 to 1, that counts as the same question when no phrase matches exactly. The comparison ignores plurals, word endings, filler words such as want or need, and treats add, create and new as one word, but two different actions (add, edit, delete, view) never match. 0.75 is the measured balance: a lower value finds more, and a higher one finds fewer, questions.", Type = AISettingTypes.Decimal, Min = 0.01m, Max = 1m, DefaultValue = "0.75", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqMinTokens), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "FAQ Minimum Keywords", Description = "The fewest keywords a question needs for the keyword match. A shorter question can only match a phrase exactly.", Type = AISettingTypes.Int, Min = 1, Max = 50, DefaultValue = "2", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqMaxCandidates), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "FAQ Candidate Phrases", Description = "The most active phrases read from the database for the keyword match of one question.", Type = AISettingTypes.Int, Min = 1, Max = 1000, DefaultValue = "200", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqEstimatedTokensPerAnswer), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "FAQ Estimated Tokens Saved", Description = "The model tokens one FAQ answer is estimated to save when its entry names no estimate. It only feeds the usage report.", Type = AISettingTypes.Int, Min = 1, Max = 1000000, DefaultValue = "600", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqTenantNamesCacheMinutes), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "Organization Names Cache In Minutes", Description = "How long the list of organization names is kept in memory before it is read again. A new organization is known to the privacy check after this time at the latest.", Type = AISettingTypes.Int, Min = 1, Max = 1440, DefaultValue = "5", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqAnswersPerUserPerDay), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "FAQ Answers Per User Per Day", Description = "The most FAQ answers one user receives in one UTC day. Past it the questions go to the model. 0 turns the limit off.", Type = AISettingTypes.Int, Min = 0, Max = 1000000, DefaultValue = "300", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.QuestionStatEnabled), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "Count Asked Questions", Description = "Counts the questions people ask, which feeds the Top Questions list that staff turn into FAQ entries. It never blocks or fails the chat.", Type = AISettingTypes.Bool, DefaultValue = "true", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqAutoLearnEnabled), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "Learn FAQ Entries Automatically", Description = "Makes a FAQ entry of a question that was asked often enough, from the answer the model gave, checks it with the same safety rules as a staff-written answer and activates it with no staff step. Off, only staff make entries from the Top Questions list. It does nothing while counting asked questions or answering from the FAQ is off.", Type = AISettingTypes.Bool, DefaultValue = "true", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqAutoLearnMinAsks), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "Automatic FAQ Minimum Asks", Description = "How many times a question must have been asked before it becomes a FAQ entry automatically, from 2 to 1000.", Type = AISettingTypes.Int, Min = AIChatSetting.FaqAutoLearnMinAsksMin, Max = AIChatSetting.FaqAutoLearnMinAsksMax, DefaultValue = "3", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqLearnMinThumbsUp), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "Automatic FAQ Minimum Thumbs Up", Description = "How many thumbs up make a question a candidate of the automatic FAQ job even when it was asked fewer times than the minimum asks, from 1 to 50. The thumbs up must also outnumber the thumbs down: a question with more thumbs down than up is never learned automatically.", Type = AISettingTypes.Int, Min = AIChatSetting.FaqLearnMinThumbsUpMin, Max = AIChatSetting.FaqLearnMinThumbsUpMax, DefaultValue = "2", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqAutoLearnIntervalMinutes), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "Automatic FAQ Interval In Minutes", Description = "How many minutes the automatic FAQ job waits between two runs, from 5 to 1440.", Type = AISettingTypes.Int, Min = AIChatSetting.FaqAutoLearnIntervalMin, Max = AIChatSetting.FaqAutoLearnIntervalMax, DefaultValue = "30", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.FaqAutoLearnBatchSize), Target = AISettingTargets.Chat, Group = AISettingGroups.Faq, Label = "Automatic FAQ Batch Size", Description = "The most questions one run of the automatic FAQ job handles, from 1 to 100. What is left is handled by the next run.", Type = AISettingTypes.Int, Min = 1, Max = AIChatSetting.FaqAutoLearnBatchMax, DefaultValue = "20", AppliesLive = true },

            new() { Code = nameof(AIChatSetting.DataAnswersEnabled), Target = AISettingTargets.Chat, Group = AISettingGroups.DataAnswers, Label = "Answer With Portal Data", Description = "Lets the chat answer with data of the signed-in diocese or parish (a message, a count, a list of dates) through read-only tools. Each tool is offered only to a role that may read the same page. Off, the chat only explains how the portal works.", Type = AISettingTypes.Bool, DefaultValue = "true", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.DataToolMaxRows), Target = AISettingTargets.Chat, Group = AISettingGroups.DataAnswers, Label = "Rows Per Data Tool", Description = "The most rows one data tool gives the model, from 1 to 50. The model is also told the real total, so it can say that more exist.", Type = AISettingTypes.Int, Min = AIChatSetting.DataToolRowsMin, Max = AIChatSetting.DataToolRowsMax, DefaultValue = "20", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.DataToolMaxCallsPerMessage), Target = AISettingTargets.Chat, Group = AISettingGroups.DataAnswers, Label = "Data Tool Calls Per Message", Description = "The most data tools one chat message may use, from 1 to 3. Each tool use is one more model call, counted in the usage and in the daily limits.", Type = AISettingTypes.Int, Min = AIChatSetting.DataToolCallsMin, Max = AIChatSetting.DataToolCallsMax, DefaultValue = "2", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.DataToolTimeoutSeconds), Target = AISettingTargets.Chat, Group = AISettingGroups.DataAnswers, Label = "Data Tool Timeout In Seconds", Description = "How long the service waits for one data tool, from 1 to 30 seconds. A slower tool is answered as a failed lookup.", Type = AISettingTypes.Int, Min = AIChatSetting.DataToolTimeoutMin, Max = AIChatSetting.DataToolTimeoutMax, DefaultValue = "10", AppliesLive = true },

            new() { Code = nameof(AIChatSetting.ActionsEnabled), Target = AISettingTargets.Chat, Group = AISettingGroups.Actions, Label = "Let The Chat Propose Changes", Description = "Lets the chat prepare a change (create an announcement, add a vicariate) that the user approves on a card; only then is it sent to the portal with the user's own sign-in, so the portal checks the user's rights. Off, the chat never proposes a change.", Type = AISettingTypes.Bool, DefaultValue = "false", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.ActionApprovalMinutes), Target = AISettingTargets.Chat, Group = AISettingGroups.Actions, Label = "Approval Time In Minutes", Description = "How long a proposed change can be approved, from 1 to 120 minutes. After that the card expires and nothing is written.", Type = AISettingTypes.Int, Min = AIChatSetting.ActionApprovalMinutesMin, Max = AIChatSetting.ActionApprovalMinutesMax, DefaultValue = "15", AppliesLive = true },
            new() { Code = nameof(AIChatSetting.ActionTimeoutSeconds), Target = AISettingTargets.Chat, Group = AISettingGroups.Actions, Label = "Portal Answer Timeout In Seconds", Description = "How long the service waits for the portal to answer an approved change, from 1 to 60 seconds. A change with no answer is shown as failed and is never sent again.", Type = AISettingTypes.Int, Min = AIChatSetting.ActionTimeoutMin, Max = AIChatSetting.ActionTimeoutMax, DefaultValue = "20", AppliesLive = true },

            new() { Code = nameof(AIRetentionSetting.Enabled), Target = AISettingTargets.Retention, Group = AISettingGroups.Retention, Label = "Retention Job Enabled", Description = "Runs the daily clean-up of old chat text and old history rows. The number of days kept is not set here. Off in Development by default.", Type = AISettingTypes.Bool, DefaultValue = "false", AppliesLive = false },
            new() { Code = nameof(AIRetentionSetting.RunHourUtc), Target = AISettingTargets.Retention, Group = AISettingGroups.Retention, Label = "Retention Run Hour (UTC)", Description = "The hour of the day, from 0 to 23 in UTC, when the clean-up runs.", Type = AISettingTypes.Int, Min = AIRetentionSetting.HourMin, Max = AIRetentionSetting.HourMax, DefaultValue = "3", AppliesLive = false },
            new() { Code = nameof(AIRetentionSetting.BatchSize), Target = AISettingTargets.Retention, Group = AISettingGroups.Retention, Label = "Retention Batch Size", Description = "The rows one delete batch of the clean-up removes, from 100 to 10000.", Type = AISettingTypes.Int, Min = 100, Max = 10000, DefaultValue = "1000", AppliesLive = true },
            new() { Code = nameof(AIRetentionSetting.MaxBatches), Target = AISettingTargets.Retention, Group = AISettingGroups.Retention, Label = "Retention Batches Per Step", Description = "The most batches one step of a clean-up run does. What is left is removed by the next run.", Type = AISettingTypes.Int, Min = 1, Max = 100000, DefaultValue = "1000", AppliesLive = true },
        ];

        /// <summary>
        /// The settings by code (the code is the exact property name, so the comparison is case sensitive).
        /// </summary>
        public static IReadOnlyDictionary<string, AISettingDefinition> ByCode { get; } = All.ToDictionary(item => item.Code, StringComparer.Ordinal);

        private static readonly CompositeFormat _textLengthFormat = CompositeFormat.Parse(AISettingMessages.TextLengthOutOfRange);

        private static readonly CompositeFormat _rangeFormat = CompositeFormat.Parse(AISettingMessages.ValueOutOfRange);

        private static readonly CompositeFormat _wholeNumberFormat = CompositeFormat.Parse(AISettingMessages.ValueNotWholeNumber);

        private static readonly CompositeFormat _decimalNumberFormat = CompositeFormat.Parse(AISettingMessages.ValueNotDecimalNumber);

        private static readonly CompositeFormat _flagFormat = CompositeFormat.Parse(AISettingMessages.ValueNotFlag);

        private static readonly CompositeFormat _charactersFormat = CompositeFormat.Parse(AISettingMessages.ValueInvalidCharacters);

        /// <summary>The characters a text setting may hold: letters, digits, dots, dashes and underscores (a value that goes into an HTTP header).</summary>
        [GeneratedRegex(@"^[A-Za-z0-9._-]+$", RegexOptions.None, matchTimeoutMilliseconds: 250)]
        private static partial Regex TextPattern { get; }

        /// <summary>
        /// Finds a setting by its code.
        /// </summary>
        /// <param name="code">The setting code.</param>
        /// <returns>The setting, or null when the code is not in the catalog.</returns>
        public static AISettingDefinition? Find(string? code)
        {
            return code is not null && ByCode.TryGetValue(code, out var definition) ? definition : null;
        }

        /// <summary>
        /// Checks one value against the catalog: the code must be known, the value must be of the type of the setting and inside its range. The value is read strictly (no guessing), so a text that is
        /// not exactly a number or a flag is refused.
        /// </summary>
        /// <param name="code">The setting code.</param>
        /// <param name="value">The value as text.</param>
        /// <param name="canonical">The value in the form it is stored in (a number in invariant text, true or false, a trimmed text); empty when the value is not valid.</param>
        /// <returns>The outcome of the check.</returns>
        public static AISettingCheckOutcome Check(string? code, string? value, out string canonical)
        {
            canonical = string.Empty;
            var definition = Find(code);
            if (definition is null)
            {
                return AISettingCheckOutcome.UnknownCode;
            }

            switch (definition.Type)
            {
                case AISettingTypes.Int:
                    if (!ConversionHelper.TryToWholeNumber(value, out long whole))
                    {
                        return AISettingCheckOutcome.InvalidValue;
                    }

                    if (whole < definition.Min || whole > definition.Max)
                    {
                        return AISettingCheckOutcome.OutOfRange;
                    }

                    canonical = whole.ToString(CultureInfo.InvariantCulture);
                    return AISettingCheckOutcome.Valid;
                case AISettingTypes.Decimal:
                    if (!ConversionHelper.TryToDecimalNumber(value, out decimal number))
                    {
                        return AISettingCheckOutcome.InvalidValue;
                    }

                    if (number < definition.Min || number > definition.Max)
                    {
                        return AISettingCheckOutcome.OutOfRange;
                    }

                    canonical = ((double)number).ToString(CultureInfo.InvariantCulture);
                    return AISettingCheckOutcome.Valid;
                case AISettingTypes.Bool:
                    if (!ConversionHelper.TryToFlag(value, out bool flag))
                    {
                        return AISettingCheckOutcome.InvalidValue;
                    }

                    canonical = flag ? AISettingTypes.TrueText : AISettingTypes.FalseText;
                    return AISettingCheckOutcome.Valid;
                default:
                    string text = (value ?? string.Empty).Trim();
                    if (text.Length < definition.Min || text.Length > definition.Max)
                    {
                        return AISettingCheckOutcome.OutOfRange;
                    }

                    if (!TextPattern.IsMatch(text))
                    {
                        return AISettingCheckOutcome.InvalidValue;
                    }

                    canonical = text;
                    return AISettingCheckOutcome.Valid;
            }
        }

        /// <summary>
        /// Writes the sentence the user sees for a refused value, naming the setting.
        /// </summary>
        /// <param name="code">The setting code.</param>
        /// <param name="outcome">The outcome of <see cref="Check"/>.</param>
        /// <returns>The message; empty for a valid value.</returns>
        public static string Describe(string? code, AISettingCheckOutcome outcome)
        {
            var definition = Find(code);
            if (outcome == AISettingCheckOutcome.UnknownCode || definition is null)
            {
                return outcome == AISettingCheckOutcome.Valid ? string.Empty : AISettingMessages.UnknownCode;
            }

            string min = (definition.Min ?? 0).ToString(CultureInfo.InvariantCulture);
            string max = (definition.Max ?? 0).ToString(CultureInfo.InvariantCulture);
            return outcome switch
            {
                AISettingCheckOutcome.OutOfRange when definition.Type == AISettingTypes.Text => string.Format(CultureInfo.InvariantCulture, _textLengthFormat, definition.Label, min, max),
                AISettingCheckOutcome.OutOfRange => string.Format(CultureInfo.InvariantCulture, _rangeFormat, definition.Label, min, max),
                AISettingCheckOutcome.InvalidValue when definition.Type == AISettingTypes.Int => string.Format(CultureInfo.InvariantCulture, _wholeNumberFormat, definition.Label),
                AISettingCheckOutcome.InvalidValue when definition.Type == AISettingTypes.Decimal => string.Format(CultureInfo.InvariantCulture, _decimalNumberFormat, definition.Label),
                AISettingCheckOutcome.InvalidValue when definition.Type == AISettingTypes.Bool => string.Format(CultureInfo.InvariantCulture, _flagFormat, definition.Label),
                AISettingCheckOutcome.InvalidValue => string.Format(CultureInfo.InvariantCulture, _charactersFormat, definition.Label),
                AISettingCheckOutcome.Valid or AISettingCheckOutcome.UnknownCode => string.Empty,
                _ => string.Empty
            };
        }

        /// <summary>
        /// Gives a stored value to the settings class it belongs to, through the property setter, so the class still normalises what it is given (its clamps and defaults). The value must have passed
        /// <see cref="Check"/>.
        /// </summary>
        /// <param name="chat">The chat settings instance to change.</param>
        /// <param name="retention">The retention settings instance to change.</param>
        /// <param name="definition">The setting.</param>
        /// <param name="value">The canonical value (the output of <see cref="Check"/>).</param>
        public static void Apply(AIChatSetting chat, AIRetentionSetting retention, AISettingDefinition definition, string value)
        {
            ArgumentNullException.ThrowIfNull(chat);
            ArgumentNullException.ThrowIfNull(retention);
            ArgumentNullException.ThrowIfNull(definition);
            object target = definition.Target == AISettingTargets.Chat ? chat : retention;
            var property = target.GetType().GetProperty(definition.Code)!;
            object typed = definition.Type switch
            {
                AISettingTypes.Bool => bool.Parse(value),
                AISettingTypes.Text => value,
                AISettingTypes.Decimal => double.Parse(value, CultureInfo.InvariantCulture),
                _ => int.Parse(value, CultureInfo.InvariantCulture)
            };
            property.SetValue(target, Convert.ChangeType(typed, property.PropertyType, CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Reads the current value of a setting from a settings class as text, in the same form <see cref="Check"/> returns.
        /// </summary>
        /// <param name="chat">The chat settings instance.</param>
        /// <param name="retention">The retention settings instance.</param>
        /// <param name="definition">The setting.</param>
        /// <returns>The value as text.</returns>
        public static string Read(AIChatSetting chat, AIRetentionSetting retention, AISettingDefinition definition)
        {
            ArgumentNullException.ThrowIfNull(chat);
            ArgumentNullException.ThrowIfNull(retention);
            ArgumentNullException.ThrowIfNull(definition);
            object target = definition.Target == AISettingTargets.Chat ? chat : retention;
            object? value = target.GetType().GetProperty(definition.Code)!.GetValue(target);
            return value switch
            {
                bool flag => flag ? AISettingTypes.TrueText : AISettingTypes.FalseText,
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value?.ToString() ?? string.Empty
            };
        }
    }
}
