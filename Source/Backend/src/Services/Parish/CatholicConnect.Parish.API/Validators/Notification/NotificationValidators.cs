namespace CatholicConnect.Parish.API.Validators.Notification
{
    /// <summary>
    /// FluentValidation validator for NotificationQueryDTO: the shared paging rules.
    /// </summary>
    public class NotificationQueryDTOValidator: AbstractValidator<NotificationQueryDTO>
    {
        /// <summary>
        /// Declares the rules of the notification list query.
        /// </summary>
        public NotificationQueryDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            Include(new PagedQueryDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for NotificationIdDTO: a positive identifier.
    /// </summary>
    public class NotificationIdDTOValidator: AbstractValidator<NotificationIdDTO>
    {
        /// <summary>
        /// Declares the rules of the mark-read body.
        /// </summary>
        public NotificationIdDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(ParishMessages.NotificationInvalid);
        }
    }
}
