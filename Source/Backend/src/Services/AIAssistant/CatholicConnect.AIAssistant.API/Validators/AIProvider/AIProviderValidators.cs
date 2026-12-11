namespace CatholicConnect.AIAssistant.API.Validators.AIProvider
{
    /// <summary>
    /// FluentValidation validator for AIProviderUpdateDTO (change a provider): a positive id, a name that fits its column and a base URL that passes the outbound URL policy. The validator knows
    /// no provider kind, so it lets a local address through (the shape and the never-allowed addresses are refused here: no credentials, query or fragment, no link-local, metadata or unspecified
    /// address); AIProviderService then applies the kind rule (https and a public address, except an OpenAI compatible provider) from the kind it reads in the database.
    /// </summary>
    public class AIProviderUpdateDTOValidator: AbstractValidator<AIProviderUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIProviderUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIProviderMessages.IdRequired);
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(AIProviderMessages.NameRequired)
                .Must(name => name.Trim().Length <= AIProviderLimits.ProviderNameMaxLength).WithMessage(AIProviderMessages.NameTooLong);
            RuleFor(input => input.BaseUrl).Must(url => url!.Trim().Length <= AIProviderLimits.BaseUrlMaxLength).When(input => !string.IsNullOrWhiteSpace(input.BaseUrl)).WithMessage(AIProviderMessages.BaseUrlTooLong);
            RuleFor(input => input.BaseUrl).Custom((url, context) =>
            {
                var problem = OutboundUrlPolicy.Evaluate(url!.Trim(), allowLocal: true);
                if (problem != OutboundUrlProblem.None)
                {
                    context.AddFailure(AIProviderUrlMessage.For(problem));
                }
            }).When(input => !string.IsNullOrWhiteSpace(input.BaseUrl) && input.BaseUrl.Trim().Length <= AIProviderLimits.BaseUrlMaxLength);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIProviderAddDTO (add an OpenAI compatible provider): a name up to 100, a code of lower case letters, digits and hyphens up to 50, and an https base URL up to 500 that passes the
    /// outbound URL policy for a public provider (no credentials, query or fragment; no private, loopback, link-local or metadata address). The check is on the text and on literal addresses only: no name lookup here.
    /// </summary>
    public class AIProviderAddDTOValidator: AbstractValidator<AIProviderAddDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIProviderAddDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Name).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(AIProviderMessages.NameRequired)
                .Must(name => name.Trim().Length <= AIProviderLimits.ProviderNameMaxLength).WithMessage(AIProviderMessages.NameTooLong);
            RuleFor(input => input.Code).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage(AIProviderMessages.CodeRequired)
                .Must(code => code.Length <= AIProviderLimits.ProviderCodeMaxLength).WithMessage(AIProviderMessages.CodeTooLong)
                .Matches(AIProviderLimits.ProviderCodePattern).WithMessage(AIProviderMessages.CodeInvalid);
            RuleFor(input => input.BaseUrl).Must(url => !string.IsNullOrWhiteSpace(url)).WithMessage(AIProviderMessages.BaseUrlRequired)
                .Must(url => url.Trim().Length <= AIProviderLimits.BaseUrlMaxLength).WithMessage(AIProviderMessages.BaseUrlTooLong)
                .Custom((url, context) =>
                {
                    var problem = OutboundUrlPolicy.Evaluate(url.Trim(), allowLocal: false);
                    if (problem != OutboundUrlProblem.None)
                    {
                        context.AddFailure(AIProviderUrlMessage.For(problem));
                    }
                });
        }
    }
    /// <summary>
    /// FluentValidation validator for AIModelQueryDTO: a provider id, when given, is positive.
    /// </summary>
    public class AIModelQueryDTOValidator: AbstractValidator<AIModelQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIModelQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ProviderId).GreaterThan(0).When(input => input.ProviderId.HasValue).WithMessage(AIProviderMessages.IdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIModelBaseDTO: the display name, the size (1 small to 3 large, or none), and the context window and output limit within the bounds (the output limit not above the context window).
    /// </summary>
    public class AIModelBaseDTOValidator: AbstractValidator<AIModelBaseDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIModelBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.DisplayName).Must(name => !string.IsNullOrWhiteSpace(name)).WithMessage(AIProviderMessages.ModelNameRequired)
                .Must(name => name.Trim().Length <= AIProviderLimits.ModelNameMaxLength).WithMessage(AIProviderMessages.ModelNameTooLong);
            RuleFor(input => input.SizeTier).InclusiveBetween(AIProviderLimits.SizeTierMin, AIProviderLimits.SizeTierMax).When(input => input.SizeTier.HasValue).WithMessage(AIProviderMessages.SizeTierInvalid);
            RuleFor(input => input.ContextWindow).InclusiveBetween(AIProviderLimits.TokenLimitMin, AIProviderLimits.TokenLimitMax).When(input => input.ContextWindow.HasValue).WithMessage(AIProviderMessages.TokenLimitOutOfRange);
            RuleFor(input => input.MaxOutputTokens).InclusiveBetween(AIProviderLimits.TokenLimitMin, AIProviderLimits.TokenLimitMax).When(input => input.MaxOutputTokens.HasValue).WithMessage(AIProviderMessages.TokenLimitOutOfRange);
            RuleFor(input => input.MaxOutputTokens).LessThanOrEqualTo(input => input.ContextWindow).When(input => input.MaxOutputTokens.HasValue && input.ContextWindow.HasValue).WithMessage(AIProviderMessages.MaxOutputExceedsContext);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIModelDTO (add a model): the shared rules, a positive provider and a model code of letters, digits and . _ - : / within its column.
    /// </summary>
    public class AIModelDTOValidator: AbstractValidator<AIModelDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIModelDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIModelBaseDTOValidator());
            RuleFor(input => input.ProviderId).GreaterThan(0).WithMessage(AIProviderMessages.IdRequired);
            RuleFor(input => input.ModelCode).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage(AIProviderMessages.ModelCodeRequired)
                .Must(code => code.Length <= AIProviderLimits.ModelCodeMaxLength).WithMessage(AIProviderMessages.ModelCodeTooLong)
                .Matches(AIProviderLimits.ModelCodePattern).WithMessage(AIProviderMessages.ModelCodeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIModelUpdateDTO (change a model): the shared rules and a positive model id.
    /// </summary>
    public class AIModelUpdateDTOValidator: AbstractValidator<AIModelUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIModelUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIModelBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(AIProviderMessages.ModelIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AITokenWeightDTO (change token weights): each of the four weights from 0 to 10 with at most four decimals, and a model id, when given, that is positive.
    /// </summary>
    public class AITokenWeightDTOValidator: AbstractValidator<AITokenWeightDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AITokenWeightDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.ModelId).GreaterThan(0).When(input => input.ModelId.HasValue).WithMessage(AIProviderMessages.WeightModelInvalid);
            RuleFor(input => input.InputWeight).Cascade(CascadeMode.Stop).InclusiveBetween(AIProviderLimits.WeightMin, AIProviderLimits.WeightMax).WithMessage(AIProviderMessages.WeightOutOfRange)
                .PrecisionScale(AIProviderLimits.WeightPrecision, AIProviderLimits.WeightScale, true).WithMessage(AIProviderMessages.WeightTooPrecise);
            RuleFor(input => input.OutputWeight).Cascade(CascadeMode.Stop).InclusiveBetween(AIProviderLimits.WeightMin, AIProviderLimits.WeightMax).WithMessage(AIProviderMessages.WeightOutOfRange)
                .PrecisionScale(AIProviderLimits.WeightPrecision, AIProviderLimits.WeightScale, true).WithMessage(AIProviderMessages.WeightTooPrecise);
            RuleFor(input => input.CacheWriteWeight).Cascade(CascadeMode.Stop).InclusiveBetween(AIProviderLimits.WeightMin, AIProviderLimits.WeightMax).WithMessage(AIProviderMessages.WeightOutOfRange)
                .PrecisionScale(AIProviderLimits.WeightPrecision, AIProviderLimits.WeightScale, true).WithMessage(AIProviderMessages.WeightTooPrecise);
            RuleFor(input => input.CacheReadWeight).Cascade(CascadeMode.Stop).InclusiveBetween(AIProviderLimits.WeightMin, AIProviderLimits.WeightMax).WithMessage(AIProviderMessages.WeightOutOfRange)
                .PrecisionScale(AIProviderLimits.WeightPrecision, AIProviderLimits.WeightScale, true).WithMessage(AIProviderMessages.WeightTooPrecise);
        }
    }
}
