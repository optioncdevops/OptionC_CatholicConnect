namespace CatholicConnect.Seminary.API.Controllers.Academics
{
    /// <summary>
    /// API controller of Academics (feature 6; URD 5.5, 7.7): semesters, courses, enrollment, grades, the semester lock and transcripts. Every action needs a Seminary Portal token with an
    /// entered seminary and the right on the feature; setting up semesters and courses, enrollment and the lock also need the Administration group. Who may grade a course (its Faculty member
    /// or an Admin) and the Admin-only transcripts are checked in the database.
    /// Service Responsibility:
    /// - IAcademicsService applies the rules and returns ResultArgs; the seminary and the caller are always the ones of the token.
    /// </summary>
    [Authorize]
    [FeatureAccess(SeminaryFeature.Academics)]
    [ApiExplorerSettings(GroupName = SwaggerModuleDoc.Seminary)]
    [SwaggerTag(SeminarySwaggerOperationDocs.Academics.ControllerDescription)]
    public class AcademicsController(IAcademicsService service): BaseController
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the Academics pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The semester picker, the course and enrollment forms and the grade lists.
        /// Request Flow: Client API GET -> AcademicsController.GetAcademicLookups() -> IAcademicsService.GetLookupsAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Academics.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.GetLookupsAsync().
        /// Response Details: Standard ResultArgs holding an AcademicsLookupsResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <returns>The lists.</returns>
        /// <response code="200">The lists.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetAcademicLookups)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.GetAcademicLookupsSummary, Description = SeminarySwaggerOperationDocs.Academics.GetAcademicLookupsDescription)]
        public async Task<IActionResult> GetAcademicLookups()
        {
            return ApiResultArgs(await service.GetLookupsAsync(), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the courses of a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: The courses list (server-side paging, search and sort).
        /// Request Flow: Client API GET -> AcademicsController.GetCourses() -> IAcademicsService.GetCoursesAsync() -> Database.
        /// Validation Details: CourseQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Academics.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.GetCoursesAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of CourseListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The semester, paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page.</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetCourses)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.GetCoursesSummary, Description = SeminarySwaggerOperationDocs.Academics.GetCoursesDescription)]
        public async Task<IActionResult> GetCourses([FromQuery] CourseQueryDTO query)
        {
            return ApiResultArgs(await service.GetCoursesAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one course with its grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The course page (grade entry).
        /// Request Flow: Client API GET -> AcademicsController.GetCourse() -> IAcademicsService.GetCourseAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Academics; the caller's course is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.GetCourseAsync().
        /// Response Details: Standard ResultArgs holding a CourseDetailResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="id">The course.</param>
        /// <returns>The course.</returns>
        /// <response code="200">The course.</response>
        /// <response code="403">No right on the feature, or not the caller's course.</response>
        /// <response code="404">Not a course of the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetCourse)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.GetCourseSummary, Description = SeminarySwaggerOperationDocs.Academics.GetCourseDescription)]
        public async Task<IActionResult> GetCourse(int id)
        {
            return ApiResultArgs(await service.GetCourseAsync(id), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the courses of a semester with missing grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The preview of Lock Semester.
        /// Request Flow: Client API GET -> AcademicsController.GetLockPreview() -> IAcademicsService.GetLockPreviewAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Academics.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.GetLockPreviewAsync().
        /// Response Details: Standard ResultArgs holding the list of MissingGradesResult with status 200, or 401, 403, 500.
        /// </remarks>
        /// <param name="semesterId">The semester.</param>
        /// <returns>The courses with missing grades.</returns>
        /// <response code="200">The courses.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetLockPreview)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.GetLockPreviewSummary, Description = SeminarySwaggerOperationDocs.Academics.GetLockPreviewDescription)]
        public async Task<IActionResult> GetLockPreview(int semesterId)
        {
            return ApiResultArgs(await service.GetLockPreviewAsync(semesterId), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns one page of the transcripts.
        /// </summary>
        /// <remarks>
        /// Purpose: The transcripts list (Admin).
        /// Request Flow: Client API GET -> AcademicsController.GetTranscripts() -> IAcademicsService.GetTranscriptsAsync() -> Database.
        /// Validation Details: TranscriptQueryDTOValidator runs before the action; FeatureAccessFilter checks the right on Academics.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.GetTranscriptsAsync().
        /// Response Details: Standard ResultArgs holding a PagedResult of TranscriptListResult with status 200, or 400, 401, 403, 500.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page and the total count.</returns>
        /// <response code="200">The page (empty for a caller who is not an Admin).</response>
        /// <response code="400">The query values are invalid.</response>
        /// <response code="403">No right on the feature.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetTranscripts)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.GetTranscriptsSummary, Description = SeminarySwaggerOperationDocs.Academics.GetTranscriptsDescription)]
        public async Task<IActionResult> GetTranscripts([FromQuery] TranscriptQueryDTO query)
        {
            return ApiResultArgs(await service.GetTranscriptsAsync(query), APIHttpType.HttpGet);
        }

        /// <summary>
        /// Returns the transcript of one seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: The transcript page (Admin).
        /// Request Flow: Client API GET -> AcademicsController.GetTranscript() -> IAcademicsService.GetTranscriptAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks the right on Academics; the Admin role is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.GetTranscriptAsync().
        /// Response Details: Standard ResultArgs holding a TranscriptResult with status 200, or 401, 403, 404, 500.
        /// </remarks>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>The transcript.</returns>
        /// <response code="200">The transcript.</response>
        /// <response code="403">No right on the feature, or not an Admin.</response>
        /// <response code="404">Not a seminarian of the seminary.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpGet]
        [ActionName(ApiActionName.Seminary.GetTranscript)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.GetTranscriptSummary, Description = SeminarySwaggerOperationDocs.Academics.GetTranscriptDescription)]
        public async Task<IActionResult> GetTranscript(int seminarianId)
        {
            return ApiResultArgs(await service.GetTranscriptAsync(seminarianId), APIHttpType.HttpGet);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sets up a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Up Semester.
        /// Request Flow: Client API POST -> AcademicsController.AddSemester() -> IAcademicsService.AddSemesterAsync() -> Database.
        /// Validation Details: SemesterDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Academics and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.AddSemesterAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 500.
        /// </remarks>
        /// <param name="input">The academic year, the term and the dates.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The semester was set up.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">The academic year is not of the seminary.</response>
        /// <response code="409">The term is already set up.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Academics, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.AddSemester)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.AddSemesterSummary, Description = SeminarySwaggerOperationDocs.Academics.AddSemesterDescription)]
        public async Task<IActionResult> AddSemester([FromBody] SemesterDTO input)
        {
            return ApiResultArgs(await service.AddSemesterAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Adds a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Course.
        /// Request Flow: Client API POST -> AcademicsController.AddCourse() -> IAcademicsService.AddCourseAsync() -> Database.
        /// Validation Details: CourseDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Academics and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.AddCourseAsync().
        /// Response Details: Standard ResultArgs holding the new id with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The course was added.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">The semester, area or Faculty member is not of the seminary.</response>
        /// <response code="409">The code is already in the semester.</response>
        /// <response code="422">The semester is locked.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Academics, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.AddCourse)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.AddCourseSummary, Description = SeminarySwaggerOperationDocs.Academics.AddCourseDescription)]
        public async Task<IActionResult> AddCourse([FromBody] CourseDTO input)
        {
            return ApiResultArgs(await service.AddCourseAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Enrolls seminarians in a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Enroll Seminarians.
        /// Request Flow: Client API POST -> AcademicsController.EnrollSeminarians() -> IAcademicsService.EnrollAsync() -> Database.
        /// Validation Details: EnrollDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Academics and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.EnrollAsync().
        /// Response Details: Standard ResultArgs holding the number enrolled with status 201, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The course and who to enroll.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The seminarians were enrolled.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a course of the seminary.</response>
        /// <response code="409">Everyone chosen is already enrolled.</response>
        /// <response code="422">The semester is locked.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [FeatureAccess(SeminaryFeature.Academics, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.EnrollSeminarians)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.EnrollSeminariansSummary, Description = SeminarySwaggerOperationDocs.Academics.EnrollSeminariansDescription)]
        public async Task<IActionResult> EnrollSeminarians([FromBody] EnrollDTO input)
        {
            return ApiResultArgs(await service.EnrollAsync(input), APIHttpType.HttpPost);
        }

        /// <summary>
        /// Releases a transcript to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release Transcript.
        /// Request Flow: Client API POST -> AcademicsController.ReleaseTranscript() -> IAcademicsService.ReleaseTranscriptAsync() -> Database.
        /// Validation Details: TranscriptReleaseDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Academics; the Admin role is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.ReleaseTranscriptAsync().
        /// Response Details: Standard ResultArgs with status 201, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The seminarian, the academic year and the note.</param>
        /// <returns>The outcome.</returns>
        /// <response code="201">The release was recorded.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, or not an Admin.</response>
        /// <response code="404">Not a seminarian of the seminary.</response>
        /// <response code="422">The consent form is not signed.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPost]
        [ActionName(ApiActionName.Seminary.ReleaseTranscript)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.ReleaseTranscriptSummary, Description = SeminarySwaggerOperationDocs.Academics.ReleaseTranscriptDescription)]
        public async Task<IActionResult> ReleaseTranscript([FromBody] TranscriptReleaseDTO input)
        {
            return ApiResultArgs(await service.ReleaseTranscriptAsync(input), APIHttpType.HttpPost);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Course.
        /// Request Flow: Client API PUT -> AcademicsController.UpdateCourse() -> IAcademicsService.UpdateCourseAsync() -> Database.
        /// Validation Details: UpdateCourseDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Academics and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.UpdateCourseAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 409, 422, 500.
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The course was changed.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a course of the seminary.</response>
        /// <response code="409">The code is already in the semester.</response>
        /// <response code="422">The semester is locked.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Academics, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.UpdateCourse)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.UpdateCourseSummary, Description = SeminarySwaggerOperationDocs.Academics.UpdateCourseDescription)]
        public async Task<IActionResult> UpdateCourse([FromBody] UpdateCourseDTO input)
        {
            return ApiResultArgs(await service.UpdateCourseAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Saves or submits the grades of a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Grades and Submit Grades.
        /// Request Flow: Client API PUT -> AcademicsController.SaveGrades() -> IAcademicsService.SaveGradesAsync() -> Database.
        /// Validation Details: GradesDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Academics; the course's Faculty member or an Admin is checked in the database.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.SaveGradesAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The course, the grades and whether to submit.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The grades were saved or submitted.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right, or not the caller's course.</response>
        /// <response code="404">Not a course of the seminary.</response>
        /// <response code="422">The semester is locked, a grade is missing or does not fit the course.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [ActionName(ApiActionName.Seminary.SaveGrades)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.SaveGradesSummary, Description = SeminarySwaggerOperationDocs.Academics.SaveGradesDescription)]
        public async Task<IActionResult> SaveGrades([FromBody] GradesDTO input)
        {
            return ApiResultArgs(await service.SaveGradesAsync(input), APIHttpType.HttpPut);
        }

        /// <summary>
        /// Locks a semester and totals the credits.
        /// </summary>
        /// <remarks>
        /// Purpose: Lock Semester.
        /// Request Flow: Client API PUT -> AcademicsController.LockSemester() -> IAcademicsService.LockSemesterAsync() -> Database.
        /// Validation Details: LockSemesterDTOValidator runs before the action; FeatureAccessFilter checks Read/Write on Academics and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.LockSemesterAsync().
        /// Response Details: Standard ResultArgs with status 200, or 400, 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="input">The semester and whether to mark missing grades Incomplete.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The semester was locked.</response>
        /// <response code="400">The form is invalid.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not a semester of the seminary.</response>
        /// <response code="422">Already locked, or grades are missing.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpPut]
        [FeatureAccess(SeminaryFeature.Academics, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.LockSemester)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.LockSemesterSummary, Description = SeminarySwaggerOperationDocs.Academics.LockSemesterDescription)]
        public async Task<IActionResult> LockSemester([FromBody] LockSemesterDTO input)
        {
            return ApiResultArgs(await service.LockSemesterAsync(input), APIHttpType.HttpPut);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a seminarian from a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove Enrollment.
        /// Request Flow: Client API DELETE -> AcademicsController.RemoveEnrollment() -> IAcademicsService.RemoveEnrollmentAsync() -> Database.
        /// Validation Details: FeatureAccessFilter checks Read/Write on Academics and the Administration group.
        /// Business Logic: None at the controller level; delegates to the service layer.
        /// Service Interaction: Calls IAcademicsService.RemoveEnrollmentAsync().
        /// Response Details: Standard ResultArgs with status 200, or 401, 403, 404, 422, 500.
        /// </remarks>
        /// <param name="courseId">The course.</param>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>The outcome.</returns>
        /// <response code="200">The seminarian was removed.</response>
        /// <response code="403">No Read/Write right or no Administration group.</response>
        /// <response code="404">Not an enrollment of the seminary.</response>
        /// <response code="422">The semester is locked.</response>
        /// <response code="500">Internal server error occurred.</response>
        [HttpDelete]
        [FeatureAccess(SeminaryFeature.Academics, Group = PermissionGroup.Administration)]
        [ActionName(ApiActionName.Seminary.RemoveEnrollment)]
        [SwaggerOperation(Summary = SeminarySwaggerOperationDocs.Academics.RemoveEnrollmentSummary, Description = SeminarySwaggerOperationDocs.Academics.RemoveEnrollmentDescription)]
        public async Task<IActionResult> RemoveEnrollment(int courseId, int seminarianId)
        {
            return ApiResultArgs(await service.RemoveEnrollmentAsync(courseId, seminarianId), APIHttpType.HttpDelete);
        }

        #endregion DELETE Methods
    }
}
