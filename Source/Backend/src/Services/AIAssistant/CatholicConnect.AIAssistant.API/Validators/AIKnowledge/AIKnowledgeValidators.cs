namespace CatholicConnect.AIAssistant.API.Validators.AIKnowledge
{
    /// <summary>
    /// FluentValidation validator for AIKnowledgeVersionQueryDTO (the version list): the shared paging rules, a portal code of lower-case letters, digits and hyphens, a status of 1 to 4, a positive
    /// version filter and a sort column of the list.
    /// </summary>
    public class AIKnowledgeVersionQueryDTOValidator: AbstractValidator<AIKnowledgeVersionQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgeVersionQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PortalCode).MaximumLength(AIKnowledgeLimits.PortalCodeMaxLength).WithMessage(AIKnowledgeMessages.PortalInvalid).Matches(AIKnowledgeLimits.PortalCodePattern).WithMessage(AIKnowledgeMessages.PortalInvalid).When(input => !string.IsNullOrWhiteSpace(input.PortalCode));
            RuleFor(input => input.Status).InclusiveBetween(AIKnowledgeStatus.Draft, AIKnowledgeStatus.Discarded).When(input => input.Status.HasValue).WithMessage(AIKnowledgeMessages.StatusInvalid);
            RuleFor(input => input.VersionId).GreaterThan(0).When(input => input.VersionId.HasValue).WithMessage(AIKnowledgeMessages.FilterIdInvalid);
            RuleFor(input => input.SortBy).Must(column => AIKnowledgeLimits.VersionSortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgePageQueryDTO (the page list of a version): the shared paging rules, a positive version, a positive parent filter and a sort column of the list.
    /// </summary>
    public class AIKnowledgePageQueryDTOValidator: AbstractValidator<AIKnowledgePageQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgePageQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.VersionId).GreaterThan(0).WithMessage(AIKnowledgeMessages.VersionRequired);
            RuleFor(input => input.ParentId).GreaterThan(0).When(input => input.ParentId.HasValue).WithMessage(AIKnowledgeMessages.FilterIdInvalid);
            RuleFor(input => input.SortBy).Must(column => AIKnowledgeLimits.PageSortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgeDiffQueryDTO (the diff of a version): the shared paging rules, a positive version and a sort column of the diff.
    /// </summary>
    public class AIKnowledgeDiffQueryDTOValidator: AbstractValidator<AIKnowledgeDiffQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgeDiffQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.VersionId).GreaterThan(0).WithMessage(AIKnowledgeMessages.VersionRequired);
            RuleFor(input => input.SortBy).Must(column => AIKnowledgeLimits.DiffSortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgeGlossaryQueryDTO (the glossary): the shared paging rules, and either a positive version or a portal code; a portal code has lower-case letters, digits and hyphens.
    /// The glossary list has no sort column (it is by English term).
    /// </summary>
    public class AIKnowledgeGlossaryQueryDTOValidator: AbstractValidator<AIKnowledgeGlossaryQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgeGlossaryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.VersionId).GreaterThan(0).When(input => input.VersionId.HasValue).WithMessage(AIKnowledgeMessages.FilterIdInvalid);
            RuleFor(input => input.PortalCode).MaximumLength(AIKnowledgeLimits.PortalCodeMaxLength).WithMessage(AIKnowledgeMessages.PortalInvalid).Matches(AIKnowledgeLimits.PortalCodePattern).WithMessage(AIKnowledgeMessages.PortalInvalid).When(input => !string.IsNullOrWhiteSpace(input.PortalCode));
            RuleFor(input => input).Must(input => input.VersionId.HasValue || !string.IsNullOrWhiteSpace(input.PortalCode)).WithMessage(AIKnowledgeMessages.VersionOrPortalRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgeFreshnessQueryDTO (the out of date pages): the shared paging rules, a portal code of lower-case letters, digits and hyphens, a kind of 1 to 3 and a sort column of the list.
    /// </summary>
    public class AIKnowledgeFreshnessQueryDTOValidator: AbstractValidator<AIKnowledgeFreshnessQueryDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgeFreshnessQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PortalCode).MaximumLength(AIKnowledgeLimits.PortalCodeMaxLength).WithMessage(AIKnowledgeMessages.PortalInvalid).Matches(AIKnowledgeLimits.PortalCodePattern).WithMessage(AIKnowledgeMessages.PortalInvalid).When(input => !string.IsNullOrWhiteSpace(input.PortalCode));
            RuleFor(input => input.Kind).InclusiveBetween(AIKnowledgeFreshnessKind.Uncovered, AIKnowledgeFreshnessKind.Thin).When(input => input.Kind.HasValue).WithMessage(AIKnowledgeMessages.KindInvalid);
            RuleFor(input => input.SortBy).Must(column => AIKnowledgeLimits.FreshnessSortColumns.Contains(column, StringComparer.OrdinalIgnoreCase)).When(input => !string.IsNullOrEmpty(input.SortBy)).WithMessage(ValidationMessages.SortByInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgePageKeyDTO (a page of a version): a positive version and a page code within its column. The edits of a page include these rules.
    /// </summary>
    public class AIKnowledgePageKeyDTOValidator: AbstractValidator<AIKnowledgePageKeyDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgePageKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.VersionId).GreaterThan(0).WithMessage(AIKnowledgeMessages.VersionRequired);
            RuleFor(input => input.PageCode).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage(AIKnowledgeMessages.PageCodeRequired)
                .Must(code => code.Trim().Length <= AIKnowledgeLimits.CodeMaxLength).WithMessage(AIKnowledgeMessages.CodeTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgeDraftDTO (create a Draft): the portal code and the optional build label within its column.
    /// </summary>
    public class AIKnowledgeDraftDTOValidator: AbstractValidator<AIKnowledgeDraftDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgeDraftDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PortalCode).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage(AIKnowledgeMessages.PortalRequired)
                .MaximumLength(AIKnowledgeLimits.PortalCodeMaxLength).WithMessage(AIKnowledgeMessages.PortalInvalid)
                .Matches(AIKnowledgeLimits.PortalCodePattern).WithMessage(AIKnowledgeMessages.PortalInvalid);
            RuleFor(input => input.BuildLabel).Must(label => label!.Trim().Length <= AIKnowledgeLimits.BuildLabelMaxLength).When(input => !string.IsNullOrWhiteSpace(input.BuildLabel)).WithMessage(AIKnowledgeMessages.BuildLabelTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgeVersionIdDTO (publish or discard): a positive version.
    /// </summary>
    public class AIKnowledgeVersionIdDTOValidator: AbstractValidator<AIKnowledgeVersionIdDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgeVersionIdDTOValidator()
        {
            RuleFor(input => input.VersionId).GreaterThan(0).WithMessage(AIKnowledgeMessages.VersionRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgeTermDTO (save a glossary term): a positive version, both terms required and within their columns, and the optional meanings and synonyms within theirs.
    /// </summary>
    public class AIKnowledgeTermDTOValidator: AbstractValidator<AIKnowledgeTermDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgeTermDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.VersionId).GreaterThan(0).WithMessage(AIKnowledgeMessages.VersionRequired);
            RuleFor(input => input.TermEn).Must(term => !string.IsNullOrWhiteSpace(term)).WithMessage(AIKnowledgeMessages.TermEnRequired)
                .Must(term => term.Trim().Length <= AIKnowledgeLimits.TermMaxLength).WithMessage(AIKnowledgeMessages.TermTooLong);
            RuleFor(input => input.TermEs).Must(term => !string.IsNullOrWhiteSpace(term)).WithMessage(AIKnowledgeMessages.TermEsRequired)
                .Must(term => term.Trim().Length <= AIKnowledgeLimits.TermMaxLength).WithMessage(AIKnowledgeMessages.TermTooLong);
            RuleFor(input => input.MeaningEn).Must(meaning => meaning!.Trim().Length <= AIKnowledgeLimits.MeaningMaxLength).When(input => !string.IsNullOrWhiteSpace(input.MeaningEn)).WithMessage(AIKnowledgeMessages.MeaningTooLong);
            RuleFor(input => input.MeaningEs).Must(meaning => meaning!.Trim().Length <= AIKnowledgeLimits.MeaningMaxLength).When(input => !string.IsNullOrWhiteSpace(input.MeaningEs)).WithMessage(AIKnowledgeMessages.MeaningTooLong);
            RuleFor(input => input.Synonyms).Must(synonyms => synonyms!.Trim().Length <= AIKnowledgeLimits.SynonymsMaxLength).When(input => !string.IsNullOrWhiteSpace(input.Synonyms)).WithMessage(AIKnowledgeMessages.SynonymsTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgePageUpdateDTO (edit a page of a Draft): the page key, a Spanish title within its column and purpose texts within theirs. A purpose goes into one pack line, so
    /// none of the texts may hold a line break or another control character.
    /// </summary>
    public class AIKnowledgePageUpdateDTOValidator: AbstractValidator<AIKnowledgePageUpdateDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgePageUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIKnowledgePageKeyDTOValidator());
            RuleFor(input => input.TitleEs).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(AIKnowledgeMessages.TitleEsRequired)
                .Must(title => title.Trim().Length <= AIKnowledgeLimits.TitleMaxLength).WithMessage(AIKnowledgeMessages.TitleEsTooLong)
                .Must(title => !title.Any(char.IsControl)).WithMessage(AIKnowledgeMessages.TextInvalidCharacters);
            RuleFor(input => input.PurposeEn).Must(purpose => purpose!.Trim().Length <= AIKnowledgeLimits.PurposeMaxLength).When(input => !string.IsNullOrWhiteSpace(input.PurposeEn)).WithMessage(AIKnowledgeMessages.PurposeTooLong)
                .Must(purpose => !purpose!.Any(char.IsControl)).When(input => !string.IsNullOrWhiteSpace(input.PurposeEn)).WithMessage(AIKnowledgeMessages.TextInvalidCharacters);
            RuleFor(input => input.PurposeEs).Must(purpose => purpose!.Trim().Length <= AIKnowledgeLimits.PurposeMaxLength).When(input => !string.IsNullOrWhiteSpace(input.PurposeEs)).WithMessage(AIKnowledgeMessages.PurposeTooLong)
                .Must(purpose => !purpose!.Any(char.IsControl)).When(input => !string.IsNullOrWhiteSpace(input.PurposeEs)).WithMessage(AIKnowledgeMessages.TextInvalidCharacters);
        }
    }

    /// <summary>
    /// FluentValidation validator for AIKnowledgeFieldSensitivityDTO (change a field sensitivity): the page key, a field code within its column and a sensitivity of 0 to 3.
    /// </summary>
    public class AIKnowledgeFieldSensitivityDTOValidator: AbstractValidator<AIKnowledgeFieldSensitivityDTO>
    {
        /// <summary>
        /// Initializes the rule set.
        /// </summary>
        public AIKnowledgeFieldSensitivityDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new AIKnowledgePageKeyDTOValidator());
            RuleFor(input => input.FieldCode).Must(code => !string.IsNullOrWhiteSpace(code)).WithMessage(AIKnowledgeMessages.FieldCodeRequired)
                .Must(code => code.Trim().Length <= AIKnowledgeLimits.CodeMaxLength).WithMessage(AIKnowledgeMessages.CodeTooLong);
            RuleFor(input => input.Sensitivity).InclusiveBetween(0, AIKnowledgeLimits.SensitivityMax).WithMessage(AIKnowledgeMessages.SensitivityInvalid);
        }
    }
}
