namespace CatholicConnect.Seminary.Application.Contracts.Academics
{
    /// <summary>
    /// Service contract of Academics (module 7; URD 5.5, 7.7): the lists, semesters, courses, enrollment, grades, the semester lock and transcripts. Every method answers ResultArgs with the
    /// API's message.
    /// </summary>
    public interface IAcademicsService
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the Academics pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The semester picker, the course and enrollment forms and the grade lists.
        /// Request Flow: AcademicsController.GetAcademicLookups() -> IAcademicsService.GetLookupsAsync() -> IAcademicsRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IAcademicsRepository.GetLookupsAsync().
        /// Response Details: Success with an AcademicsLookupsResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetLookupsAsync();

        /// <summary>
        /// Returns one page of the courses of a semester the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The courses list.
        /// Request Flow: AcademicsController.GetCourses() -> IAcademicsService.GetCoursesAsync() -> IAcademicsRepository.GetCoursesAsync().
        /// Validation Details: CourseQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IAcademicsRepository.GetCoursesAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The semester, paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetCoursesAsync(CourseQueryDTO query);

        /// <summary>
        /// Returns one course with its enrolled seminarians and their grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The course page (grade entry).
        /// Request Flow: AcademicsController.GetCourse() -> IAcademicsService.GetCourseAsync() -> IAcademicsRepository.GetCourseAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: -6 answers NotFound; -38 answers Forbidden.
        /// Service Interaction: Calls IAcademicsRepository.GetCourseAsync().
        /// Response Details: Success with a CourseDetailResult; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="id">The course.</param>
        /// <returns>ResultArgs containing the course.</returns>
        Task<ResultArgs> GetCourseAsync(int id);

        /// <summary>
        /// Returns the courses of a semester with missing grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The preview of Lock Semester.
        /// Request Flow: AcademicsController.GetLockPreview() -> IAcademicsService.GetLockPreviewAsync() -> IAcademicsRepository.GetLockPreviewAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Service Interaction: Calls IAcademicsRepository.GetLockPreviewAsync().
        /// Response Details: Success with the list of MissingGradesResult; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="semesterId">The semester.</param>
        /// <returns>ResultArgs containing the courses.</returns>
        Task<ResultArgs> GetLockPreviewAsync(int semesterId);

        /// <summary>
        /// Returns one page of the seminarians with their credits (Admin).
        /// </summary>
        /// <remarks>
        /// Purpose: The transcripts list.
        /// Request Flow: AcademicsController.GetTranscripts() -> IAcademicsService.GetTranscriptsAsync() -> IAcademicsRepository.GetTranscriptsAsync().
        /// Validation Details: TranscriptQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Read only; empty for a caller who is not an Admin.
        /// Service Interaction: Calls IAcademicsRepository.GetTranscriptsAsync().
        /// Response Details: Success with the page; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetTranscriptsAsync(TranscriptQueryDTO query);

