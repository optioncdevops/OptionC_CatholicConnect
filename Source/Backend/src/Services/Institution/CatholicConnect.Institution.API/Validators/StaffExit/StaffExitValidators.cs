namespace CatholicConnect.Institution.API.Validators.StaffExit
{
    /// <summary>
    /// FluentValidation validator for StaffExitFieldsDTO: a reason is chosen and the note is at most 500 characters. Whether the reason is active is a rule of the procedure (-4).
    /// </summary>
    public class StaffExitFieldsDTOValidator: AbstractValidator<StaffExitFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the fields.
        /// </summary>
        public StaffExitFieldsDTOValidator()
        {
            RuleFor(input => input.ExitReasonId).GreaterThan(0).WithMessage(StaffTrackingMessages.ExitReasonRequired);
            RuleFor(input => input.Note).MaximumLength(StaffTrackingLimits.NotesMaxLength).WithMessage(StaffTrackingMessages.NoteTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffExitDTO (a new exit): a staff row, the exit date required and not in the future (UTC date), and the fields. That the date is not
    /// before the Date From of a current role is a rule of the procedure (-7).
    /// </summary>
    public class StaffExitDTOValidator: AbstractValidator<StaffExitDTO>
    {
        /// <summary>
        /// Declares the rules of the add.
        /// </summary>
        public StaffExitDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(StaffTrackingMessages.StaffRequired);
            RuleFor(input => input.ExitOn).NotNull().WithMessage(StaffTrackingMessages.ExitOnRequired).Must(value => value!.Value.Date <= DateTime.UtcNow.Date).WithMessage(StaffTrackingMessages.ExitOnFuture);
            Include(new StaffExitFieldsDTOValidator());
        }
    }

    /// <summary>
    /// FluentValidation validator for StaffExitUpdateDTO (a recorded exit): the exit and the fields.
    /// </summary>
    public class StaffExitUpdateDTOValidator: AbstractValidator<StaffExitUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the update.
        /// </summary>
        public StaffExitUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(StaffTrackingMessages.RecordRequired);
            Include(new StaffExitFieldsDTOValidator());
        }
    }
}
