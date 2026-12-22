namespace CatholicConnect.Diocese.API.Validators.Activity
{
    /// <summary>
    /// FluentValidation rules shared by the add and update of an activity (the legacy activity form): the title required with the length of the Diocese.Activity column,
    /// the start (date and time) given, the status one of the six, the texts and the sponsor within their columns, the three participant counts and the expenses in range
    /// (the expenses is a number), and the organizers: at least one, no more than the limit, every id positive and none twice. Whether an organizer is allowed, a duplicate
    /// title and the start against the owner's establishment date are business rules of the procedure.
    /// </summary>
    public class ActivityBaseDTOValidator: AbstractValidator<ActivityBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the activity form.
        /// </summary>
        public ActivityBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(DioceseMessages.ActivityTitleRequired).MaximumLength(ActivityLimits.TitleMaxLength).WithMessage(DioceseMessages.ActivityTitleTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.StartsAt).Must(start => start != default).WithMessage(DioceseMessages.ActivityStartRequired);
            RuleFor(input => input.Status).InclusiveBetween(ActivityLimits.StatusMin, ActivityLimits.StatusMax).WithMessage(DioceseMessages.ActivityStatusInvalid);
            RuleFor(input => input.Objective).MaximumLength(ActivityLimits.TextMaxLength).WithMessage(DioceseMessages.ActivityObjectiveTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.ResultsAchieved).MaximumLength(ActivityLimits.TextMaxLength).WithMessage(DioceseMessages.ActivityResultsTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.SponsoredBy).MaximumLength(ActivityLimits.SponsoredByMaxLength).WithMessage(DioceseMessages.ActivitySponsorTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
            RuleFor(input => input.ParticipantsMen).InclusiveBetween(0, ActivityLimits.ParticipantsMax).WithMessage(DioceseMessages.ActivityParticipantsInvalid);
            RuleFor(input => input.ParticipantsWomen).InclusiveBetween(0, ActivityLimits.ParticipantsMax).WithMessage(DioceseMessages.ActivityParticipantsInvalid);
            RuleFor(input => input.ParticipantsChildren).InclusiveBetween(0, ActivityLimits.ParticipantsMax).WithMessage(DioceseMessages.ActivityParticipantsInvalid);
            RuleFor(input => input.Expenses).InclusiveBetween(0m, ActivityLimits.ExpensesMax).WithMessage(DioceseMessages.ActivityExpensesInvalid);
            RuleFor(input => input.OrganizerIds).NotNull().WithMessage(DioceseMessages.ActivityOrganizersRequired).Must(ids => ids.Count > 0).WithMessage(DioceseMessages.ActivityOrganizersRequired)
                .Must(ids => ids.Count <= ActivityLimits.MaxOrganizers).WithMessage(DioceseMessages.ActivityOrganizersTooMany)
                .Must(ids => ids.All(id => id > 0) && ids.Distinct().Count() == ids.Count).WithMessage(DioceseMessages.ActivityOrganizerIdInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for ActivityDTO (add): the shared rules plus the owner.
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
            RuleFor(input => input.OwnerId).GreaterThan(0).WithMessage(DioceseMessages.ActivityOwnerRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ActivityUpdateDTO (update): the shared rules plus the identifier.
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
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.ActivityIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ActivityQueryDTO: the owner plus the shared paging, search and sort rules (PagedQueryDTOValidator).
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
            RuleFor(query => query.OwnerId).GreaterThan(0).WithMessage(DioceseMessages.ActivityOwnerRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for ActivityPersonQueryDTO: the owner, a search prefix within the limit and a row count between 1 and the maximum.
    /// </summary>
    public class ActivityPersonQueryDTOValidator: AbstractValidator<ActivityPersonQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the form-lists query.
        /// </summary>
        public ActivityPersonQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(query => query.OwnerId).GreaterThan(0).WithMessage(DioceseMessages.ActivityOwnerRequired);
            RuleFor(query => query.Search).MaximumLength(Constant.Paging.MaxSearchLength).WithMessage(ValidationMessages.SearchTooLong);
            RuleFor(query => query.PageSize).InclusiveBetween(1, ActivityLimits.MaxPersonRows).WithMessage(DioceseMessages.ActivityPersonRowsInvalid);
        }
    }
}
