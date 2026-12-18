namespace CatholicConnect.Diocese.API.Validators.LegacyDiocese
{
    /// <summary>
    /// FluentValidation validator for LegacyTrainingEventSaveDTO (the body of the legacy Training/SaveEvent) in the Diocese microservice: event name
    /// 1 to 100 characters; content that holds text once made safe (ConversionHelper.ToSafeRichText); capacity 1 to 32767 (a smallint); registration
    /// start and end required and valid, end not before start; at least one session, each valid (LegacyTrainingSessionSaveDTOValidator), none
    /// starting before the registration start day, and no two sessions overlapping (a session may start when the previous one ends).
    /// </summary>
    public class LegacyTrainingEventSaveDTOValidator: AbstractValidator<LegacyTrainingEventSaveDTO>
    {
        /// <summary>
        /// Initializes the rules of the training event body.
        /// </summary>
        public LegacyTrainingEventSaveDTOValidator()
        {
            RuleFor(input => input.Title).Cascade(CascadeMode.Stop).Must(title => !string.IsNullOrWhiteSpace(title)).WithMessage(LegacyDioceseMessages.TrainingTitleRequired).Must(title => title!.Trim().Length <= LegacyDioceseWriteLimits.TrainingTitleMaxLength).WithMessage(LegacyDioceseMessages.TrainingTitleTooLong);
            RuleFor(input => input.Description).Must(content => ConversionHelper.ToSafeRichText(content) is not null).WithMessage(LegacyDioceseMessages.TrainingContentRequired);
            RuleFor(input => input.Capacity).InclusiveBetween(LegacyDioceseWriteLimits.TrainingCapacityMin, LegacyDioceseWriteLimits.TrainingCapacityMax).WithMessage(LegacyDioceseMessages.TrainingCapacityInvalid);
            RuleFor(input => input.RegistrationStartDate).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(LegacyDioceseMessages.TrainingRegistrationStartRequired).Must(date => ConversionHelper.ToDateTimeNull(date) is not null).WithMessage(LegacyDioceseMessages.TrainingRegistrationStartInvalid);
            RuleFor(input => input.RegistrationEndDate).Cascade(CascadeMode.Stop).NotEmpty().WithMessage(LegacyDioceseMessages.TrainingRegistrationEndRequired).Must(date => ConversionHelper.ToDateTimeNull(date) is not null).WithMessage(LegacyDioceseMessages.TrainingRegistrationEndInvalid)
                .Must((input, date) => ConversionHelper.ToDateTimeNull(input.RegistrationStartDate) is not DateTime start || ConversionHelper.ToDateTimeNull(date)!.Value.Date >= start.Date).WithMessage(LegacyDioceseMessages.TrainingRegistrationEndBeforeStart);
            RuleFor(input => input.Sessions).Cascade(CascadeMode.Stop).Must(sessions => sessions is { Count: > 0 }).WithMessage(LegacyDioceseMessages.TrainingSessionsRequired)
                .Must(sessions => sessions!.TrueForAll(session => session is not null)).WithMessage(LegacyDioceseMessages.RequestBodyInvalid)
                .Must(sessions =>
                {
                    var times = sessions!.Select(session => (Start: ConversionHelper.ToDateTimeNull(session.StartDateTime), End: ConversionHelper.ToDateTimeNull(session.EndDateTime))).Where(time => time.Start.HasValue && time.End > time.Start).OrderBy(time => time.Start).ToList();
                    return times.Zip(times.Skip(1)).All(pair => pair.Second.Start >= pair.First.End);
                })
                .WithMessage(LegacyDioceseMessages.TrainingSessionsOverlap);
            When(input => input.Sessions is not null && input.Sessions.TrueForAll(session => session is not null), () =>
            {
                RuleForEach(input => input.Sessions).SetValidator(new LegacyTrainingSessionSaveDTOValidator());
                RuleForEach(input => input.Sessions).Must((input, session) => ConversionHelper.ToDateTimeNull(input.RegistrationStartDate) is not DateTime start || ConversionHelper.ToDateTimeNull(session.StartDateTime) is not DateTime begin || begin.Date >= start.Date).WithMessage(LegacyDioceseMessages.TrainingSessionStartBeforeRegistration);
            });
        }
    }
}
