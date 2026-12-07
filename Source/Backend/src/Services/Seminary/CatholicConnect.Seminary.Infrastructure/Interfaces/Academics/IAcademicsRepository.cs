namespace CatholicConnect.Seminary.Infrastructure.Interfaces.Academics
{
    /// <summary>
    /// Data access of Academics (module 7; Seminary.usp_Academics_Manage, script 633): the lists, courses, grades, the semester lock and transcripts. The seminary and the caller always come
    /// from UserContextData; who may administer, grade and release is checked in SQL Server.
    /// </summary>
    public interface IAcademicsRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the lists of the Academics pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The semester picker, the course and enrollment forms and the grade lists.
        /// Request Flow: AcademicsService.GetLookupsAsync() -> IAcademicsRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The semesters, academic years, areas, Faculty, year levels and grade scale of the seminary; the seminarians only for the Administration group.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.One.
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        Task<AcademicsLookupsResult> GetLookupsAsync();

        /// <summary>
        /// Reads one page of the courses of a semester the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The courses list.
        /// Request Flow: AcademicsService.GetCoursesAsync() -> IAcademicsRepository.GetCoursesAsync() -> SQL Server.
        /// Validation Details: CourseQueryDTOValidator ran before the action.
        /// Business Logic: An Admin sees every course, a Faculty member his own; paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Two.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The semester, paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<CourseListResult>> GetCoursesAsync(CourseQueryDTO query);

        /// <summary>
        /// Reads one course with its enrolled seminarians and their grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The course page (grade entry).
        /// Request Flow: AcademicsService.GetCourseAsync() -> IAcademicsRepository.GetCourseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result -6 when not found, -38 when it is not the caller's course; the parts are read only when Result is 1.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Three.
        /// Response Details: The outcome and, when found, the course and its enrollments.
        /// </remarks>
        /// <param name="id">The course.</param>
        /// <returns>The outcome and the course.</returns>
        Task<CourseDetailResult> GetCourseAsync(int id);

        /// <summary>
        /// Reads the courses of a semester with missing grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The preview of Lock Semester.
        /// Request Flow: AcademicsService.GetLockPreviewAsync() -> IAcademicsRepository.GetLockPreviewAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: One row per course with at least one missing grade.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Four.
        /// Response Details: The courses and how many grades each misses.
        /// </remarks>
        /// <param name="semesterId">The semester.</param>
        /// <returns>The courses with missing grades.</returns>
        Task<List<MissingGradesResult>> GetLockPreviewAsync(int semesterId);

        /// <summary>
        /// Reads one page of the seminarians with their credits (Admin).
        /// </summary>
        /// <remarks>
        /// Purpose: The transcripts list.
        /// Request Flow: AcademicsService.GetTranscriptsAsync() -> IAcademicsRepository.GetTranscriptsAsync() -> SQL Server.
        /// Validation Details: TranscriptQueryDTOValidator ran before the action.
        /// Business Logic: Every seminarian not on the Minor Seminary Pathway, for an Admin only (otherwise empty); paged, searched and sorted in SQL Server.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Five.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        Task<PagedResult<TranscriptListResult>> GetTranscriptsAsync(TranscriptQueryDTO query);

        /// <summary>
        /// Reads the transcript of one seminarian (Admin).
        /// </summary>
        /// <remarks>
        /// Purpose: The transcript page.
        /// Request Flow: AcademicsService.GetTranscriptAsync() -> IAcademicsRepository.GetTranscriptAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Result -21 when the caller is not an Admin, -6 when not found; only locked results are on the transcript.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Six.
        /// Response Details: The outcome and, when found, the header, the lines and the releases.
        /// </remarks>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>The outcome and the transcript.</returns>
        Task<TranscriptResult> GetTranscriptAsync(int seminarianId);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sets up a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Up Semester (Administration group).
        /// Request Flow: AcademicsService.AddSemesterAsync() -> IAcademicsRepository.AddSemesterAsync() -> SQL Server.
        /// Validation Details: SemesterDTOValidator ran before the action.
        /// Business Logic: One semester per academic year and term.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Seven.
        /// Response Details: The new id, or -1, -6, -32.
        /// </remarks>
        /// <param name="input">The academic year, the term and the dates.</param>
        /// <returns>The new id, or a negative result code.</returns>
        Task<int> AddSemesterAsync(SemesterDTO input);

        /// <summary>
        /// Adds a course to a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Course (Administration group).
        /// Request Flow: AcademicsService.AddCourseAsync() -> IAcademicsRepository.AddCourseAsync() -> SQL Server.
        /// Validation Details: CourseDTOValidator ran before the action.
        /// Business Logic: The code is unique in the semester; the semester must not be locked.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Eight with Id 0.
        /// Response Details: The new id, or -1, -6, -32, -33.
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>The new id, or a negative result code.</returns>
        Task<int> AddCourseAsync(CourseDTO input);

        /// <summary>
        /// Enrolls seminarians in a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Enroll Seminarians (Administration group).
        /// Request Flow: AcademicsService.EnrollAsync() -> IAcademicsRepository.EnrollAsync() -> SQL Server.
        /// Validation Details: EnrollDTOValidator ran before the action.
        /// Business Logic: Everyone in formation of the year level, or the picked seminarians; a seminarian already enrolled is skipped.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Nine.
        /// Response Details: The number enrolled, or -6, -32, -33, -39.
        /// </remarks>
        /// <param name="input">The course and who to enroll.</param>
        /// <returns>The number enrolled, or a negative result code.</returns>
        Task<int> EnrollAsync(EnrollDTO input);

        /// <summary>
        /// Records the release of a transcript to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release Transcript (Admin).
        /// Request Flow: AcademicsService.ReleaseTranscriptAsync() -> IAcademicsRepository.ReleaseTranscriptAsync() -> SQL Server.
        /// Validation Details: TranscriptReleaseDTOValidator ran before the action.
        /// Business Logic: Needs a signed consent form; the seminarian is notified.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Thirteen.
        /// Response Details: 1, or -6, -21, -37.
        /// </remarks>
        /// <param name="input">The seminarian, the academic year and the note.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> ReleaseTranscriptAsync(TranscriptReleaseDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Course (Administration group).
        /// Request Flow: AcademicsService.UpdateCourseAsync() -> IAcademicsRepository.UpdateCourseAsync() -> SQL Server.
        /// Validation Details: UpdateCourseDTOValidator ran before the action.
        /// Business Logic: The code is unique in the semester; the grading mode is kept once a grade is entered.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Eight with the course id.
        /// Response Details: The course id, or -1, -6, -32, -33.
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>The course id, or a negative result code.</returns>
        Task<int> UpdateCourseAsync(UpdateCourseDTO input);

        /// <summary>
        /// Saves, or saves and submits, the grades of a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Grades and Submit Grades (the course's Faculty member or an Admin).
        /// Request Flow: AcademicsService.SaveGradesAsync() -> IAcademicsRepository.SaveGradesAsync() -> SQL Server.
        /// Validation Details: GradesDTOValidator ran before the action.
        /// Business Logic: Each grade must fit the course's grading mode and the seminary's scale; a submit needs every grade; an Open semester becomes Grading.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Eleven.
        /// Response Details: 1, or -6, -33, -35, -36, -38.
        /// </remarks>
        /// <param name="input">The course, the grades and whether to submit.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> SaveGradesAsync(GradesDTO input);

        /// <summary>
        /// Locks a semester and totals the credits.
        /// </summary>
        /// <remarks>
        /// Purpose: Lock Semester (Administration group).
        /// Request Flow: AcademicsService.LockSemesterAsync() -> IAcademicsRepository.LockSemesterAsync() -> SQL Server.
        /// Validation Details: LockSemesterDTOValidator ran before the action.
        /// Business Logic: Missing grades block the lock unless marked Incomplete; a passing grade or Pass earns the course's credit hours.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Twelve.
        /// Response Details: 1, or -6, -32, -33, -35.
        /// </remarks>
        /// <param name="input">The semester and whether to mark missing grades Incomplete.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> LockSemesterAsync(LockSemesterDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a seminarian from a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove Enrollment (Administration group).
        /// Request Flow: AcademicsService.RemoveEnrollmentAsync() -> IAcademicsRepository.RemoveEnrollmentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Only while the semester is not locked.
        /// Repository Interaction: StoredProcedure.AcademicsManage, ActionId DefaultNumber.Ten.
        /// Response Details: 1, or -6, -32, -33.
        /// </remarks>
        /// <param name="courseId">The course.</param>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>1, or a negative result code.</returns>
        Task<int> RemoveEnrollmentAsync(int courseId, int seminarianId);

        #endregion DELETE Methods
    }
}
