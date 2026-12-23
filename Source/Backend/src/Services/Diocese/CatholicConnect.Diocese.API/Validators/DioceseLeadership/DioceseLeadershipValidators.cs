namespace CatholicConnect.Diocese.API.Validators.DioceseLeadership
{
    /// <summary>
    /// FluentValidation rules shared by the add and the update of a leadership history row: the name (letters, spaces, periods, apostrophes and hyphens, up to the column length),
    /// the dates when given (not in the future, not before 1 January 1500, the end not before the start) and the plain-text notes.
    /// Whether a date is required, and whether it fits the other holders of the office, is decided by the add rules and by the procedure.
    /// </summary>
    public class DioceseLeadershipBaseDTOValidator: AbstractValidator<DioceseLeadershipBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules of the leadership history form.
        /// </summary>
        public DioceseLeadershipBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.PersonName).NotEmpty().WithMessage(DioceseMessages.LeadershipNameRequired).MaximumLength(DioceseLeadershipLimits.NameMaxLength).WithMessage(DioceseMessages.LeadershipNameTooLong).MustBeNameText(DioceseMessages.NameTextInvalid);
            RuleFor(input => input.StartDate).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.LeadershipJoinedOnInFuture).Must(date => date is null || date.Value.Year >= DateLimits.EarliestYear).WithMessage(DioceseMessages.LeadershipJoinedOnTooEarly);
            RuleFor(input => input.EndDate).Must(date => date is null || date.Value.Date <= DateTime.UtcNow.AddHours(DateLimits.LatestUtcOffsetHours).Date).WithMessage(DioceseMessages.LeadershipEndedOnInFuture).Must(date => date is null || date.Value.Year >= DateLimits.EarliestYear).WithMessage(DioceseMessages.LeadershipEndedOnTooEarly);
            RuleFor(input => input.EndDate).GreaterThanOrEqualTo(input => input.StartDate).WithMessage(DioceseMessages.LeadershipEndedOnBeforeJoinedOn).When(input => input.StartDate.HasValue && input.EndDate.HasValue);
            RuleFor(input => input.Notes).MaximumLength(DioceseLeadershipLimits.NotesMaxLength).WithMessage(DioceseMessages.LeadershipNotesTooLong).MustNotContainHtml(DioceseMessages.HtmlTagNotAllowed);
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseLeadershipDTO (add a past holder): the shared rules, the office (one of the four) and both dates required.
    /// </summary>
    public class DioceseLeadershipDTOValidator: AbstractValidator<DioceseLeadershipDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public DioceseLeadershipDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DioceseLeadershipBaseDTOValidator());
            RuleFor(input => input.RoleKind).InclusiveBetween((int)DioceseLeadershipRole.Bishop, (int)DioceseLeadershipRole.Administrator).WithMessage(DioceseMessages.LeadershipRoleInvalid);
            RuleFor(input => input.StartDate).NotNull().WithMessage(DioceseMessages.LeadershipJoinedOnRequired);
            RuleFor(input => input.EndDate).NotNull().WithMessage(DioceseMessages.LeadershipEndedOnRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseLeadershipUpdateDTO (update a row): the shared rules plus the identifier. The dates stay optional here (a current holder has no end date,
    /// and a past row without both dates is refused by the procedure).
    /// </summary>
    public class DioceseLeadershipUpdateDTOValidator: AbstractValidator<DioceseLeadershipUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public DioceseLeadershipUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new DioceseLeadershipBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(DioceseMessages.LeadershipIdRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for DioceseLeadershipKeyDTO (delete a row): the identifier is given.
    /// </summary>
    public class DioceseLeadershipKeyDTOValidator: AbstractValidator<DioceseLeadershipKeyDTO>
    {
        /// <summary>
        /// Declares the rules of the key.
        /// </summary>
        public DioceseLeadershipKeyDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(key => key.Id).GreaterThan(0).WithMessage(DioceseMessages.LeadershipIdRequired);
        }
    }
}
