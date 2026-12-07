namespace CatholicConnect.Seminary.Application.Services.Academics
{
    /// <summary>
    /// Business-logic implementation of IAcademicsService for the Seminary microservice (Academics).
    /// Service Responsibility:
    /// - Refuses a caller without an entered seminary, maps the procedure outcomes to catalog messages with explicit status codes (AcademicsStatusMap) and logs failures.
    /// </summary>
    public class AcademicsService(IAcademicsRepository repository, UserContextData userContext, ILogger<AcademicsService> logger): IAcademicsService
    {
        #region GET Methods

        /// <summary>
        /// Returns the lists of the Academics pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The semester picker, the course and enrollment forms and the grade lists.
        /// Request Flow: AcademicsController.GetAcademicLookups() -> AcademicsService.GetLookupsAsync() -> IAcademicsRepository.GetLookupsAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IAcademicsRepository.GetLookupsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and an AcademicsLookupsResult; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <returns>ResultArgs containing the lists.</returns>
        public async Task<ResultArgs> GetLookupsAsync()
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetLookupsAsync();
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(GetLookupsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the courses of a semester the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The courses list.
        /// Request Flow: AcademicsController.GetCourses() -> AcademicsService.GetCoursesAsync() -> IAcademicsRepository.GetCoursesAsync().
        /// Validation Details: CourseQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given; who sees which course is decided in SQL Server.
        /// Repository Interaction: Calls IAcademicsRepository.GetCoursesAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The semester, paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetCoursesAsync(CourseQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetCoursesAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(GetCoursesAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one course with its enrolled seminarians and their grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The course page (grade entry).
        /// Request Flow: AcademicsController.GetCourse() -> AcademicsService.GetCourseAsync() -> IAcademicsRepository.GetCourseAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Result 1 with a course answers it; -6 (or no course row) NotFound; -38 Forbidden "You Can Open Only Your Own Courses.".
        /// Repository Interaction: Calls IAcademicsRepository.GetCourseAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a CourseDetailResult; Forbidden; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The course.</param>
        /// <returns>ResultArgs containing the course.</returns>
        public async Task<ResultArgs> GetCourseAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var detail = await repository.GetCourseAsync(id);
                if (detail.Result == AcademicsLimits.ResultFound && detail.Course is not null)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = detail;
                }
                else
                {
                    (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(detail.Result == AcademicsLimits.ResultFound ? AdmissionLimits.ResultNotFound : detail.Result, (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), null);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(GetCourseAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the courses of a semester with missing grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The preview of Lock Semester.
        /// Request Flow: AcademicsController.GetLockPreview() -> AcademicsService.GetLockPreviewAsync() -> IAcademicsRepository.GetLockPreviewAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: Calls IAcademicsRepository.GetLockPreviewAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the courses; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="semesterId">The semester.</param>
        /// <returns>ResultArgs containing the courses.</returns>
        public async Task<ResultArgs> GetLockPreviewAsync(int semesterId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetLockPreviewAsync(semesterId);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(GetLockPreviewAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the seminarians with their credits.
        /// </summary>
        /// <remarks>
        /// Purpose: The transcripts list (Admin; empty for anyone else).
        /// Request Flow: AcademicsController.GetTranscripts() -> AcademicsService.GetTranscriptsAsync() -> IAcademicsRepository.GetTranscriptsAsync().
        /// Validation Details: TranscriptQueryDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls IAcademicsRepository.GetTranscriptsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetTranscriptsAsync(TranscriptQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                result.ResultData = await repository.GetTranscriptsAsync(query);
                result.StatusCode = ErrorCodes.Success;
                result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(GetTranscriptsAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the transcript of one seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: The transcript page (Admin).
        /// Request Flow: AcademicsController.GetTranscript() -> AcademicsService.GetTranscriptAsync() -> IAcademicsRepository.GetTranscriptAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: Result 1 with a header answers it; -6 (or no header) NotFound; -21 Forbidden "Only An Admin Can Do This.".
        /// Repository Interaction: Calls IAcademicsRepository.GetTranscriptAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and a TranscriptResult; Forbidden; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>ResultArgs containing the transcript.</returns>
        public async Task<ResultArgs> GetTranscriptAsync(int seminarianId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                var transcript = await repository.GetTranscriptAsync(seminarianId);
                if (transcript.Result == AcademicsLimits.ResultFound && transcript.Header is not null)
                {
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    result.ResultData = transcript;
                }
                else
                {
                    (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(transcript.Result == AcademicsLimits.ResultFound ? AdmissionLimits.ResultNotFound : transcript.Result, (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully), null);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(GetTranscriptAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sets up a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Up Semester (Administration group, checked by FeatureAccessFilter and again in SQL Server).
        /// Request Flow: AcademicsController.AddSemester() -> AcademicsService.AddSemesterAsync() -> IAcademicsRepository.AddSemesterAsync().
        /// Validation Details: SemesterDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); -1 Conflict "This Semester Is Already Set Up."; -6 and -32 are refusals.
        /// Repository Interaction: Calls IAcademicsRepository.AddSemesterAsync().
        /// Response Details: Created with "Saved Successfully."; Conflict; Forbidden; NotFound; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The academic year, the term and the dates.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddSemesterAsync(SemesterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.AddSemesterAsync(input);
                (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(outcome, (ErrorCodes.Created, ErrorMessages.SavedSuccessfully), SeminaryMessages.SemesterExists);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(AddSemesterAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds a course to a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Course (Administration group).
        /// Request Flow: AcademicsController.AddCourse() -> AcademicsService.AddCourseAsync() -> IAcademicsRepository.AddCourseAsync().
        /// Validation Details: CourseDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the new id (returned as the data); -1 Conflict "This Course Code Is Already In The Semester."; -6, -32 and -33 are refusals.
        /// Repository Interaction: Calls IAcademicsRepository.AddCourseAsync().
        /// Response Details: Created with "Saved Successfully."; Conflict; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> AddCourseAsync(CourseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.AddCourseAsync(input);
                (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(outcome, (ErrorCodes.Created, ErrorMessages.SavedSuccessfully), SeminaryMessages.CourseCodeExists);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(AddCourseAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Enrolls seminarians in a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Enroll Seminarians (Administration group).
        /// Request Flow: AcademicsController.EnrollSeminarians() -> AcademicsService.EnrollAsync() -> IAcademicsRepository.EnrollAsync().
        /// Validation Details: EnrollDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the number enrolled (returned as the data); -6, -32, -33 and -39 are refusals.
        /// Repository Interaction: Calls IAcademicsRepository.EnrollAsync().
        /// Response Details: Created with "Enrolled Successfully."; Conflict; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The course and who to enroll.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> EnrollAsync(EnrollDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                int outcome = await repository.EnrollAsync(input);
                (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(outcome, (ErrorCodes.Created, SeminaryMessages.Enrolled), null);
                result.ResultData = outcome > 0 ? outcome : null;
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(EnrollAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Releases a transcript to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release Transcript (Admin; checked in SQL Server).
        /// Request Flow: AcademicsController.ReleaseTranscript() -> AcademicsService.ReleaseTranscriptAsync() -> IAcademicsRepository.ReleaseTranscriptAsync().
        /// Validation Details: TranscriptReleaseDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the release (the seminarian is notified); -6, -21 and -37 are refusals.
        /// Repository Interaction: Calls IAcademicsRepository.ReleaseTranscriptAsync().
        /// Response Details: Created with "Transcript Released To The Sponsor."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The seminarian, the academic year and the note.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> ReleaseTranscriptAsync(TranscriptReleaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(await repository.ReleaseTranscriptAsync(input), (ErrorCodes.Created, SeminaryMessages.TranscriptReleased), null);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(ReleaseTranscriptAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Course (Administration group).
        /// Request Flow: AcademicsController.UpdateCourse() -> AcademicsService.UpdateCourseAsync() -> IAcademicsRepository.UpdateCourseAsync().
        /// Validation Details: UpdateCourseDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: A positive outcome is the update; -1 Conflict "This Course Code Is Already In The Semester."; -6, -32 and -33 are refusals.
        /// Repository Interaction: Calls IAcademicsRepository.UpdateCourseAsync().
        /// Response Details: Success with "Updated Successfully."; Conflict; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateCourseAsync(UpdateCourseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(await repository.UpdateCourseAsync(input), (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), SeminaryMessages.CourseCodeExists);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(UpdateCourseAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Saves, or saves and submits, the grades of a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Grades and Submit Grades (the course's Faculty member or an Admin; checked in SQL Server).
        /// Request Flow: AcademicsController.SaveGrades() -> AcademicsService.SaveGradesAsync() -> IAcademicsRepository.SaveGradesAsync().
        /// Validation Details: GradesDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the save; -6, -33, -35, -36 and -38 are refusals.
        /// Repository Interaction: Calls IAcademicsRepository.SaveGradesAsync().
        /// Response Details: Success with "Updated Successfully." (save) or "Grades Submitted Successfully." (submit); Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The course, the grades and whether to submit.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> SaveGradesAsync(GradesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(await repository.SaveGradesAsync(input), (ErrorCodes.Success, input.Submit ? SeminaryMessages.GradesSubmitted : ErrorMessages.UpdatedSuccessfully), null);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(SaveGradesAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Locks a semester and totals the credits.
        /// </summary>
        /// <remarks>
        /// Purpose: Lock Semester (Administration group).
        /// Request Flow: AcademicsController.LockSemester() -> AcademicsService.LockSemesterAsync() -> IAcademicsRepository.LockSemesterAsync().
        /// Validation Details: LockSemesterDTOValidator ran before the action; the caller must have entered a seminary.
        /// Business Logic: 1 is the lock; -6, -32, -33 and -35 are refusals.
        /// Repository Interaction: Calls IAcademicsRepository.LockSemesterAsync().
        /// Response Details: Success with "Semester Locked. Credits Are Totalled."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The semester and whether to mark missing grades Incomplete.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> LockSemesterAsync(LockSemesterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(await repository.LockSemesterAsync(input), (ErrorCodes.Success, SeminaryMessages.SemesterLocked), null);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(LockSemesterAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a seminarian from a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove Enrollment (Administration group).
        /// Request Flow: AcademicsController.RemoveEnrollment() -> AcademicsService.RemoveEnrollmentAsync() -> IAcademicsRepository.RemoveEnrollmentAsync().
        /// Validation Details: The caller must have entered a seminary.
        /// Business Logic: 1 is the removal; -6, -32 and -33 are refusals.
        /// Repository Interaction: Calls IAcademicsRepository.RemoveEnrollmentAsync().
        /// Response Details: Success with "Deleted Successfully."; Forbidden; NotFound; UnprocessableEntity; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="courseId">The course.</param>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> RemoveEnrollmentAsync(int courseId, int seminarianId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0 || userContext.SeminaryId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                    return result;
                }

                (result.StatusCode, result.StatusMessage) = AcademicsStatusMap.Describe(await repository.RemoveEnrollmentAsync(courseId, seminarianId), (ErrorCodes.Success, ErrorMessages.DeleteSuccess), null);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, SeminaryLogMessages.AcademicsFailed, nameof(RemoveEnrollmentAsync), userContext.UserId, userContext.SeminaryId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods
    }
}
