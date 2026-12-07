namespace CatholicConnect.Seminary.API.Tests.Controllers.Academics
{
    /// <summary>
    /// Tests for <see cref="AcademicsController"/>: the class needs a token and the right on Academics; semesters, courses, enrollment and the lock also need the Administration group, while
    /// the reads, the grades and the transcript release (checked in the database) need none; each action calls its service method once with the bound value and the status of the ResultArgs
    /// becomes the HTTP answer.
    /// </summary>
    public class AcademicsControllerTests
    {
        private readonly FakeAcademicsService _service = new();

        private AcademicsController Controller()
        {
            return new AcademicsController(_service) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        }

        private static int? StatusOf(IActionResult result)
        {
            return result is IStatusCodeActionResult status ? status.StatusCode : null;
        }

        [Fact]
        public void Class_NeedsATokenAndTheRightOnAcademics()
        {
            ControllerAccess.AssertClassAccess(typeof(AcademicsController), SeminaryFeature.Academics);
        }

        [Theory]
        [InlineData(nameof(AcademicsController.AddSemester))]
        [InlineData(nameof(AcademicsController.AddCourse))]
        [InlineData(nameof(AcademicsController.UpdateCourse))]
        [InlineData(nameof(AcademicsController.EnrollSeminarians))]
        [InlineData(nameof(AcademicsController.RemoveEnrollment))]
        [InlineData(nameof(AcademicsController.LockSemester))]
        public void Setup_NeedsAdministration(string action)
        {
            Assert.Equal(PermissionGroup.Administration, ControllerAccess.GroupOf(typeof(AcademicsController), action));
        }

        [Theory]
        [InlineData(nameof(AcademicsController.GetAcademicLookups))]
        [InlineData(nameof(AcademicsController.GetCourses))]
        [InlineData(nameof(AcademicsController.GetCourse))]
        [InlineData(nameof(AcademicsController.GetLockPreview))]
        [InlineData(nameof(AcademicsController.GetTranscripts))]
        [InlineData(nameof(AcademicsController.GetTranscript))]
        [InlineData(nameof(AcademicsController.SaveGrades))]
        [InlineData(nameof(AcademicsController.ReleaseTranscript))]
        public void ReadOrRoleCheckedInTheDatabase_NeedsNoGroup(string action)
        {
            Assert.Equal(PermissionGroup.None, ControllerAccess.GroupOf(typeof(AcademicsController), action));
        }

        [Fact]
        public async Task Actions_CallTheirServiceMethods()
        {
            var controller = Controller();
            var courses = new CourseQueryDTO();
            var transcripts = new TranscriptQueryDTO();
            var semester = new SemesterDTO();
            var course = new CourseDTO();
            var enroll = new EnrollDTO();
            var release = new TranscriptReleaseDTO();
            var update = new UpdateCourseDTO();
            var grades = new GradesDTO();
            var lockInput = new LockSemesterDTO();

            await controller.GetAcademicLookups();
            await controller.GetCourses(courses);
            await controller.GetCourse(7);
            await controller.GetLockPreview(2);
            await controller.GetTranscripts(transcripts);
            await controller.GetTranscript(4);
            await controller.AddSemester(semester);
            await controller.AddCourse(course);
            await controller.EnrollSeminarians(enroll);
            await controller.ReleaseTranscript(release);
            await controller.UpdateCourse(update);
            await controller.SaveGrades(grades);
            await controller.LockSemester(lockInput);
            await controller.RemoveEnrollment(7, 4);

            Assert.Equal(
            [
                (nameof(IAcademicsService.GetLookupsAsync), null),
                (nameof(IAcademicsService.GetCoursesAsync), (object?)courses),
                (nameof(IAcademicsService.GetCourseAsync), 7),
                (nameof(IAcademicsService.GetLockPreviewAsync), 2),
                (nameof(IAcademicsService.GetTranscriptsAsync), transcripts),
                (nameof(IAcademicsService.GetTranscriptAsync), 4),
                (nameof(IAcademicsService.AddSemesterAsync), semester),
                (nameof(IAcademicsService.AddCourseAsync), course),
                (nameof(IAcademicsService.EnrollAsync), enroll),
                (nameof(IAcademicsService.ReleaseTranscriptAsync), release),
                (nameof(IAcademicsService.UpdateCourseAsync), update),
                (nameof(IAcademicsService.SaveGradesAsync), grades),
                (nameof(IAcademicsService.LockSemesterAsync), lockInput),
                (nameof(IAcademicsService.RemoveEnrollmentAsync), (7, 4)),
            ], _service.Calls);
        }

        [Fact]
        public async Task AddCourse_Duplicate_Returns409()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Conflict, StatusMessage = SeminaryMessages.CourseCodeExists };

            var result = await Controller().AddCourse(new CourseDTO());

            Assert.Equal(StatusCodes.Status409Conflict, StatusOf(result));
        }

        [Fact]
        public async Task SaveGrades_NotYourCourse_Returns403()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.Forbidden, StatusMessage = SeminaryMessages.NotYourCourse };

            var result = await Controller().SaveGrades(new GradesDTO { CourseId = 7 });

            Assert.Equal(StatusCodes.Status403Forbidden, StatusOf(result));
        }

        [Fact]
        public async Task LockSemester_GradesMissing_Returns422()
        {
            _service.Answer = new ResultArgs { StatusCode = ErrorCodes.UnprocessableEntity, StatusMessage = SeminaryMessages.GradesMissing };

            var result = await Controller().LockSemester(new LockSemesterDTO { SemesterId = 2 });

            Assert.Equal(StatusCodes.Status422UnprocessableEntity, StatusOf(result));
        }
    }
}
