namespace CatholicConnect.Parish.API.Validators.Activity
{
    /// <summary>
    /// FluentValidation validator for ActivityBaseDTO: the rules an add and an update share (the title required and within its column, the start required, the
    /// status 1 to 6 when given, the texts within their columns, the participants 0 to 9999, the expenses 0 to the column's maximum, one to fifty organisers with
    /// positive ids). The legacy "letters only" key filter of the title is not copied. Whether the organisers belong to the parent, the start is not before its
    /// establishment date and the title is free on the day are rules of the procedure.
    /// </summary>
    public class ActivityBaseDTOValidator: AbstractValidator<ActivityBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public ActivityBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(ParishMessages.ActivityTitleRequired).MaximumLength(ActivityLimits.TitleMaxLength).WithMessage(ParishMessages.ActivityTitleTooLong);
            RuleFor(input => input.StartsAt).NotNull().WithMessage(ParishMessages.ActivityStartRequired);
            RuleFor(input => input.Status).InclusiveBetween(ActivityStatus.Planned, ActivityStatus.Cancelled).WithMessage(ParishMessages.RequestStatusInvalid).When(input => input.Status is not null);
            RuleFor(input => input.Scope).MaximumLength(ActivityLimits.TextMaxLength).WithMessage(ParishMessages.ActivityScopeTooLong);
            RuleFor(input => input.SponsoredBy).MaximumLength(ActivityLimits.SponsorMaxLength).WithMessage(ParishMessages.ActivitySponsorTooLong);
            RuleFor(input => input.ParticipantsMen).InclusiveBetween((short)0, ActivityLimits.ParticipantsMax).WithMessage(ParishMessages.ActivityParticipantsInvalid).When(input => input.ParticipantsMen is not null);
            RuleFor(input => input.ParticipantsWomen).InclusiveBetween((short)0, ActivityLimits.ParticipantsMax).WithMessage(ParishMessages.ActivityParticipantsInvalid).When(input => input.ParticipantsWomen is not null);
            RuleFor(input => input.ParticipantsChildren).InclusiveBetween((short)0, ActivityLimits.ParticipantsMax).WithMessage(ParishMessages.ActivityParticipantsInvalid).When(input => input.ParticipantsChildren is not null);
            RuleFor(input => input.Expenses).InclusiveBetween(0m, ActivityLimits.ExpensesMax).WithMessage(ParishMessages.ActivityExpensesInvalid).PrecisionScale(16, 2, true).WithMessage(ParishMessages.ActivityExpensesInvalid).When(input => input.Expenses is not null);
            RuleFor(input => input.Results).MaximumLength(ActivityLimits.TextMaxLength).WithMessage(ParishMessages.ActivityResultsTooLong);
            RuleFor(input => input.OrganizerIds).NotEmpty().WithMessage(ParishMessages.ActivityOrganizerRequired)
                .Must(ids => ids.Count <= ActivityLimits.OrganizersMax).WithMessage(ParishMessages.ActivityOrganizersTooMany)
                .Must(ids => ids.TrueForAll(id => id > 0)).WithMessage(ParishMessages.ActivityOrganizerInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ActivityDTO (add): the shared rules and the parent (a positive id when given; the church has none).
    /// </summary>
    public class ActivityDTOValidator: AbstractValidator<ActivityDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public ActivityDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ActivityBaseDTOValidator());
            RuleFor(input => input.ParentId).GreaterThan(0).WithMessage(ParishMessages.ActivityParentInvalid).When(input => input.ParentId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for ActivityUpdateDTO (update): the shared rules and the identifier.
    /// </summary>
    public class ActivityUpdateDTOValidator: AbstractValidator<ActivityUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public ActivityUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new ActivityBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.ActivityInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ActivityQueryDTO: the shared paging, search and sort rules and the parent (a positive id when given).
    /// </summary>
    public class ActivityQueryDTOValidator: AbstractValidator<ActivityQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the list query.
        /// </summary>
        public ActivityQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
            RuleFor(input => input.ParentId).GreaterThan(0).WithMessage(ParishMessages.ActivityParentInvalid).When(input => input.ParentId is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for ActivityCalendarQueryDTO: both days required, the last not before the first, at most ActivityLimits.CalendarMaxDays days.
    /// </summary>
    public class ActivityCalendarQueryDTOValidator: AbstractValidator<ActivityCalendarQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the calendar query.
        /// </summary>
        public ActivityCalendarQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FromDate).NotNull().WithMessage(ParishMessages.ActivityCalendarRangeInvalid);
            RuleFor(input => input.ToDate).NotNull().WithMessage(ParishMessages.ActivityCalendarRangeInvalid)
                .Must((input, to) => input.FromDate is null || (to >= input.FromDate && (to.Value - input.FromDate.Value).TotalDays < ActivityLimits.CalendarMaxDays))
                .WithMessage(ParishMessages.ActivityCalendarRangeInvalid);
        }
    }
}
