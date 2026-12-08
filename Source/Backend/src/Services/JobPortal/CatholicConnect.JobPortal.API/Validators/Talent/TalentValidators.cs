namespace CatholicConnect.JobPortal.API.Validators.Talent
{
    /// <summary>
    /// FluentValidation validator for TalentQueryDTO (Talent Search, PHASE.md D7-4, D7-17): a place kind (1 to 3) and a place id above 0 together or neither; at
    /// most InvitationLimits.SearchSkillsMax skills, SearchEmploymentTypesMax employment types and SearchWorkplaceTypesMax workplace types, each list without a
    /// repeated id and with ids above 0; keywords up to InvitationLimits.SearchMaxLength characters after trimming; the page number of the shared paging rules, a
    /// page size of 1 to InvitationLimits.PageSizeMax; its own sort "1" to "3". Whether the poster may choose the place and whether the ids exist is decided by
    /// the procedure (422).
    /// </summary>
    public class TalentQueryDTOValidator: AbstractValidator<TalentQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Talent Search query.
        /// </summary>
        public TalentQueryDTOValidator()
        {
            RuleFor(query => query).Must(query => query.PlaceKind.HasValue == query.PlaceId.HasValue && (!query.PlaceKind.HasValue || (query.PlaceKind.Value is >= InvitationLimits.PlaceKindMin and <= InvitationLimits.PlaceKindMax && query.PlaceId > 0))).WithName(nameof(TalentQueryDTO.PlaceKind)).WithMessage(JobPortalMessages.TalentPlaceInvalid);
            RuleFor(query => query.SkillIds).Must(ids => ids is null || (ids.Count <= InvitationLimits.SearchSkillsMax && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count)).WithMessage(JobPortalMessages.TalentSkillsInvalid);
            RuleFor(query => query.EmploymentTypeIds).Must(ids => ids is null || (ids.Count <= InvitationLimits.SearchEmploymentTypesMax && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count)).WithMessage(JobPortalMessages.TalentEmploymentTypesInvalid);
            RuleFor(query => query.WorkplaceTypeIds).Must(ids => ids is null || (ids.Count <= InvitationLimits.SearchWorkplaceTypesMax && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count)).WithMessage(JobPortalMessages.TalentWorkplaceTypesInvalid);
            RuleFor(query => query.Search).Must(search => search is null || ConversionHelper.TrimSqlWhitespace(search)!.Length <= InvitationLimits.SearchMaxLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(Paging.DefaultPageNumber).WithMessage(ValidationMessages.PageNumberInvalid).LessThanOrEqualTo(Paging.MaxPageNumber).WithMessage(ValidationMessages.PageNumberTooLarge);
            RuleFor(query => query.PageSize).InclusiveBetween(Paging.MinPageSize, InvitationLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
            RuleFor(query => query.SortBy).Must(sortBy => InvitationLimits.SortValues.Contains(sortBy)).WithMessage(JobPortalMessages.TalentSortInvalid).When(query => !string.IsNullOrEmpty(query.SortBy));
        }
    }

    /// <summary>
    /// FluentValidation validator for TalentInviteJobQueryDTO (the invite form, PHASE.md D7-17): a person id above 0, a title search up to
    /// InvitationLimits.SearchMaxLength characters after trimming, the page number of the shared paging rules and a page size of 1 to InvitationLimits.PageSizeMax.
    /// The jobs are always title A to Z, so no sort is read.
    /// </summary>
    public class TalentInviteJobQueryDTOValidator: AbstractValidator<TalentInviteJobQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the invite form query.
        /// </summary>
        public TalentInviteJobQueryDTOValidator()
        {
            RuleFor(query => query.SeekerId).GreaterThan(0).WithMessage(JobPortalMessages.TalentPersonRequired);
            RuleFor(query => query.Search).Must(search => search is null || ConversionHelper.TrimSqlWhitespace(search)!.Length <= InvitationLimits.SearchMaxLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(Paging.DefaultPageNumber).WithMessage(ValidationMessages.PageNumberInvalid).LessThanOrEqualTo(Paging.MaxPageNumber).WithMessage(ValidationMessages.PageNumberTooLarge);
            RuleFor(query => query.PageSize).InclusiveBetween(Paging.MinPageSize, InvitationLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for InvitationDTO (Invite To Apply, PHASE.md D7-6, D7-17): a person id and a job id above 0, and a note of at most
    /// InvitationLimits.MessageMaxLength characters after trimming without a control character other than tab, LF and CR (none is allowed) and without a format
    /// character (Unicode category Cf) other than the zero width joiner (InvitationLimits.MessageAllowedFormatCharacter). The procedure checks the note again
    /// with the reach, the job and the limits.
    /// </summary>
    public class InvitationDTOValidator: AbstractValidator<InvitationDTO>
    {
        /// <summary>
        /// Declares the rules of the invitation.
        /// </summary>
        public InvitationDTOValidator()
        {
            RuleFor(input => input.SeekerId).GreaterThan(0).WithMessage(JobPortalMessages.TalentPersonRequired);
            RuleFor(input => input.JobId).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired);
            RuleFor(input => input.Message).Must(message => message is null || (ConversionHelper.TrimSqlWhitespace(message)!.Length <= InvitationLimits.MessageMaxLength && message.All(character => (!char.IsControl(character) || character is '\t' or '\n' or '\r') && (char.GetUnicodeCategory(character) != UnicodeCategory.Format || character == InvitationLimits.MessageAllowedFormatCharacter)))).WithMessage(JobPortalMessages.InvitationMessageInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for TalentSentInvitationQueryDTO (Sent Invitations, PHASE.md D7-12, D7-17): a job id above 0 or none, a shown status of 1 to 5 or
    /// none, a name search up to InvitationLimits.SearchMaxLength characters after trimming, the page number of the shared paging rules, a page size of 1 to
    /// InvitationLimits.PageSizeMax and a sort "1" to "3".
    /// </summary>
    public class TalentSentInvitationQueryDTOValidator: AbstractValidator<TalentSentInvitationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the Sent Invitations query.
        /// </summary>
        public TalentSentInvitationQueryDTOValidator()
        {
            RuleFor(query => query.JobId).GreaterThan(0).WithMessage(JobPortalMessages.JobIdRequired).When(query => query.JobId.HasValue);
            RuleFor(query => query.Status).InclusiveBetween(InvitationLimits.ShownStatusMin, InvitationLimits.ShownStatusMax).WithMessage(JobPortalMessages.InvitationStatusInvalid).When(query => query.Status.HasValue);
            RuleFor(query => query.Search).Must(search => search is null || ConversionHelper.TrimSqlWhitespace(search)!.Length <= InvitationLimits.SearchMaxLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.PageNumber).GreaterThanOrEqualTo(Paging.DefaultPageNumber).WithMessage(ValidationMessages.PageNumberInvalid).LessThanOrEqualTo(Paging.MaxPageNumber).WithMessage(ValidationMessages.PageNumberTooLarge);
            RuleFor(query => query.PageSize).InclusiveBetween(Paging.MinPageSize, InvitationLimits.PageSizeMax).WithMessage(JobPortalMessages.SeekerPageSizeInvalid);
            RuleFor(query => query.SortBy).Must(sortBy => InvitationLimits.SortValues.Contains(sortBy)).WithMessage(JobPortalMessages.TalentSortInvalid).When(query => !string.IsNullOrEmpty(query.SortBy));
        }
    }
}
