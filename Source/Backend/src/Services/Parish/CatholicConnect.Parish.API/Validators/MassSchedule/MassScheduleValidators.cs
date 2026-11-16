namespace CatholicConnect.Parish.API.Validators.MassSchedule
{
    /// <summary>
    /// FluentValidation validator for MassScheduleTimeDTO: the start, a place and a language required, the note within its column.
    /// </summary>
    public class MassScheduleTimeDTOValidator: AbstractValidator<MassScheduleTimeDTO>
    {
        /// <summary>
        /// Declares the rules of one time.
        /// </summary>
        public MassScheduleTimeDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.StartsAt).NotNull().WithMessage(ParishMessages.MassScheduleTimeRequired);
            RuleFor(input => input.PlaceId).GreaterThan(0).WithMessage(ParishMessages.MassSchedulePlaceRequired);
            RuleFor(input => input.LanguageId).GreaterThan(0).WithMessage(ParishMessages.MassScheduleLanguageRequired);
            RuleFor(input => input.Note).MaximumLength(MassScheduleLimits.TextMaxLength).WithMessage(ParishMessages.MassScheduleNoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassScheduleBaseDTO: the description within its column, one to twenty valid times. The rules that depend on the type
    /// (days, date, description) are those of MassScheduleDTOValidator; the procedure checks them again with the row's type on an update.
    /// </summary>
    public class MassScheduleBaseDTOValidator: AbstractValidator<MassScheduleBaseDTO>
    {
        /// <summary>
        /// Declares the shared rules.
        /// </summary>
        public MassScheduleBaseDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Description).MaximumLength(MassScheduleLimits.TextMaxLength).WithMessage(ParishMessages.MassScheduleDescriptionTooLong);
            RuleFor(input => input.Times).NotEmpty().WithMessage(ParishMessages.MassScheduleNoTime)
                .Must(times => times.Count <= MassScheduleLimits.TimesMax).WithMessage(ParishMessages.MassScheduleTimesTooMany);
            RuleForEach(input => input.Times).SetValidator(new MassScheduleTimeDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for MassScheduleDTO (add): the shared rules, the church, the type 1 to 5, at least one day for a weekly or monthly schedule,
    /// and a date and a description for a feast celebration or a special service (the legacy form rules). Whether the days fit the type, the places are the
    /// parish's and the schedule is free are rules of the procedure.
    /// </summary>
    public class MassScheduleDTOValidator: AbstractValidator<MassScheduleDTO>
    {
        /// <summary>
        /// Declares the rules of the add form.
        /// </summary>
        public MassScheduleDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MassScheduleBaseDTOValidator());
            RuleFor(input => input.ChurchId).GreaterThan(0).WithMessage(ParishMessages.MassScheduleChurchInvalid);
            RuleFor(input => input.TypeId).InclusiveBetween(MassScheduleLimits.FirstType, MassScheduleLimits.LastType).WithMessage(ParishMessages.MassScheduleTypeInvalid);
            RuleFor(input => input.DayIds).NotEmpty().WithMessage(ParishMessages.MassScheduleDaysRequired)
                .When(input => input.TypeId is MassScheduleLimits.WeeklyType or MassScheduleLimits.MonthlyType);
            RuleFor(input => input.ScheduleDate).NotNull().WithMessage(ParishMessages.MassScheduleDateRequired)
                .When(input => input.TypeId is MassScheduleLimits.FeastType or MassScheduleLimits.SpecialType);
            RuleFor(input => input.Description).NotEmpty().WithMessage(ParishMessages.MassScheduleDescriptionRequired)
                .When(input => input.TypeId is MassScheduleLimits.FeastType or MassScheduleLimits.SpecialType);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassScheduleUpdateDTO (update): the shared rules and the identifier; the type rules are checked by the procedure against
    /// the row's type.
    /// </summary>
    public class MassScheduleUpdateDTOValidator: AbstractValidator<MassScheduleUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the edit form.
        /// </summary>
        public MassScheduleUpdateDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new MassScheduleBaseDTOValidator());
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.MassScheduleInvalid);
        }
    }

    /// <summary>
    /// FluentValidation validator for MassPlaceDTO: the name required and within its column (the legacy limit), a non-negative id.
    /// </summary>
    public class MassPlaceDTOValidator: AbstractValidator<MassPlaceDTO>
    {
        /// <summary>
        /// Declares the rules of the place dialog.
        /// </summary>
        public MassPlaceDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Id).GreaterThanOrEqualTo(0).WithMessage(ParishMessages.MassScheduleInvalid);
            RuleFor(input => input.Name).NotEmpty().WithMessage(ParishMessages.MassPlaceNameRequired).MaximumLength(MassScheduleLimits.PlaceNameMaxLength).WithMessage(ParishMessages.MassPlaceNameTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for LiturgyCalendarQueryDTO: both days required, the last not before the first, at most MassScheduleLimits.CalendarMaxDays days.
    /// </summary>
    public class LiturgyCalendarQueryDTOValidator: AbstractValidator<LiturgyCalendarQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the calendar query.
        /// </summary>
        public LiturgyCalendarQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.FromDate).NotNull().WithMessage(ParishMessages.LiturgyCalendarRangeInvalid);
            RuleFor(input => input.ToDate).NotNull().WithMessage(ParishMessages.LiturgyCalendarRangeInvalid)
                .Must((input, to) => input.FromDate is null || (to >= input.FromDate && (to.Value - input.FromDate.Value).TotalDays < MassScheduleLimits.CalendarMaxDays))
                .WithMessage(ParishMessages.LiturgyCalendarRangeInvalid);
        }
    }
}
