namespace CatholicConnect.Seminary.API.Tests.Fakes
{
    /// <summary>
    /// Hand-written fake of IAcademicsService for the controller tests: every call is recorded with its argument and answers the configured ResultArgs.
    /// </summary>
    public sealed class FakeAcademicsService: IAcademicsService
    {
        /// <summary>Gets or sets the answer of every call (200 by default).</summary>
        public ResultArgs Answer { get; set; } = new() { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.Success };

        /// <summary>Gets the calls in order: the method name and its argument.</summary>
        public List<(string Method, object? Argument)> Calls { get; } = [];

        /// <summary>Records a call.</summary>
        /// <param name="method">The method.</param>
        /// <param name="argument">The argument, or null.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> Record(string method, object? argument)
        {
            Calls.Add((method, argument));
            return Task.FromResult(Answer);
        }

        /// <summary>Records GetLookupsAsync.</summary>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLookupsAsync()
        {
            return Record(nameof(GetLookupsAsync), null);
        }

        /// <summary>Records GetCoursesAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCoursesAsync(CourseQueryDTO query)
        {
            return Record(nameof(GetCoursesAsync), query);
        }

        /// <summary>Records GetCourseAsync.</summary>
        /// <param name="id">The course.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetCourseAsync(int id)
        {
            return Record(nameof(GetCourseAsync), id);
        }

        /// <summary>Records GetLockPreviewAsync.</summary>
        /// <param name="semesterId">The semester.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetLockPreviewAsync(int semesterId)
        {
            return Record(nameof(GetLockPreviewAsync), semesterId);
        }

        /// <summary>Records GetTranscriptsAsync.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTranscriptsAsync(TranscriptQueryDTO query)
        {
            return Record(nameof(GetTranscriptsAsync), query);
        }

        /// <summary>Records GetTranscriptAsync.</summary>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetTranscriptAsync(int seminarianId)
        {
            return Record(nameof(GetTranscriptAsync), seminarianId);
        }

        /// <summary>Records AddSemesterAsync.</summary>
        /// <param name="input">The semester.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddSemesterAsync(SemesterDTO input)
        {
            return Record(nameof(AddSemesterAsync), input);
        }

        /// <summary>Records AddCourseAsync.</summary>
        /// <param name="input">The course.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddCourseAsync(CourseDTO input)
        {
            return Record(nameof(AddCourseAsync), input);
        }

        /// <summary>Records EnrollAsync.</summary>
        /// <param name="input">The enrollment.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> EnrollAsync(EnrollDTO input)
        {
            return Record(nameof(EnrollAsync), input);
        }

        /// <summary>Records ReleaseTranscriptAsync.</summary>
        /// <param name="input">The release.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> ReleaseTranscriptAsync(TranscriptReleaseDTO input)
        {
            return Record(nameof(ReleaseTranscriptAsync), input);
        }

        /// <summary>Records UpdateCourseAsync.</summary>
        /// <param name="input">The course.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateCourseAsync(UpdateCourseDTO input)
        {
            return Record(nameof(UpdateCourseAsync), input);
        }

        /// <summary>Records SaveGradesAsync.</summary>
        /// <param name="input">The grades.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> SaveGradesAsync(GradesDTO input)
        {
            return Record(nameof(SaveGradesAsync), input);
        }

        /// <summary>Records LockSemesterAsync.</summary>
        /// <param name="input">The lock.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> LockSemesterAsync(LockSemesterDTO input)
        {
            return Record(nameof(LockSemesterAsync), input);
        }

        /// <summary>Records RemoveEnrollmentAsync with the two ids as a tuple.</summary>
        /// <param name="courseId">The course.</param>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> RemoveEnrollmentAsync(int courseId, int seminarianId)
        {
            return Record(nameof(RemoveEnrollmentAsync), (courseId, seminarianId));
        }
    }
}
