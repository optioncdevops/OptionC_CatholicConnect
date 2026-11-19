namespace CatholicConnect.Donor.API.Validators.EventSetting
{
    /// <summary>
    /// FluentValidation validator for UpcomingEventQueryDTO (Upcoming Events): the paging rules.
    /// </summary>
    public class UpcomingEventQueryDTOValidator: AbstractValidator<UpcomingEventQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the upcoming events query.
        /// </summary>
        public UpcomingEventQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for EventSettingQueryDTO (Event Settings): the paging rules.
    /// </summary>
    public class EventSettingQueryDTOValidator: AbstractValidator<EventSettingQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the settings list query.
        /// </summary>
        public EventSettingQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for EventSettingLineDTO: a positive event id. That the event is a fund-raising event of the Admin's
    /// organisation is checked by the procedure.
    /// </summary>
    public class EventSettingLineDTOValidator: AbstractValidator<EventSettingLineDTO>
    {
        /// <summary>
        /// Declares the rule of one settings row.
        /// </summary>
        public EventSettingLineDTOValidator()
        {
            RuleFor(line => line.EventId).GreaterThan(0).WithMessage(DonorMessages.EventSelectRequired);
        }
    }

    /// <summary>
    /// FluentValidation validator for EventSettingSaveDTO, the server's rule set (the legacy matched the switches to the events by position in
    /// comma lists, defect 18): 1 to 100 rows, an event once, each row valid.
    /// </summary>
    public class EventSettingSaveDTOValidator: AbstractValidator<EventSettingSaveDTO>
    {
        /// <summary>
        /// Declares the rules of a settings save.
        /// </summary>
        public EventSettingSaveDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Settings).NotNull().WithMessage(DonorMessages.EventSettingsRange).Must(rows => rows.Count is >= EventDonorLimits.SettingsMin and <= EventDonorLimits.SettingsMax).WithMessage(DonorMessages.EventSettingsRange).Must(rows => rows.Select(row => row.EventId).Distinct().Count() == rows.Count).WithMessage(DonorMessages.EventSettingsEventTwice);
            RuleForEach(input => input.Settings).SetValidator(new EventSettingLineDTOValidator());
        }
    }
}
