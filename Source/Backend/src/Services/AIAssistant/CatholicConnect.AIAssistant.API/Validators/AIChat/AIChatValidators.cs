namespace CatholicConnect.AIAssistant.API.Validators.AIChat
{
    /// <summary>
    /// FluentValidation validator for AIChatMessageDTO: the message is required, at most 4000 characters and free of control characters (a line break and a tab are allowed); the page route is
    /// empty or a path that starts with a slash, has no white space or control character and is at most 200 characters; the conversation id is not negative; the optional model id is positive. The diocese, parish and user are not
    /// fields of the request.
    /// </summary>
    public class AIChatMessageDTOValidator: AbstractValidator<AIChatMessageDTO>
    {
        /// <summary>
        /// Builds the rules of the message DTO.
        /// </summary>
        public AIChatMessageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Message).NotEmpty().WithMessage(AIChatMessages.MessageRequired)
                .Must(message => message.Trim().Length > 0).WithMessage(AIChatMessages.MessageRequired)
                .MaximumLength(AIChatLimits.MessageMaxLength).WithMessage(AIChatMessages.MessageTooLong)
                .Must(message => !message.Any(character => char.IsControl(character) && character is not ('\n' or '\r' or '\t'))).WithMessage(AIChatMessages.MessageInvalidCharacters);
            RuleFor(input => input.RoutePath).MaximumLength(AIChatLimits.RoutePathMaxLength).WithMessage(AIChatMessages.RoutePathInvalid)
                .Must(route => route.StartsWith('/') && !route.Any(character => char.IsWhiteSpace(character) || char.IsControl(character))).When(input => !string.IsNullOrEmpty(input.RoutePath)).WithMessage(AIChatMessages.RoutePathInvalid);
            RuleFor(input => input.ConversationId).GreaterThanOrEqualTo(0).When(input => input.ConversationId.HasValue).WithMessage(AIChatMessages.ConversationIdInvalid);
            RuleFor(input => input.ModelId).GreaterThan(0).When(input => input.ModelId.HasValue).WithMessage(AIChatMessages.ModelIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIChatStartConversationDTO: the optional model id is positive.
    /// </summary>
    public class AIChatStartConversationDTOValidator: AbstractValidator<AIChatStartConversationDTO>
    {
        /// <summary>
        /// Builds the rules of the start input.
        /// </summary>
        public AIChatStartConversationDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ModelId).GreaterThan(0).When(input => input.ModelId.HasValue).WithMessage(AIChatMessages.ModelIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIChatActionKeyDTO, the body of ApproveAIChatAction and RejectAIChatAction: the card id must be positive. The server decides the rest (the card must be the user's and Pending).
    /// </summary>
    public class AIChatActionKeyDTOValidator: AbstractValidator<AIChatActionKeyDTO>
    {
        /// <summary>
        /// Creates the validator: the identifier of the card is required.
        /// </summary>
        public AIChatActionKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIActionMessages.ActionIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIChatActionPrepareDTO, the body of PrepareAIChatAction: the action code is required and at most 60 characters, the conversation id is not negative, there are at most 30 values and each
    /// is at most 4000 characters with no control character (a line break is allowed). The action then checks each value with its own rules.
    /// </summary>
    public class AIChatActionPrepareDTOValidator: AbstractValidator<AIChatActionPrepareDTO>
    {
        /// <summary>
        /// Creates the validator for the in-chat form body.
        /// </summary>
        public AIChatActionPrepareDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ActionCode).NotEmpty().WithMessage(AIActionMessages.FormActionRequired).MaximumLength(AIActionLimits.ActionCodeMaxLength).WithMessage(AIActionMessages.FormActionRequired);
            RuleFor(input => input.ConversationId).GreaterThanOrEqualTo(0).When(input => input.ConversationId.HasValue).WithMessage(AIChatMessages.ConversationIdInvalid);
            RuleFor(input => input.Values).NotNull().WithMessage(AIActionMessages.FormValuesInvalid)
                .Must(values => values.Count <= AIActionLimits.FormValuesMaxCount).WithMessage(AIActionMessages.FormValuesInvalid)
                .Must(values => values.Values.All(value => value is null || (value.Length <= AIActionLimits.FormValueMaxLength && !value.Any(character => char.IsControl(character) && character is not ('\n' or '\r' or '\t'))))).WithMessage(AIActionMessages.FormValuesInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIChatConversationKeyDTO: the conversation id is positive.
    /// </summary>
    public class AIChatConversationKeyDTOValidator: AbstractValidator<AIChatConversationKeyDTO>
    {
        /// <summary>
        /// Builds the rules of the conversation key.
        /// </summary>
        public AIChatConversationKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIChatMessages.ConversationIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIChatConversationQueryDTO: the shared paging rules; the only sort column is LastMessageAt (the list is always newest first).
    /// </summary>
    public class AIChatConversationQueryDTOValidator: AbstractValidator<AIChatConversationQueryDTO>
    {
        /// <summary>
        /// Builds the rules of the conversation list query.
        /// </summary>
        public AIChatConversationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.SortBy).Must(column => AIChatLimits.ConversationSortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKeyTestDTO: the key id is positive.
    /// </summary>
    public class AIKeyTestDTOValidator: AbstractValidator<AIKeyTestDTO>
    {
        /// <summary>
        /// Builds the rules of the key test.
        /// </summary>
        public AIKeyTestDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AICustomerKeyMessages.KeyIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AICustomerTestMessageDTO: the AI customer is positive and the optional message is at most 500 characters without control characters.
    /// </summary>
    public class AICustomerTestMessageDTOValidator: AbstractValidator<AICustomerTestMessageDTO>
    {
        /// <summary>
        /// Builds the rules of the test message.
        /// </summary>
        public AICustomerTestMessageDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.AccountId).GreaterThan(0).WithMessage(AICustomerMessages.IdRequired);
            RuleFor(input => input.Message).MaximumLength(AIChatLimits.TestMessageMaxLength).WithMessage(AIKeyTestMessages.TestMessageTooLong)
                .Must(message => !message.Any(character => char.IsControl(character) && character is not ('\n' or '\r' or '\t'))).When(input => input.Message is not null).WithMessage(AIChatMessages.MessageInvalidCharacters);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIChatRenameDTO: the conversation id is positive, the title is not blank, at most 200 characters and has no control character.
    /// </summary>
    public class AIChatRenameDTOValidator: AbstractValidator<AIChatRenameDTO>
    {
        /// <summary>
        /// Builds the rules of the rename request.
        /// </summary>
        public AIChatRenameDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIChatMessages.ConversationIdInvalid);
            RuleFor(input => input.Title).NotEmpty().WithMessage(AIChatMessages.ConversationTitleInvalid)
                .Must(title => title.Trim().Length > 0 && title.Length <= AIChatLimits.TitleMaxLength && !title.Any(char.IsControl)).WithMessage(AIChatMessages.ConversationTitleInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIChatFavoriteDTO: the conversation id is positive.
    /// </summary>
    public class AIChatFavoriteDTOValidator: AbstractValidator<AIChatFavoriteDTO>
    {
        /// <summary>
        /// Builds the rules of the favorite request.
        /// </summary>
        public AIChatFavoriteDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIChatMessages.ConversationIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIChatFeedbackDTO: the answer id is positive, the rating is 0, 1 or 2 and the reason is at most 300 characters with no control character.
    /// </summary>
    public class AIChatFeedbackDTOValidator: AbstractValidator<AIChatFeedbackDTO>
    {
        /// <summary>
        /// Builds the rules of the feedback request.
        /// </summary>
        public AIChatFeedbackDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MessageId).GreaterThan(0).WithMessage(AIChatMessages.AnswerIdInvalid);
            RuleFor(input => input.Rating).InclusiveBetween(0, 2).WithMessage(AIChatMessages.FeedbackRatingInvalid);
            RuleFor(input => input.Comment).Must(comment => comment is null || (comment.Length <= AIChatLimits.FeedbackCommentMaxLength && !comment.Any(char.IsControl))).WithMessage(AIChatMessages.FeedbackCommentInvalid);
        }
    }
}
