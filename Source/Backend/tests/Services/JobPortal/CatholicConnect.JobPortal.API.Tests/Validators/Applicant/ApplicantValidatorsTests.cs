namespace CatholicConnect.JobPortal.API.Tests.Validators.Applicant
{
    /// <summary>
    /// Tests for the poster's validators of phase JP5 (PHASE.md D5-3, D5-5, D5-7, D5-9, D5-16): valid inputs pass, and each rule refuses its own bad value with its
    /// catalog message.
    /// </summary>
    public class ApplicantValidatorsTests
    {
        /// <summary>The JSON options of ASP.NET Core (camelCase, case-insensitive), as the API binds a request body.</summary>
        private static readonly JsonSerializerOptions _webJson = new(JsonSerializerDefaults.Web);

        /// <summary>Builds a valid interview proposal of the given mode.</summary>
        /// <param name="mode">The mode.</param>
        /// <returns>The proposal.</returns>
        private static InterviewDTO Interview(InterviewMode mode)
        {
            return new InterviewDTO
            {
                ApplicationId = 9,
                StartsAt = DateTime.UtcNow.AddDays(2),
                TimeZoneId = "Europe/Rome",
                DurationMinutes = 30,
                Mode = (int)mode,
                Location = mode == InterviewMode.Online ? null : "Parish office",
                MeetingLink = mode == InterviewMode.Online ? "https://meet.example.org/abc" : null,
                Note = "Bring your papers"
            };
        }

        [Fact]
        public void ApplicantQuery_ValidAndEachRule()
        {
            var validator = new ApplicantQueryDTOValidator();
            Assert.True(validator.Validate(new ApplicantQueryDTO { JobId = 3, Status = 5, NotQualified = true, NotViewed = true, Search = "Dora", SortBy = HiringLimits.SortStatus, PageSize = 50 }).IsValid);
            Assert.Equal(JobPortalMessages.JobIdRequired, Assert.Single(validator.Validate(new ApplicantQueryDTO()).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.ApplicationStatusInvalid, Assert.Single(validator.Validate(new ApplicantQueryDTO { JobId = 3, Status = 6 }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.SeekerPageSizeInvalid, Assert.Single(validator.Validate(new ApplicantQueryDTO { JobId = 3, PageSize = 51 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.PageNumberInvalid, Assert.Single(validator.Validate(new ApplicantQueryDTO { JobId = 3, PageNumber = 0 }).Errors).ErrorMessage);
            Assert.Equal(ValidationMessages.SearchTooLong, Assert.Single(validator.Validate(new ApplicantQueryDTO { JobId = 3, Search = new string('a', 101) }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.ApplicantSortInvalid, Assert.Single(validator.Validate(new ApplicantQueryDTO { JobId = 3, SortBy = "5" }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("A note", true)]
        [InlineData("Line one\r\nLine\ttwo", true)]
        [InlineData(null, false)]
        [InlineData("   ", false)]
        [InlineData("a\u0001b", false)]
        [InlineData("a\u001bb", false)]
        public void Note_PlainTextOneTo1000(string? note, bool valid)
        {
            var result = new ApplicantNoteDTOValidator().Validate(new ApplicantNoteDTO { ApplicationId = 9, Note = note });

            Assert.Equal(valid, result.IsValid);
            Assert.True(valid || result.Errors.TrueForAll(error => error.ErrorMessage == JobPortalMessages.NoteInvalid));
        }

        [Fact]
        public void Note_LengthAndApplication()
        {
            var validator = new ApplicantNoteDTOValidator();
            Assert.True(validator.Validate(new ApplicantNoteDTO { ApplicationId = 9, Note = new string('n', 1000) }).IsValid);
            Assert.Equal(JobPortalMessages.NoteInvalid, Assert.Single(validator.Validate(new ApplicantNoteDTO { ApplicationId = 9, Note = new string('n', 1001) }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.ApplicationIdRequired, Assert.Single(validator.Validate(new ApplicantNoteDTO { Note = "x" }).Errors).ErrorMessage);
        }

        [Fact]
        public void Status_ValidAndEachRule()
        {
            var validator = new ApplicantStatusDTOValidator();
            Assert.True(validator.Validate(new ApplicantStatusDTO { ApplicationId = 9, ExpectedStatus = 1, NewStatus = 2 }).IsValid);
            Assert.True(validator.Validate(new ApplicantStatusDTO { ApplicationId = 9, ExpectedStatus = 3, NewStatus = 2, Note = "Back to the shortlist" }).IsValid);
            Assert.Equal(JobPortalMessages.ExpectedStatusInvalid, Assert.Single(validator.Validate(new ApplicantStatusDTO { ApplicationId = 9, ExpectedStatus = 0, NewStatus = 2 }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.NewStatusInvalid, Assert.Single(validator.Validate(new ApplicantStatusDTO { ApplicationId = 9, ExpectedStatus = 1, NewStatus = 1 }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.NewStatusInvalid, Assert.Single(validator.Validate(new ApplicantStatusDTO { ApplicationId = 9, ExpectedStatus = 1, NewStatus = 5 }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.StatusNoteInvalid, Assert.Single(validator.Validate(new ApplicantStatusDTO { ApplicationId = 9, ExpectedStatus = 1, NewStatus = 2, Note = new string('n', 1001) }).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.ApplicationIdRequired, Assert.Single(validator.Validate(new ApplicantStatusDTO { ExpectedStatus = 1, NewStatus = 2 }).Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(InterviewMode.InPerson)]
        [InlineData(InterviewMode.Online)]
        [InlineData(InterviewMode.Phone)]
        public void Interview_EachModeValid(InterviewMode mode)
        {
            Assert.True(new InterviewDTOValidator().Validate(Interview(mode)).IsValid);
        }

        /// <summary>
        /// The interview start is a DateTimeOffset compared in UTC (the JP5 review, S3): a start two days ahead written with a +05:30 or a -12:00 offset passes,
        /// a start 30 minutes ahead written with a +14:00 offset (its wall time is 14 hours later) is still refused, and a JSON body with an offset binds to
        /// the same UTC moment the repository sends to SQL Server.
        /// </summary>
        [Fact]
        public void Interview_StartWithOffset_ComparedInUtc()
        {
            var validator = new InterviewDTOValidator();
            var utcStart = DateTime.UtcNow.AddDays(2);
            var input = Interview(InterviewMode.Phone);

            input.StartsAt = new DateTimeOffset(utcStart).ToOffset(TimeSpan.FromMinutes(330));
            Assert.True(validator.Validate(input).IsValid);
            input.StartsAt = new DateTimeOffset(utcStart).ToOffset(TimeSpan.FromHours(-12));
            Assert.True(validator.Validate(input).IsValid);
            input.StartsAt = new DateTimeOffset(DateTime.UtcNow.AddMinutes(30)).ToOffset(TimeSpan.FromHours(14));
            Assert.Equal(JobPortalMessages.InterviewStartInvalid, Assert.Single(validator.Validate(input).Errors).ErrorMessage);

            var bound = JsonSerializer.Deserialize<InterviewDTO>("{\"applicationId\":9,\"startsAt\":\"2031-03-10T15:30:00+05:30\",\"timeZoneId\":\"Asia/Kolkata\"}", _webJson);
            Assert.NotNull(bound);
            Assert.Equal(new DateTime(2031, 3, 10, 10, 0, 0, DateTimeKind.Utc), bound.StartsAt.UtcDateTime);
            Assert.Equal(DateTimeKind.Utc, bound.StartsAt.UtcDateTime.Kind);
            Assert.Equal(TimeSpan.FromMinutes(330), bound.StartsAt.Offset);
        }

        [Fact]
        public void Interview_EachRuleRefused()
        {
            var validator = new InterviewDTOValidator();
            string Single(Action<InterviewDTO> change, InterviewMode mode)
            {
                var input = Interview(mode);
                change(input);
                return Assert.Single(validator.Validate(input).Errors).ErrorMessage;
            }

            Assert.Equal(JobPortalMessages.InterviewStartInvalid, Single(input => input.StartsAt = DateTime.UtcNow.AddMinutes(30), InterviewMode.Phone));
            Assert.Equal(JobPortalMessages.InterviewStartInvalid, Single(input => input.StartsAt = DateTime.UtcNow.AddDays(181), InterviewMode.Phone));
            Assert.Equal(JobPortalMessages.TimeZoneInvalid, Single(input => input.TimeZoneId = "Mars/Olympus", InterviewMode.Phone));
            Assert.Equal(JobPortalMessages.TimeZoneInvalid, Single(input => input.TimeZoneId = "", InterviewMode.Phone));
            Assert.Equal(JobPortalMessages.DurationInvalid, Single(input => input.DurationMinutes = 14, InterviewMode.Phone));
            Assert.Equal(JobPortalMessages.DurationInvalid, Single(input => input.DurationMinutes = 481, InterviewMode.Phone));
            Assert.Equal(JobPortalMessages.InterviewModeInvalid, Single(input => input.Mode = 4, InterviewMode.Phone));
            Assert.Equal(JobPortalMessages.InterviewLocationInvalid, Single(input => input.Location = " ", InterviewMode.InPerson));
            Assert.Equal(JobPortalMessages.InterviewLocationInvalid, Single(input => input.Location = new string('p', 301), InterviewMode.Phone));
            Assert.Equal(JobPortalMessages.MeetingLinkInvalid, Single(input => input.MeetingLink = null, InterviewMode.Online));
            Assert.Equal(JobPortalMessages.MeetingLinkInvalid, Single(input => input.MeetingLink = "http://meet.example.org", InterviewMode.Online));
            Assert.Equal(JobPortalMessages.MeetingLinkInvalid, Single(input => input.MeetingLink = "https://meet.example.org/a b", InterviewMode.Online));
            Assert.Equal(JobPortalMessages.MeetingLinkInvalid, Single(input => input.MeetingLink = "https://", InterviewMode.Online));
            Assert.Equal(JobPortalMessages.MeetingLinkInvalid, Single(input => input.MeetingLink = "https://meet.example.org/" + new string('a', 480), InterviewMode.Online));
            Assert.Equal(JobPortalMessages.InterviewNoteInvalid, Single(input => input.Note = new string('n', 1001), InterviewMode.Phone));
            Assert.Equal(JobPortalMessages.ApplicationIdRequired, Single(input => input.ApplicationId = 0, InterviewMode.Phone));
        }

        [Fact]
        public void InterviewCancel_ValidAndEachRule()
        {
            var validator = new InterviewCancelDTOValidator();
            Assert.True(validator.Validate(new InterviewCancelDTO { InterviewId = 4 }).IsValid);
            Assert.True(validator.Validate(new InterviewCancelDTO { InterviewId = 4, Note = "The room is taken" }).IsValid);
            Assert.Equal(JobPortalMessages.InterviewIdRequired, Assert.Single(validator.Validate(new InterviewCancelDTO()).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.InterviewNoteInvalid, Assert.Single(validator.Validate(new InterviewCancelDTO { InterviewId = 4, Note = "a\u0002" }).Errors).ErrorMessage);
        }
    }
}
