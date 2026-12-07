namespace CatholicConnect.Seminary.Application.Tests.Services.Academics
{
    /// <summary>
    /// Hand-written fake of IAcademicsRepository: answers the configured outcome, course and transcript, or throws, and records the calls.
    /// </summary>
    public sealed class FakeAcademicsRepository: IAcademicsRepository
    {
        /// <summary>Gets or sets the outcome of every change.</summary>
        public int Outcome { get; set; } = 1;

        /// <summary>Gets or sets the course GetCourseAsync answers.</summary>
        public CourseDetailResult Course { get; set; } = new() { Result = 1, Course = new CourseResult() };

        /// <summary>Gets or sets the transcript GetTranscriptAsync answers.</summary>
        public TranscriptResult Transcript { get; set; } = new() { Result = 1, Header = new TranscriptHeaderResult() };

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throw { get; set; }

        /// <summary>Gets the names of the methods called.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Records a call and answers the value, or throws.</summary>
        /// <typeparam name="T">The type of the answer.</typeparam>
        /// <param name="method">The method.</param>
        /// <param name="value">The answer.</param>
        /// <returns>The answer.</returns>
        public Task<T> Answer<T>(string method, T value)
        {
            Calls.Add(method);
            return Throw ? throw new InvalidOperationException("Test failure.") : Task.FromResult(value);
        }

        /// <summary>Answers empty lists.</summary>
        /// <returns>Empty lists.</returns>
        public Task<AcademicsLookupsResult> GetLookupsAsync()
        {
            return Answer(nameof(GetLookupsAsync), new AcademicsLookupsResult());
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<CourseListResult>> GetCoursesAsync(CourseQueryDTO query)
        {
            return Answer(nameof(GetCoursesAsync), new PagedResult<CourseListResult>());
        }

        /// <summary>Answers Course.</summary>
        /// <param name="id">The course (ignored).</param>
        /// <returns>The configured course.</returns>
        public Task<CourseDetailResult> GetCourseAsync(int id)
        {
            return Answer(nameof(GetCourseAsync), Course);
        }

        /// <summary>Answers an empty list.</summary>
        /// <param name="semesterId">The semester (ignored).</param>
        /// <returns>An empty list.</returns>
        public Task<List<MissingGradesResult>> GetLockPreviewAsync(int semesterId)
        {
            return Answer(nameof(GetLockPreviewAsync), new List<MissingGradesResult>());
        }

        /// <summary>Answers an empty page.</summary>
        /// <param name="query">The query (ignored).</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<TranscriptListResult>> GetTranscriptsAsync(TranscriptQueryDTO query)
        {
            return Answer(nameof(GetTranscriptsAsync), new PagedResult<TranscriptListResult>());
        }

        /// <summary>Answers Transcript.</summary>
        /// <param name="seminarianId">The seminarian (ignored).</param>
        /// <returns>The configured transcript.</returns>
        public Task<TranscriptResult> GetTranscriptAsync(int seminarianId)
        {
            return Answer(nameof(GetTranscriptAsync), Transcript);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The semester (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> AddSemesterAsync(SemesterDTO input)
        {
            return Answer(nameof(AddSemesterAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The course (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> AddCourseAsync(CourseDTO input)
        {
            return Answer(nameof(AddCourseAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The enrollment (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> EnrollAsync(EnrollDTO input)
        {
            return Answer(nameof(EnrollAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The release (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> ReleaseTranscriptAsync(TranscriptReleaseDTO input)
        {
            return Answer(nameof(ReleaseTranscriptAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The course (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> UpdateCourseAsync(UpdateCourseDTO input)
        {
            return Answer(nameof(UpdateCourseAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The grades (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> SaveGradesAsync(GradesDTO input)
        {
            return Answer(nameof(SaveGradesAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="input">The lock (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> LockSemesterAsync(LockSemesterDTO input)
        {
            return Answer(nameof(LockSemesterAsync), Outcome);
        }

        /// <summary>Answers Outcome.</summary>
        /// <param name="courseId">The course (ignored).</param>
        /// <param name="seminarianId">The seminarian (ignored).</param>
        /// <returns>The outcome.</returns>
        public Task<int> RemoveEnrollmentAsync(int courseId, int seminarianId)
        {
            return Answer(nameof(RemoveEnrollmentAsync), Outcome);
        }
    }

    /// <summary>
    /// Tests for <see cref="AcademicsService"/>: every method refuses a caller without an entered seminary before any data is touched and answers 500 when the repository fails; a found course
    /// or transcript answers 200 and a refused one its code; every outcome of every change becomes its status code and message, including the duplicate meaning of each action, and the POSTs
    /// that add rows answer 201 with their number.
    /// </summary>
    public class AcademicsServiceTests
    {
        private readonly FakeAcademicsRepository _repository = new();

        /// <summary>Gets every method of the service.</summary>
        public static TheoryData<string> AllMethods => new()
        {
            nameof(AcademicsService.GetLookupsAsync), nameof(AcademicsService.GetCoursesAsync), nameof(AcademicsService.GetCourseAsync), nameof(AcademicsService.GetLockPreviewAsync),
            nameof(AcademicsService.GetTranscriptsAsync), nameof(AcademicsService.GetTranscriptAsync), nameof(AcademicsService.AddSemesterAsync), nameof(AcademicsService.AddCourseAsync),
            nameof(AcademicsService.EnrollAsync), nameof(AcademicsService.ReleaseTranscriptAsync), nameof(AcademicsService.UpdateCourseAsync), nameof(AcademicsService.SaveGradesAsync),
            nameof(AcademicsService.LockSemesterAsync), nameof(AcademicsService.RemoveEnrollmentAsync),
        };

        /// <summary>Gets every outcome each change's procedure returns, with the status code and message it must become.</summary>
        public static TheoryData<string, int, int, string> Outcomes => new()
        {
            { nameof(AcademicsService.AddSemesterAsync), 9, ErrorCodes.Created, ErrorMessages.SavedSuccessfully },
            { nameof(AcademicsService.AddSemesterAsync), -1, ErrorCodes.Conflict, SeminaryMessages.SemesterExists },
            { nameof(AcademicsService.AddSemesterAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(AcademicsService.AddSemesterAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(AcademicsService.AddCourseAsync), 7, ErrorCodes.Created, ErrorMessages.SavedSuccessfully },
            { nameof(AcademicsService.AddCourseAsync), -1, ErrorCodes.Conflict, SeminaryMessages.CourseCodeExists },
            { nameof(AcademicsService.AddCourseAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(AcademicsService.AddCourseAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(AcademicsService.AddCourseAsync), -33, ErrorCodes.UnprocessableEntity, SeminaryMessages.SemesterIsLocked },
            { nameof(AcademicsService.EnrollAsync), 3, ErrorCodes.Created, SeminaryMessages.Enrolled },
            { nameof(AcademicsService.EnrollAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(AcademicsService.EnrollAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(AcademicsService.EnrollAsync), -33, ErrorCodes.UnprocessableEntity, SeminaryMessages.SemesterIsLocked },
            { nameof(AcademicsService.EnrollAsync), -39, ErrorCodes.Conflict, SeminaryMessages.AlreadyEnrolled },
            { nameof(AcademicsService.ReleaseTranscriptAsync), 1, ErrorCodes.Created, SeminaryMessages.TranscriptReleased },
            { nameof(AcademicsService.ReleaseTranscriptAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(AcademicsService.ReleaseTranscriptAsync), -21, ErrorCodes.Forbidden, SeminaryMessages.AdminRequired },
            { nameof(AcademicsService.ReleaseTranscriptAsync), -37, ErrorCodes.UnprocessableEntity, SeminaryMessages.TranscriptConsentRequired },
            { nameof(AcademicsService.UpdateCourseAsync), 7, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { nameof(AcademicsService.UpdateCourseAsync), -1, ErrorCodes.Conflict, SeminaryMessages.CourseCodeExists },
            { nameof(AcademicsService.UpdateCourseAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(AcademicsService.UpdateCourseAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(AcademicsService.UpdateCourseAsync), -33, ErrorCodes.UnprocessableEntity, SeminaryMessages.SemesterIsLocked },
            { nameof(AcademicsService.SaveGradesAsync), 1, ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully },
            { nameof(AcademicsService.SaveGradesAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(AcademicsService.SaveGradesAsync), -33, ErrorCodes.UnprocessableEntity, SeminaryMessages.SemesterIsLocked },
            { nameof(AcademicsService.SaveGradesAsync), -35, ErrorCodes.UnprocessableEntity, SeminaryMessages.GradesMissing },
            { nameof(AcademicsService.SaveGradesAsync), -36, ErrorCodes.UnprocessableEntity, SeminaryMessages.GradeInvalid },
            { nameof(AcademicsService.SaveGradesAsync), -38, ErrorCodes.Forbidden, SeminaryMessages.NotYourCourse },
            { nameof(AcademicsService.LockSemesterAsync), 1, ErrorCodes.Success, SeminaryMessages.SemesterLocked },
            { nameof(AcademicsService.LockSemesterAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(AcademicsService.LockSemesterAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(AcademicsService.LockSemesterAsync), -33, ErrorCodes.UnprocessableEntity, SeminaryMessages.SemesterIsLocked },
            { nameof(AcademicsService.LockSemesterAsync), -35, ErrorCodes.UnprocessableEntity, SeminaryMessages.GradesMissing },
            { nameof(AcademicsService.RemoveEnrollmentAsync), 1, ErrorCodes.Success, ErrorMessages.DeleteSuccess },
            { nameof(AcademicsService.RemoveEnrollmentAsync), -1, ErrorCodes.InternalServerError, ErrorMessages.SaveFailed },
            { nameof(AcademicsService.RemoveEnrollmentAsync), -6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound },
            { nameof(AcademicsService.RemoveEnrollmentAsync), -32, ErrorCodes.Forbidden, SeminaryMessages.AdministrationGroupRequired },
            { nameof(AcademicsService.RemoveEnrollmentAsync), -33, ErrorCodes.UnprocessableEntity, SeminaryMessages.SemesterIsLocked },
        };

        private AcademicsService Service(UserContextData? user = null)
        {
            return new AcademicsService(_repository, user ?? new UserContextData { UserId = 41, SeminaryId = 3, StaffId = 70, PortalRole = 1 }, NullLogger<AcademicsService>.Instance);
        }

        private static Task<ResultArgs> Run(AcademicsService service, string method)
        {
            return method switch
            {
                nameof(AcademicsService.GetLookupsAsync) => service.GetLookupsAsync(),
                nameof(AcademicsService.GetCoursesAsync) => service.GetCoursesAsync(new CourseQueryDTO { SemesterId = 2 }),
                nameof(AcademicsService.GetCourseAsync) => service.GetCourseAsync(7),
                nameof(AcademicsService.GetLockPreviewAsync) => service.GetLockPreviewAsync(2),
                nameof(AcademicsService.GetTranscriptsAsync) => service.GetTranscriptsAsync(new TranscriptQueryDTO()),
                nameof(AcademicsService.GetTranscriptAsync) => service.GetTranscriptAsync(4),
                nameof(AcademicsService.AddSemesterAsync) => service.AddSemesterAsync(new SemesterDTO { AcademicYearId = 2, Term = 1 }),
                nameof(AcademicsService.AddCourseAsync) => service.AddCourseAsync(new CourseDTO { CourseCode = "PHL101", Title = "Logic" }),
                nameof(AcademicsService.EnrollAsync) => service.EnrollAsync(new EnrollDTO { CourseId = 7, YearLevelId = 3 }),
                nameof(AcademicsService.ReleaseTranscriptAsync) => service.ReleaseTranscriptAsync(new TranscriptReleaseDTO { SeminarianId = 4 }),
                nameof(AcademicsService.UpdateCourseAsync) => service.UpdateCourseAsync(new UpdateCourseDTO { Id = 7, CourseCode = "PHL101", Title = "Logic" }),
                nameof(AcademicsService.SaveGradesAsync) => service.SaveGradesAsync(new GradesDTO { CourseId = 7 }),
                nameof(AcademicsService.LockSemesterAsync) => service.LockSemesterAsync(new LockSemesterDTO { SemesterId = 2 }),
                _ => service.RemoveEnrollmentAsync(7, 4),
            };
        }

        [Theory]
        [MemberData(nameof(AllMethods))]
        public async Task Method_NoSeminaryEntered_Answers401AndTouchesNothing(string method)
        {
            var result = await Run(Service(new UserContextData { UserId = 41 }), method);

            Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode);
            Assert.Equal(ErrorMessages.UnAuthorized, result.StatusMessage);
            Assert.Empty(_repository.Calls);
        }

        [Theory]
        [MemberData(nameof(AllMethods))]
        public async Task Method_RepositoryThrows_Answers500(string method)
        {
            _repository.Throw = true;

            var result = await Run(Service(), method);

            Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
        }

        [Theory]
        [MemberData(nameof(Outcomes))]
        public async Task Change_Outcome_AnswersItsStatusAndMessage(string method, int outcome, int status, string message)
        {
            _repository.Outcome = outcome;

            var result = await Run(Service(), method);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Equal([method], _repository.Calls);
        }

        [Theory]
        [InlineData(nameof(AcademicsService.AddSemesterAsync), 9)]
        [InlineData(nameof(AcademicsService.AddCourseAsync), 7)]
        [InlineData(nameof(AcademicsService.EnrollAsync), 3)]
        public async Task Post_Created_ReturnsItsNumberAsData(string method, int outcome)
        {
            _repository.Outcome = outcome;

            var result = await Run(Service(), method);

            Assert.Equal(outcome, result.ResultData);
        }

        [Fact]
        public async Task SaveGradesAsync_Submit_AnswersSubmitted()
        {
            var result = await Service().SaveGradesAsync(new GradesDTO { CourseId = 7, Submit = true });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(SeminaryMessages.GradesSubmitted, result.StatusMessage);
        }

        [Theory]
        [InlineData(nameof(AcademicsService.GetLookupsAsync))]
        [InlineData(nameof(AcademicsService.GetCoursesAsync))]
        [InlineData(nameof(AcademicsService.GetLockPreviewAsync))]
        [InlineData(nameof(AcademicsService.GetTranscriptsAsync))]
        [InlineData(nameof(AcademicsService.GetCourseAsync))]
        [InlineData(nameof(AcademicsService.GetTranscriptAsync))]
        public async Task Read_Answers200WithItsMessage(string method)
        {
            var result = await Run(Service(), method);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.NotNull(result.ResultData);
        }

        [Theory]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-38, ErrorCodes.Forbidden, SeminaryMessages.NotYourCourse)]
        [InlineData(1, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task GetCourseAsync_Refused_AnswersWithoutData(int outcome, int status, string message)
        {
            _repository.Course = new CourseDetailResult { Result = outcome };

            var result = await Service().GetCourseAsync(7);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }

        [Theory]
        [InlineData(-6, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        [InlineData(-21, ErrorCodes.Forbidden, SeminaryMessages.AdminRequired)]
        [InlineData(1, ErrorCodes.NotFound, ErrorMessages.NoRecordFound)]
        public async Task GetTranscriptAsync_Refused_AnswersWithoutData(int outcome, int status, string message)
        {
            _repository.Transcript = new TranscriptResult { Result = outcome };

            var result = await Service().GetTranscriptAsync(4);

            Assert.Equal(status, result.StatusCode);
            Assert.Equal(message, result.StatusMessage);
            Assert.Null(result.ResultData);
        }
    }
}
