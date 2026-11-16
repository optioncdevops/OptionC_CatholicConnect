namespace CatholicConnect.Event.API.Validators.LiveStream
{
    /// <summary>
    /// FluentValidation validator for LiveStreamDTO (add and update, decision P7-10, link-only): the title (1 to 100), the description (at most 500), the join link (an
    /// absolute https address of at most 500), the meeting id and the passcode (at most 50 each), the start and end (yyyy-MM-dd and HH:mm, local to the event) with the
    /// end after the start. Whether the stream is within the event and the event is online are business rules of the procedure.
    /// </summary>
    public class LiveStreamDTOValidator: AbstractValidator<LiveStreamDTO>
    {
        /// <summary>
        /// Declares the rules of the form.
        /// </summary>
        public LiveStreamDTOValidator()
        {
            RuleLevelCascadeMode = CascadeMode.Stop;
            RuleFor(input => input.Title).NotEmpty().WithMessage(EventMessages.LiveStreamTitleRequired).Must(title => title.Trim().Length <= LiveStreamLimits.TitleMaxLength).WithMessage(EventMessages.LiveStreamTitleRequired);
            RuleFor(input => input.Description).MaximumLength(LiveStreamLimits.DescriptionMaxLength).WithMessage(EventMessages.LiveStreamDescriptionTooLong);
            RuleFor(input => input.JoinUrl).NotEmpty().WithMessage(EventMessages.LiveStreamJoinUrlInvalid).Must(url => url.Trim().Length <= LiveStreamLimits.JoinUrlMaxLength).WithMessage(EventMessages.LiveStreamJoinUrlInvalid).Must(url => Uri.IsWellFormedUriString(url.Trim(), UriKind.Absolute) && url.Trim().StartsWith(Uri.UriSchemeHttps + Uri.SchemeDelimiter, StringComparison.OrdinalIgnoreCase)).WithMessage(EventMessages.LiveStreamJoinUrlInvalid);
            RuleFor(input => input.MeetingId).MaximumLength(LiveStreamLimits.MeetingIdMaxLength).WithMessage(EventMessages.LiveStreamMeetingTooLong);
            RuleFor(input => input.Passcode).MaximumLength(LiveStreamLimits.PasscodeMaxLength).WithMessage(EventMessages.LiveStreamMeetingTooLong);
            RuleFor(input => input.StartDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.LiveStreamTimesInvalid);
            RuleFor(input => input.StartTime).Must(time => ConversionHelper.ToTimeOnlyNull(time, EventLimits.TimeFormat) is not null).WithMessage(EventMessages.LiveStreamTimesInvalid);
            RuleFor(input => input.EndDate).Must(date => ConversionHelper.ToDateOnlyNull(date, EventLimits.DateFormat) is not null).WithMessage(EventMessages.LiveStreamTimesInvalid);
            RuleFor(input => input.EndTime).Must(time => ConversionHelper.ToTimeOnlyNull(time, EventLimits.TimeFormat) is not null).WithMessage(EventMessages.LiveStreamTimesInvalid);
            RuleFor(input => input).Must(input => ConversionHelper.ToDateTime($"{input.EndDate} {input.EndTime}", EventLimits.DateTimeFormat) > ConversionHelper.ToDateTime($"{input.StartDate} {input.StartTime}", EventLimits.DateTimeFormat)).WithMessage(EventMessages.LiveStreamTimesInvalid).OverridePropertyName(nameof(LiveStreamDTO.EndTime)).When(input => ConversionHelper.ToDateOnlyNull(input.StartDate, EventLimits.DateFormat) is not null && ConversionHelper.ToTimeOnlyNull(input.StartTime, EventLimits.TimeFormat) is not null && ConversionHelper.ToDateOnlyNull(input.EndDate, EventLimits.DateFormat) is not null && ConversionHelper.ToTimeOnlyNull(input.EndTime, EventLimits.TimeFormat) is not null);
        }
    }
}
