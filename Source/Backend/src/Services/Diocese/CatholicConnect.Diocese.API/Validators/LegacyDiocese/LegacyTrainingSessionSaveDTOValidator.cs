namespace CatholicConnect.Diocese.API.Validators.LegacyDiocese
{
    /// <summary>
    /// FluentValidation validator for LegacyTrainingSessionSaveDTO (one session of the legacy Training/SaveEvent body) in the Diocese microservice:
    /// start and end required and valid, the end after the start; credit hours a number above zero with at most two decimals, at most five
    /// characters and at most LegacyDioceseWriteLimits.TrainingCreditHoursMax (decimal(7,2)); instructor and location 1 to 100 characters.
    /// The rules that need the whole event (registration start, overlap) are in LegacyTrainingEventSaveDTOValidator.
    /// </summary>
    public class LegacyTrainingSessionSaveDTOValidator: AbstractValidator<LegacyTrainingSessionSaveDTO>
    {
        /// <summary>
        /// Initializes the rules of one session.
        /// </summary>
        public LegacyTrainingSessionSaveDTOValidator()
        {
            RuleFor(session => session.StartDateTime).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(LegacyDioceseMessages.TrainingSessionStartRequired).Must(value => ConversionHelper.ToDateTimeNull(value) is not null).WithMessage(LegacyDioceseMessages.TrainingSessionStartInvalid);
            RuleFor(session => session.EndDateTime).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(LegacyDioceseMessages.TrainingSessionEndRequired).Must(value => ConversionHelper.ToDateTimeNull(value) is not null).WithMessage(LegacyDioceseMessages.TrainingSessionEndInvalid)
                .Must((session, value) => ConversionHelper.ToDateTimeNull(session.StartDateTime) is not DateTime start || ConversionHelper.ToDateTimeNull(value)!.Value > start).WithMessage(LegacyDioceseMessages.TrainingSessionEndNotAfterStart);
            RuleFor(session => session.CreditHours).Cascade(CascadeMode.Stop).Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage(LegacyDioceseMessages.TrainingCreditHoursRequired)
                .Must(value => value!.Trim().Length <= LegacyDioceseWriteLimits.TrainingCreditHoursMaxLength && ConversionHelper.TryToDecimalNumber(value, out decimal hours) && hours > 0 && hours <= LegacyDioceseWriteLimits.TrainingCreditHoursMax && decimal.Round(hours, LegacyDioceseWriteLimits.TrainingCreditHoursDecimals) == hours).WithMessage(LegacyDioceseMessages.TrainingCreditHoursInvalid);
            RuleFor(session => session.Instructor).Cascade(CascadeMode.Stop).Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage(LegacyDioceseMessages.TrainingInstructorRequired).Must(value => value!.Trim().Length <= LegacyDioceseWriteLimits.TrainingInstructorMaxLength).WithMessage(LegacyDioceseMessages.TrainingInstructorTooLong);
            RuleFor(session => session.Location).Cascade(CascadeMode.Stop).Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage(LegacyDioceseMessages.TrainingLocationRequired).Must(value => value!.Trim().Length <= LegacyDioceseWriteLimits.TrainingLocationMaxLength).WithMessage(LegacyDioceseMessages.TrainingLocationTooLong);
        }
    }
}
