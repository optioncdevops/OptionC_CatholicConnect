namespace CatholicConnect.Institution.API.Validators.SafeEnvironment
{
    /// <summary>
    /// FluentValidation validator for SafeEnvironmentFieldsDTO: a background check result of 1 Cleared, 2 Pending or 3 Not Cleared when given, the check and training dates not
    /// in the future (UTC date), the renewal not before the training, the training programme at most 200 characters and the notes at most 500.
    /// </summary>
    public class SafeEnvironmentFieldsDTOValidator: AbstractValidator<SafeEnvironmentFieldsDTO>
    {
        /// <summary>
        /// Declares the rules of the described fields.
        /// </summary>
        public SafeEnvironmentFieldsDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.BackgroundCheckResult).Must(value => value is (byte)BackgroundCheckResult.Cleared or (byte)BackgroundCheckResult.Pending or (byte)BackgroundCheckResult.NotCleared).WithMessage(StaffTrackingMessages.BackgroundCheckResultInvalid).When(input => input.BackgroundCheckResult.HasValue);
            RuleFor(input => input.BackgroundCheckOn).Must(value => value!.Value.Date <= DateTime.UtcNow.Date).WithMessage(StaffTrackingMessages.BackgroundCheckOnFuture).When(input => input.BackgroundCheckOn.HasValue);
            RuleFor(input => input.TrainingCompletedOn).Must(value => value!.Value.Date <= DateTime.UtcNow.Date).WithMessage(StaffTrackingMessages.TrainingCompletedOnFuture).When(input => input.TrainingCompletedOn.HasValue);
            RuleFor(input => input.RenewalDueOn).GreaterThanOrEqualTo(input => input.TrainingCompletedOn).WithMessage(StaffTrackingMessages.RenewalBeforeTraining).When(input => input.RenewalDueOn.HasValue && input.TrainingCompletedOn.HasValue);
            RuleFor(input => input.TrainingProgram).MaximumLength(StaffTrackingLimits.TrainingProgramMaxLength).WithMessage(StaffTrackingMessages.TrainingProgramTooLong);
            RuleFor(input => input.Notes).MaximumLength(StaffTrackingLimits.NotesMaxLength).WithMessage(StaffTrackingMessages.NotesTooLong);
        }
    }

    /// <summary>
    /// FluentValidation validator for SafeEnvironmentDTO (a new record): a staff row, the described fields and, when sent, a valid copy.
    /// </summary>
    public class SafeEnvironmentDTOValidator: AbstractValidator<SafeEnvironmentDTO>
    {
        /// <summary>
        /// Declares the rules of the add.
        /// </summary>
        public SafeEnvironmentDTOValidator()
        {
            RuleFor(input => input.StaffId).GreaterThan(0).WithMessage(StaffTrackingMessages.StaffRequired);
            Include(new SafeEnvironmentFieldsDTOValidator());
            RuleFor(input => input.File!).SetValidator(new StaffTrackingFileValidator()).When(input => input.File is not null);
        }
    }

    /// <summary>
    /// FluentValidation validator for SafeEnvironmentUpdateDTO (an existing record): a record, the described fields and, when sent, a valid new copy.
    /// </summary>
    public class SafeEnvironmentUpdateDTOValidator: AbstractValidator<SafeEnvironmentUpdateDTO>
    {
        /// <summary>
        /// Declares the rules of the update.
        /// </summary>
        public SafeEnvironmentUpdateDTOValidator()
        {
            RuleFor(input => input.Id).GreaterThan(0).WithMessage(StaffTrackingMessages.RecordRequired);
            Include(new SafeEnvironmentFieldsDTOValidator());
            RuleFor(input => input.File!).SetValidator(new StaffTrackingFileValidator()).When(input => input.File is not null);
        }
    }
}
