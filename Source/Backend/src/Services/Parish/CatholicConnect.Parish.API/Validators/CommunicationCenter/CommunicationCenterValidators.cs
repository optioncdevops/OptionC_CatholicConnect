namespace CatholicConnect.Parish.API.Validators.CommunicationCenter
{
    /// <summary>
    /// FluentValidation validator for CommunicationIdDTO: a positive identifier.
    /// </summary>
    public class CommunicationIdDTOValidator: AbstractValidator<CommunicationIdDTO>
    {
        /// <summary>
        /// Declares the rule of the identifier body.
        /// </summary>
        public CommunicationIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.CommunicationIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsCategorySubscriptionDTO: a positive news category.
    /// </summary>
    public class NewsCategorySubscriptionDTOValidator: AbstractValidator<NewsCategorySubscriptionDTO>
    {
        /// <summary>
        /// Declares the rule of one category switch row.
        /// </summary>
        public NewsCategorySubscriptionDTOValidator()
        {
            RuleFor(input => input.CategoryId).GreaterThan(0).WithMessage(ParishMessages.CommunicationNewsCategoryInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CommunicationPreferenceDTO: quiet hours as HH:mm, both or neither, and valid category rows.
    /// </summary>
    public class CommunicationPreferenceDTOValidator: AbstractValidator<CommunicationPreferenceDTO>
    {
        /// <summary>
        /// Declares the rules of the alert preferences.
        /// </summary>
        public CommunicationPreferenceDTOValidator()
        {
            RuleFor(input => input.QuietFrom).Matches(CommunicationCenterLimits.QuietTimePattern).WithMessage(ParishMessages.CommunicationQuietHoursInvalid).When(input => !string.IsNullOrEmpty(input.QuietFrom));
            RuleFor(input => input.QuietUntil).Matches(CommunicationCenterLimits.QuietTimePattern).WithMessage(ParishMessages.CommunicationQuietHoursInvalid).When(input => !string.IsNullOrEmpty(input.QuietUntil));
            RuleFor(input => input).Must(input => string.IsNullOrEmpty(input.QuietFrom) == string.IsNullOrEmpty(input.QuietUntil)).WithName(nameof(CommunicationPreferenceDTO.QuietUntil)).WithMessage(ParishMessages.CommunicationQuietHoursIncomplete);
            RuleFor(input => input.Categories).NotNull().WithMessage(ParishMessages.CommunicationNewsCategoryInvalid);
            RuleForEach(input => input.Categories).SetValidator(new NewsCategorySubscriptionDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for PrayerRequestDTO: lengths, who may see it and a valid-until date of today or later (server clock, UTC).
    /// </summary>
    public class PrayerRequestDTOValidator: AbstractValidator<PrayerRequestDTO>
    {
        /// <summary>
        /// Declares the rules of a prayer request.
        /// </summary>
        public PrayerRequestDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PrayFor).MaximumLength(CommunicationCenterLimits.PrayForMaxLength).WithMessage(ParishMessages.CommunicationPrayForTooLong);
            RuleFor(input => input.Category).NotEmpty().WithMessage(ParishMessages.CommunicationPrayerCategoryRequired).MaximumLength(CommunicationCenterLimits.CategoryMaxLength).WithMessage(ParishMessages.CommunicationPrayerCategoryTooLong);
            RuleFor(input => input.Intention).NotEmpty().WithMessage(ParishMessages.CommunicationIntentionRequired).MaximumLength(CommunicationCenterLimits.IntentionMaxLength).WithMessage(ParishMessages.CommunicationIntentionTooLong);
            RuleFor(input => input.Visibility).InclusiveBetween(CommunicationCenterLimits.VisibilityMin, CommunicationCenterLimits.VisibilityMax).WithMessage(ParishMessages.CommunicationVisibilityInvalid);
            RuleFor(input => input.ValidUntil).Must(value => value.Date >= DateTime.UtcNow.Date).WithMessage(ParishMessages.CommunicationValidUntilPast);
        }
    }

    /// <summary>
    /// FluentValidation validator for ConversationStartDTO: subject and first message.
    /// </summary>
    public class ConversationStartDTOValidator: AbstractValidator<ConversationStartDTO>
    {
        /// <summary>
        /// Declares the rules of a new conversation.
        /// </summary>
        public ConversationStartDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Subject).NotEmpty().WithMessage(ParishMessages.CommunicationSubjectRequired).MaximumLength(CommunicationCenterLimits.SubjectMaxLength).WithMessage(ParishMessages.CommunicationSubjectTooLong);
            RuleFor(input => input.Body).NotEmpty().WithMessage(ParishMessages.CommunicationMessageRequired).MaximumLength(CommunicationCenterLimits.BodyMaxLength).WithMessage(ParishMessages.CommunicationMessageTooLong);
            RuleFor(input => input.RecipientUserId).GreaterThan(0).When(input => input.RecipientUserId.HasValue).WithMessage(ParishMessages.CommunicationRecipientInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ConversationReplyDTO: the conversation and the message.
    /// </summary>
    public class ConversationReplyDTOValidator: AbstractValidator<ConversationReplyDTO>
    {
        /// <summary>
        /// Declares the rules of a reply.
        /// </summary>
        public ConversationReplyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.CommunicationIdInvalid);
            RuleFor(input => input.Body).NotEmpty().WithMessage(ParishMessages.CommunicationMessageRequired).MaximumLength(CommunicationCenterLimits.BodyMaxLength).WithMessage(ParishMessages.CommunicationMessageTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for ConversationAttachmentDTO: a positive message and a file of at most 10 MB whose name fits its column (the type is checked
    /// from the file's content by the service).
    /// </summary>
    public class ConversationAttachmentDTOValidator: AbstractValidator<ConversationAttachmentDTO>
    {
        /// <summary>
        /// Declares the rules of the upload.
        /// </summary>
        public ConversationAttachmentDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.MessageId).GreaterThan(0).WithMessage(ParishMessages.CommunicationIdInvalid);
            RuleFor(input => input.File).NotNull().WithMessage(ParishMessages.ConversationAttachmentRequired)
                .Must(file => file is { Length: > 0 }).WithMessage(ParishMessages.ConversationAttachmentRequired)
                .Must(file => file is not null && file.Length <= CommunicationCenterLimits.AttachmentMaxBytes).WithMessage(ParishMessages.ConversationAttachmentTooLarge)
                .Must(file => file is not null && Path.GetFileName(file.FileName).Length <= CommunicationCenterLimits.OriginalFileNameMaxLength).WithMessage(ParishMessages.ConversationAttachmentNameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for CommunicationQueryDTO: the shared paging rules.
    /// </summary>
    public class CommunicationQueryDTOValidator: AbstractValidator<CommunicationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of a Communication Center list query.
        /// </summary>
        public CommunicationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for ConversationMessageQueryDTO: the shared paging rules and a positive conversation.
    /// </summary>
    public class ConversationMessageQueryDTOValidator: AbstractValidator<ConversationMessageQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the message list query.
        /// </summary>
        public ConversationMessageQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.CommunicationIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PastorPostQueryDTO: the shared paging rules and a letter or bulletin kind.
    /// </summary>
    public class PastorPostQueryDTOValidator: AbstractValidator<PastorPostQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the pastor post list query.
        /// </summary>
        public PastorPostQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.PostType).InclusiveBetween(CommunicationCenterLimits.PostTypeLetter, CommunicationCenterLimits.PostTypeBulletin).WithMessage(ParishMessages.PastorPostTypeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for PastorPostDTO: the kind, the title, the optional summary and the text.
    /// </summary>
    public class PastorPostDTOValidator: AbstractValidator<PastorPostDTO>
    {
        /// <summary>
        /// Declares the rules of a new pastor post.
        /// </summary>
        public PastorPostDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PostType).InclusiveBetween(CommunicationCenterLimits.PostTypeLetter, CommunicationCenterLimits.PostTypeBulletin).WithMessage(ParishMessages.PastorPostTypeInvalid);
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.PastorPostTitleRequired).MaximumLength(CommunicationCenterLimits.PostTitleMaxLength).WithMessage(ParishMessages.PastorPostTitleTooLong);
            RuleFor(input => input.Summary).MaximumLength(CommunicationCenterLimits.PostSummaryMaxLength).WithMessage(ParishMessages.PastorPostSummaryTooLong);
            RuleFor(input => input.Body).NotEmpty().WithMessage(ParishMessages.PastorPostBodyRequired).MaximumLength(CommunicationCenterLimits.PostBodyMaxLength).WithMessage(ParishMessages.PastorPostBodyTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for NewsletterSubscriptionDTO: a positive publication.
    /// </summary>
    public class NewsletterSubscriptionDTOValidator: AbstractValidator<NewsletterSubscriptionDTO>
    {
        /// <summary>
        /// Declares the rule of a subscription switch.
        /// </summary>
        public NewsletterSubscriptionDTOValidator()
        {
            RuleFor(input => input.PublicationId).GreaterThan(0).WithMessage(ParishMessages.CommunicationPublicationInvalid);
        }
    }
}
