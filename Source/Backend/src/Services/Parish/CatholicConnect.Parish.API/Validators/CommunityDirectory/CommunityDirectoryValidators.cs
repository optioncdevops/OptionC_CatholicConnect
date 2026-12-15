namespace CatholicConnect.Parish.API.Validators.CommunityDirectory
{
    /// <summary>
    /// FluentValidation validator for CommunityDirectoryQueryDTO (staff list and search): the shared paging, search and sort rules (the parish is the token's).
    /// The sort column is whitelisted by the procedure (any other value sorts by name).
    /// </summary>
    public class CommunityDirectoryQueryDTOValidator: AbstractValidator<CommunityDirectoryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the family and staff list queries.
        /// </summary>
        public CommunityDirectoryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for CommunityDirectoryMinistryQueryDTO: the shared paging, search and sort rules plus a ministry kind of 1 association,
    /// 2 council or 4 community.
    /// </summary>
    public class CommunityDirectoryMinistryQueryDTOValidator: AbstractValidator<CommunityDirectoryMinistryQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the ministry list query.
        /// </summary>
        public CommunityDirectoryMinistryQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Kind).IsInEnum().WithMessage(ParishMessages.CommunityDirectoryKindInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CommunityDirectoryFamilyQueryDTO: the shared paging, search and sort rules plus an optional letter A to Z.
    /// </summary>
    public class CommunityDirectoryFamilyQueryDTOValidator: AbstractValidator<CommunityDirectoryFamilyQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the families query.
        /// </summary>
        public CommunityDirectoryFamilyQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.Letter).Matches(CommunityDirectoryLimits.LetterPattern).When(input => !string.IsNullOrEmpty(input.Letter)).WithMessage(ParishMessages.CommunityDirectoryLetterInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for CommunityDirectoryListingDTO: the seven switches are plain true or false values, so only a body is required; the family is
    /// the signed-in user's and is checked by the procedure.
    /// </summary>
    public class CommunityDirectoryListingDTOValidator: AbstractValidator<CommunityDirectoryListingDTO>
    {
        /// <summary>
        /// Declares the rules of the household listing.
        /// </summary>
        public CommunityDirectoryListingDTOValidator()
        {
            RuleFor(input => input).NotNull();
        }
    }

    /// <summary>
    /// FluentValidation validator for DirectoryContactDTO (the add of a "Who to contact for..." topic, script 868): the topic and contact name required, the
    /// lengths of the columns, a valid e-mail when given, a positive message person when given, a display order of 0 to 999. The uniqueness of the topic, the
    /// limit of 50 topics and whether the message person may be chosen are checked by the procedure.
    /// </summary>
    public class DirectoryContactDTOValidator: AbstractValidator<DirectoryContactDTO>
    {
        /// <summary>
        /// Declares the rules of a topic.
        /// </summary>
        public DirectoryContactDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Topic).NotEmpty().WithMessage(ParishMessages.DirectoryContactTopicRequired).MaximumLength(CommunityDirectoryLimits.ContactTopicMaxLength).WithMessage(ParishMessages.DirectoryContactTopicTooLong);
            RuleFor(input => input.ContactName).NotEmpty().WithMessage(ParishMessages.DirectoryContactNameRequired).MaximumLength(CommunityDirectoryLimits.ContactNameMaxLength).WithMessage(ParishMessages.DirectoryContactNameTooLong);
            RuleFor(input => input.Phone).MaximumLength(CommunityDirectoryLimits.ContactPhoneMaxLength).WithMessage(ParishMessages.DirectoryContactPhoneTooLong);
            RuleFor(input => input.Email).MaximumLength(CommunityDirectoryLimits.ContactEmailMaxLength).WithMessage(ParishMessages.DirectoryContactEmailTooLong).EmailAddress().WithMessage(ParishMessages.EmailInvalid).When(input => !string.IsNullOrWhiteSpace(input.Email));
            RuleFor(input => input.MessageUserId).GreaterThan(0).WithMessage(ParishMessages.DirectoryContactMessageUserInvalid).When(input => input.MessageUserId is not null);
            RuleFor(input => input.SortOrder).InclusiveBetween(0, CommunityDirectoryLimits.ContactSortOrderMax).WithMessage(ParishMessages.DirectoryContactSortOrderInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MinistryInterestDTO ("I'm Interested", script 880): a ministry (1) or group (4), a positive ministry id and a note of at
    /// most 1000 characters.
    /// </summary>
    public class MinistryInterestDTOValidator: AbstractValidator<MinistryInterestDTO>
    {
        /// <summary>
        /// Declares the rules of an "I'm Interested".
        /// </summary>
        public MinistryInterestDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Kind).Must(kind => kind is MinistryKind.Association or MinistryKind.Community).WithMessage(ParishMessages.MinistryInterestKindInvalid);
            RuleFor(input => input.MinistryId).GreaterThan(0).WithMessage(ParishMessages.MinistryInterestMinistryInvalid);
            RuleFor(input => input.Note).MaximumLength(CommunityDirectoryLimits.InterestNoteMaxLength).WithMessage(ParishMessages.MinistryInterestNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for DirectoryContactUpdateDTO: a positive id and the rules of an add.
    /// </summary>
    public class DirectoryContactUpdateDTOValidator: AbstractValidator<DirectoryContactUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of an edited topic.
        /// </summary>
        public DirectoryContactUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.DirectoryContactInvalid);
            Include(new DirectoryContactDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for DirectoryContactKeyDTO (get one topic, delete): a positive id.
    /// </summary>
    public class DirectoryContactKeyDTOValidator: AbstractValidator<DirectoryContactKeyDTO>
    {
        /// <summary>
        /// Declares the rule of the key.
        /// </summary>
        public DirectoryContactKeyDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.DirectoryContactInvalid);
        }
    }
}