        /// <summary>
        /// Returns the transcript of one seminarian (Admin).
        /// </summary>
        /// <remarks>
        /// Purpose: The transcript page.
        /// Request Flow: AcademicsController.GetTranscript() -> IAcademicsService.GetTranscriptAsync() -> IAcademicsRepository.GetTranscriptAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: -6 answers NotFound; -21 answers Forbidden.
        /// Service Interaction: Calls IAcademicsRepository.GetTranscriptAsync().
        /// Response Details: Success with a TranscriptResult; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>ResultArgs containing the transcript.</returns>
        Task<ResultArgs> GetTranscriptAsync(int seminarianId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sets up a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Up Semester (Administration group).
        /// Request Flow: AcademicsController.AddSemester() -> IAcademicsService.AddSemesterAsync() -> IAcademicsRepository.AddSemesterAsync().
        /// Validation Details: SemesterDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); -1 answers Conflict; the other outcomes map through AcademicsStatusMap.
        /// Service Interaction: Calls IAcademicsRepository.AddSemesterAsync().
        /// Response Details: Created "Saved Successfully."; Conflict; Forbidden; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The academic year, the term and the dates.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddSemesterAsync(SemesterDTO input);

        /// <summary>
        /// Adds a course to a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Course (Administration group).
        /// Request Flow: AcademicsController.AddCourse() -> IAcademicsService.AddCourseAsync() -> IAcademicsRepository.AddCourseAsync().
        /// Validation Details: CourseDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); -1 answers Conflict; the other outcomes map through AcademicsStatusMap.
        /// Service Interaction: Calls IAcademicsRepository.AddCourseAsync().
        /// Response Details: Created "Saved Successfully."; Conflict; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AddCourseAsync(CourseDTO input);

        /// <summary>
        /// Enrolls seminarians in a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Enroll Seminarians (Administration group).
        /// Request Flow: AcademicsController.EnrollSeminarians() -> IAcademicsService.EnrollAsync() -> IAcademicsRepository.EnrollAsync().
        /// Validation Details: EnrollDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the number enrolled (returned as the data); the negative outcomes map through AcademicsStatusMap.
        /// Service Interaction: Calls IAcademicsRepository.EnrollAsync().
        /// Response Details: Created "Enrolled Successfully."; Conflict; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The course and who to enroll.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> EnrollAsync(EnrollDTO input);

        /// <summary>
        /// Releases a transcript to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release Transcript (Admin).
        /// Request Flow: AcademicsController.ReleaseTranscript() -> IAcademicsService.ReleaseTranscriptAsync() -> IAcademicsRepository.ReleaseTranscriptAsync().
        /// Validation Details: TranscriptReleaseDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the release; the negative outcomes map through AcademicsStatusMap.
        /// Service Interaction: Calls IAcademicsRepository.ReleaseTranscriptAsync().
        /// Response Details: Created "Transcript Released To The Sponsor."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The seminarian, the academic year and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ReleaseTranscriptAsync(TranscriptReleaseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Course (Administration group).
        /// Request Flow: AcademicsController.UpdateCourse() -> IAcademicsService.UpdateCourseAsync() -> IAcademicsRepository.UpdateCourseAsync().
        /// Validation Details: UpdateCourseDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the update; -1 answers Conflict; the other outcomes map through AcademicsStatusMap.
        /// Service Interaction: Calls IAcademicsRepository.UpdateCourseAsync().
        /// Response Details: Success "Updated Successfully."; Conflict; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateCourseAsync(UpdateCourseDTO input);

        /// <summary>
        /// Saves, or saves and submits, the grades of a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Grades and Submit Grades (the course's Faculty member or an Admin).
        /// Request Flow: AcademicsController.SaveGrades() -> IAcademicsService.SaveGradesAsync() -> IAcademicsRepository.SaveGradesAsync().
        /// Validation Details: GradesDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the save; the negative outcomes map through AcademicsStatusMap.
        /// Service Interaction: Calls IAcademicsRepository.SaveGradesAsync().
        /// Response Details: Success "Updated Successfully." or "Grades Submitted Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The course, the grades and whether to submit.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SaveGradesAsync(GradesDTO input);

        /// <summary>
        /// Locks a semester and totals the credits.
        /// </summary>
        /// <remarks>
        /// Purpose: Lock Semester (Administration group).
        /// Request Flow: AcademicsController.LockSemester() -> IAcademicsService.LockSemesterAsync() -> IAcademicsRepository.LockSemesterAsync().
        /// Validation Details: LockSemesterDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the lock; the negative outcomes map through AcademicsStatusMap.
        /// Service Interaction: Calls IAcademicsRepository.LockSemesterAsync().
        /// Response Details: Success "Semester Locked. Credits Are Totalled."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The semester and whether to mark missing grades Incomplete.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> LockSemesterAsync(LockSemesterDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a seminarian from a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove Enrollment (Administration group).
        /// Request Flow: AcademicsController.RemoveEnrollment() -> IAcademicsService.RemoveEnrollmentAsync() -> IAcademicsRepository.RemoveEnrollmentAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: 1 is the removal; the negative outcomes map through AcademicsStatusMap.
        /// Service Interaction: Calls IAcademicsRepository.RemoveEnrollmentAsync().
        /// Response Details: Success "Deleted Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="courseId">The course.</param>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveEnrollmentAsync(int courseId, int seminarianId);

        #endregion DELETE Methods
    }
}
