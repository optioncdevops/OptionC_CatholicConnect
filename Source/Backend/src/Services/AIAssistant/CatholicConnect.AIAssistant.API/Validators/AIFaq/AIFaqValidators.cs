namespace CatholicConnect.AIAssistant.API.Validators.AIFaq
{
    /// <summary>
    /// FluentValidation validator for AIFaqQueryDTO (the FAQ entry list): the shared paging rules, every filter within its allowed values (portal, page route, language, status) and a sort column of the list.
    /// </summary>
    public class AIFaqQueryDTOValidator: AbstractValidator<AIFaqQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIFaqQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PortalCode).Must(portal => AIRuleLimits.Portals.Contains(portal!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.PortalCode)).WithMessage(AIFaqMessages.PortalInvalid);
            RuleFor(input => input.RoutePath).MaximumLength(AIFaqLimits.RoutePathMaxLength).WithMessage(AIFaqMessages.RoutePathInvalid)
                .Must(route => route.Trim().StartsWith('/') && !route.Trim().Any(character => char.IsWhiteSpace(character) || char.IsControl(character))).When(input => !string.IsNullOrWhiteSpace(input.RoutePath)).WithMessage(AIFaqMessages.RoutePathInvalid);
            RuleFor(input => input.Language).Must(language => AIFaqLimits.Languages.Contains(language!.Trim())).When(input => !string.IsNullOrWhiteSpace(input.Language)).WithMessage(AIFaqMessages.LanguageInvalid);
            RuleFor(input => input.Status).Must(status => AIFaqLimits.Statuses.Contains(status!.Value)).When(input => input.Status.HasValue).WithMessage(AIFaqMessages.StatusInvalid);
            RuleFor(input => input.SortBy).Must(column => AIFaqLimits.SortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIFaqIdDTO (get one FAQ entry): a positive entry identifier.
    /// </summary>
    public class AIFaqIdDTOValidator: AbstractValidator<AIFaqIdDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIFaqIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIFaqMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIFaqBaseDTO, the rules every FAQ entry input shares: a language of en or es; a page route that is empty or a path (starts with a slash, no white space or control
    /// character, at most 200 characters); a question of 1 to 300 characters with no control character, at least one word and no sign of personal data; an answer of 1 to 4000 characters with no control
    /// character other than a line break or a tab; a token estimate of 0 to 100000 when given; and at most 20 other phrases, each held to the rules of the question (a blank phrase is ignored). The safety
    /// rules of the chat on the answer (a page that is not in the catalog, an organization name, a deletion proposal, ...) need the database and are applied by the service.
    /// </summary>
    public class AIFaqBaseDTOValidator: AbstractValidator<AIFaqBaseDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIFaqBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Language).Must(language => !string.IsNullOrWhiteSpace(language) && AIFaqLimits.Languages.Contains(language.Trim())).WithMessage(AIFaqMessages.LanguageInvalid);
            RuleFor(input => input.RoutePath).MaximumLength(AIFaqLimits.RoutePathMaxLength).WithMessage(AIFaqMessages.RoutePathInvalid)
                .Must(route => route.Trim().StartsWith('/') && !route.Trim().Any(character => char.IsWhiteSpace(character) || char.IsControl(character))).When(input => !string.IsNullOrWhiteSpace(input.RoutePath)).WithMessage(AIFaqMessages.RoutePathInvalid);
            RuleFor(input => input.QuestionText).Must(question => !string.IsNullOrWhiteSpace(question)).WithMessage(AIFaqMessages.QuestionRequired)
                .Must(question => question.Trim().Length <= AIFaqLimits.QuestionMaxLength).WithMessage(AIFaqMessages.QuestionTooLong)
                .Must(question => !question.Any(char.IsControl)).WithMessage(AIFaqMessages.QuestionInvalidCharacters)
                .Must(question => AIFaqMatcher.Normalize(question).Length > 0).WithMessage(AIFaqMessages.QuestionNoWords)
                .Must(question => !AIFaqMatcher.LooksPersonal(question)).WithMessage(AIFaqMessages.QuestionPersonalData);
            RuleFor(input => input.AnswerText).Must(answer => !string.IsNullOrWhiteSpace(answer)).WithMessage(AIFaqMessages.AnswerRequired)
                .Must(answer => answer.Trim().Length <= AIFaqLimits.AnswerMaxLength).WithMessage(AIFaqMessages.AnswerTooLong)
                .Must(answer => !answer.Any(character => char.IsControl(character) && character is not ('\n' or '\r' or '\t'))).WithMessage(AIFaqMessages.AnswerInvalidCharacters);
            RuleFor(input => input.EstimatedTokensSaved).InclusiveBetween(0, AIFaqLimits.EstimatedTokensMax).When(input => input.EstimatedTokensSaved.HasValue).WithMessage(AIFaqMessages.EstimateInvalid);
            RuleFor(input => input.Phrases).Must(phrases => phrases.Count <= AIFaqLimits.MaxPhrases).When(input => input.Phrases is not null).WithMessage(AIFaqMessages.TooManyPhrases);
            RuleForEach(input => input.Phrases).Must(phrase => string.IsNullOrWhiteSpace(phrase) || phrase.Trim().Length <= AIFaqLimits.QuestionMaxLength).WithMessage(AIFaqMessages.PhraseTooLong)
                .Must(phrase => string.IsNullOrWhiteSpace(phrase) || !phrase.Any(char.IsControl)).WithMessage(AIFaqMessages.QuestionInvalidCharacters)
                .Must(phrase => string.IsNullOrWhiteSpace(phrase) || AIFaqMatcher.Normalize(phrase).Length > 0).WithMessage(AIFaqMessages.QuestionNoWords)
                .Must(phrase => string.IsNullOrWhiteSpace(phrase) || !AIFaqMatcher.LooksPersonal(phrase)).WithMessage(AIFaqMessages.QuestionPersonalData);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIFaqDTO (add a FAQ entry): the shared rules and a portal of the knowledge catalog.
    /// </summary>
    public class AIFaqDTOValidator: AbstractValidator<AIFaqDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIFaqDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIFaqBaseDTOValidator());
            RuleFor(input => input.PortalCode).Must(portal => !string.IsNullOrWhiteSpace(portal) && AIRuleLimits.Portals.Contains(portal.Trim())).WithMessage(AIFaqMessages.PortalInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIFaqUpdateDTO (change a FAQ entry): the shared rules and a positive entry identifier.
    /// </summary>
    public class AIFaqUpdateDTOValidator: AbstractValidator<AIFaqUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIFaqUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIFaqBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIFaqMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIFaqStatusDTO (change the status of a FAQ entry): a positive entry identifier and a status of 1 Draft, 2 Active, 3 Needs Review or 4 Retired.
    /// </summary>
    public class AIFaqStatusDTOValidator: AbstractValidator<AIFaqStatusDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIFaqStatusDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIFaqMessages.IdRequired);
            RuleFor(input => input.Status).Must(status => AIFaqLimits.Statuses.Contains(status)).WithMessage(AIFaqMessages.StatusInvalid);
        }
    }
}
