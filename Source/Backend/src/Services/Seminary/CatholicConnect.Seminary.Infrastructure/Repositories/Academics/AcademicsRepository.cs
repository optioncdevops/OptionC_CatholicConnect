namespace CatholicConnect.Seminary.Infrastructure.Repositories.Academics
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IAcademicsRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_Academics_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class AcademicsRepository(IDapperHandler dapperHandler, UserContextData userContext): IAcademicsRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the lists of the Academics pages and what the caller may do.
        /// </summary>
        /// <remarks>
        /// Purpose: The semester picker, the course and enrollment forms and the grade lists.
        /// Request Flow: AcademicsService.GetLookupsAsync() -> AcademicsRepository.GetLookupsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The caller and the seminary come from the token.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync (eight result sets).
        /// Response Details: The lists.
        /// </remarks>
        /// <returns>The lists.</returns>
        public async Task<AcademicsLookupsResult> GetLookupsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AcademicsManage, parameters, async grid => new AcademicsLookupsResult { Caller = await grid.ReadSingleAsync<AcademicsCallerResult>(), Semesters = [.. await grid.ReadAsync<SemesterResult>()], AcademicYears = [.. await grid.ReadAsync<AcademicYearOptionResult>()], Areas = [.. await grid.ReadAsync<AreaOptionResult>()], Faculty = [.. await grid.ReadAsync<AdmissionOptionResult>()], YearLevels = [.. await grid.ReadAsync<YearLevelOptionResult>()], Grades = [.. await grid.ReadAsync<GradeOptionResult>()], Seminarians = [.. await grid.ReadAsync<SeminarianOptionResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the courses of a semester the caller sees.
        /// </summary>
        /// <remarks>
        /// Purpose: The courses list.
        /// Request Flow: AcademicsService.GetCoursesAsync() -> AcademicsRepository.GetCoursesAsync() -> SQL Server.
        /// Validation Details: CourseQueryDTOValidator ran before the action.
        /// Business Logic: The caller and the seminary come from the token; the page values are passed as given.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Two through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The semester, paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<CourseListResult>> GetCoursesAsync(CourseQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Academics.SemesterId, query.SemesterId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AcademicsManage, parameters, async grid => new PagedResult<CourseListResult> { Items = [.. await grid.ReadAsync<CourseListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one course with its enrolled seminarians and their grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The course page (grade entry).
        /// Request Flow: AcademicsService.GetCourseAsync() -> AcademicsRepository.GetCourseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The first result set is the outcome; a refusal is the only result set, so the other grids are read only when the outcome is 1.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Three through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome and, when found, the course and its enrollments.
        /// </remarks>
        /// <param name="id">The course.</param>
        /// <returns>The outcome and the course.</returns>
        public async Task<CourseDetailResult> GetCourseAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AcademicsManage, parameters, async grid => await grid.ReadSingleAsync<int>() is var outcome && outcome != AcademicsLimits.ResultFound ? new CourseDetailResult { Result = outcome } : new CourseDetailResult { Result = outcome, Course = await grid.ReadFirstOrDefaultAsync<CourseResult>(), Enrollments = [.. await grid.ReadAsync<EnrollmentResult>()] }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the courses of a semester with missing grades.
        /// </summary>
        /// <remarks>
        /// Purpose: The preview of Lock Semester.
        /// Request Flow: AcademicsService.GetLockPreviewAsync() -> AcademicsRepository.GetLockPreviewAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The seminary comes from the token.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Four through IDapperHandler.QueryAsync.
        /// Response Details: The courses and how many grades each misses.
        /// </remarks>
        /// <param name="semesterId">The semester.</param>
        /// <returns>The courses with missing grades.</returns>
        public async Task<List<MissingGradesResult>> GetLockPreviewAsync(int semesterId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Academics.SemesterId, semesterId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<MissingGradesResult>(StoredProcedure.AcademicsManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads one page of the seminarians with their credits.
        /// </summary>
        /// <remarks>
        /// Purpose: The transcripts list (Admin).
        /// Request Flow: AcademicsService.GetTranscriptsAsync() -> AcademicsRepository.GetTranscriptsAsync() -> SQL Server.
        /// Validation Details: TranscriptQueryDTOValidator ran before the action.
        /// Business Logic: The caller and the seminary come from the token; the page values are passed as given.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Five through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page and the total count.
        /// </remarks>
        /// <param name="query">The paging, search and sort.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<TranscriptListResult>> GetTranscriptsAsync(TranscriptQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AcademicsManage, parameters, async grid => new PagedResult<TranscriptListResult> { Items = [.. await grid.ReadAsync<TranscriptListResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the transcript of one seminarian.
        /// </summary>
        /// <remarks>
        /// Purpose: The transcript page (Admin).
        /// Request Flow: AcademicsService.GetTranscriptAsync() -> AcademicsRepository.GetTranscriptAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The first result set is the outcome; a refusal is the only result set, so the other grids are read only when the outcome is 1.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Six through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The outcome and, when found, the header, the lines and the releases.
        /// </remarks>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>The outcome and the transcript.</returns>
        public async Task<TranscriptResult> GetTranscriptAsync(int seminarianId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.SeminarianId, seminarianId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AcademicsManage, parameters, async grid => await grid.ReadSingleAsync<int>() is var outcome && outcome != AcademicsLimits.ResultFound ? new TranscriptResult { Result = outcome } : new TranscriptResult { Result = outcome, Header = await grid.ReadFirstOrDefaultAsync<TranscriptHeaderResult>(), Lines = [.. await grid.ReadAsync<TranscriptLineResult>()], Releases = [.. await grid.ReadAsync<TranscriptReleaseResult>()] }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sets up a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: Set Up Semester (Administration group).
        /// Request Flow: AcademicsService.AddSemesterAsync() -> AcademicsRepository.AddSemesterAsync() -> SQL Server.
        /// Validation Details: SemesterDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Seven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id, or a negative result code.
        /// </remarks>
        /// <param name="input">The academic year, the term and the dates.</param>
        /// <returns>The new id, or a negative result code.</returns>
        public async Task<int> AddSemesterAsync(SemesterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.AcademicYearId, input.AcademicYearId, DbType.Int32);
            parameters.Add(Params.Common.Term, input.Term, DbType.Byte);
            parameters.Add(Params.Common.StartDate, input.StartDate, DbType.Date);
            parameters.Add(Params.Common.EndDate, input.EndDate, DbType.Date);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcademicsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Adds a course to a semester.
        /// </summary>
        /// <remarks>
        /// Purpose: Add Course (Administration group).
        /// Request Flow: AcademicsService.AddCourseAsync() -> AcademicsRepository.AddCourseAsync() -> SQL Server.
        /// Validation Details: CourseDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; Id 0 makes the procedure add; the texts are trimmed.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Eight through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new id, or a negative result code.
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>The new id, or a negative result code.</returns>
        public async Task<int> AddCourseAsync(CourseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, (int)DefaultNumber.Zero, DbType.Int32);
            parameters.Add(Params.Academics.SemesterId, input.SemesterId, DbType.Int32);
            parameters.Add(Params.Academics.Code, input.CourseCode.Trim(), DbType.String, size: AcademicsLimits.CourseCodeMaxLength);
            parameters.Add(Params.Common.Name, input.Title.Trim(), DbType.String, size: AcademicsLimits.CourseTitleMaxLength);
            parameters.Add(Params.Academics.AreaId, input.AreaId, DbType.Int32);
            parameters.Add(Params.Academics.CreditHours, input.CreditHours, DbType.Decimal, precision: 4, scale: 1);
            parameters.Add(Params.Academics.GradingMode, input.GradingMode, DbType.Byte);
            parameters.Add(Params.Common.StaffId, input.FacultyStaffId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcademicsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Enrolls seminarians in a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Enroll Seminarians (Administration group).
        /// Request Flow: AcademicsService.EnrollAsync() -> AcademicsRepository.EnrollAsync() -> SQL Server.
        /// Validation Details: EnrollDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the picked seminarians are sent only when no year level is given.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Nine through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The number enrolled, or a negative result code.
        /// </remarks>
        /// <param name="input">The course and who to enroll.</param>
        /// <returns>The number enrolled, or a negative result code.</returns>
        public async Task<int> EnrollAsync(EnrollDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Nine, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.CourseId, DbType.Int32);
            parameters.Add(Params.Common.YearLevelId, input.YearLevelId, DbType.Int32);
            parameters.Add(Params.Common.SeminarianIdsJson, input.YearLevelId.HasValue ? null : CommonMethods.SerializeObject(input.SeminarianIds), DbType.String);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcademicsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Records the release of a transcript to the sponsor.
        /// </summary>
        /// <remarks>
        /// Purpose: Release Transcript (Admin).
        /// Request Flow: AcademicsService.ReleaseTranscriptAsync() -> AcademicsRepository.ReleaseTranscriptAsync() -> SQL Server.
        /// Validation Details: TranscriptReleaseDTOValidator ran before the action.
        /// Business Logic: The seminary and the releasing account come from the token; the note is trimmed.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Thirteen through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The seminarian, the academic year and the note.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> ReleaseTranscriptAsync(TranscriptReleaseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Thirteen, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.SeminarianId, input.SeminarianId, DbType.Int32);
            parameters.Add(Params.Common.AcademicYearId, input.AcademicYearId, DbType.Int32);
            parameters.Add(Params.Common.Note, input.Note?.Trim(), DbType.String, size: AcademicsLimits.ReleaseNoteMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcademicsManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Edit Course (Administration group).
        /// Request Flow: AcademicsService.UpdateCourseAsync() -> AcademicsRepository.UpdateCourseAsync() -> SQL Server.
        /// Validation Details: UpdateCourseDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token; the texts are trimmed.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Eight through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The course id, or a negative result code.
        /// </remarks>
        /// <param name="input">The course.</param>
        /// <returns>The course id, or a negative result code.</returns>
        public async Task<int> UpdateCourseAsync(UpdateCourseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Academics.SemesterId, input.SemesterId, DbType.Int32);
            parameters.Add(Params.Academics.Code, input.CourseCode.Trim(), DbType.String, size: AcademicsLimits.CourseCodeMaxLength);
            parameters.Add(Params.Common.Name, input.Title.Trim(), DbType.String, size: AcademicsLimits.CourseTitleMaxLength);
            parameters.Add(Params.Academics.AreaId, input.AreaId, DbType.Int32);
            parameters.Add(Params.Academics.CreditHours, input.CreditHours, DbType.Decimal, precision: 4, scale: 1);
            parameters.Add(Params.Academics.GradingMode, input.GradingMode, DbType.Byte);
            parameters.Add(Params.Common.StaffId, input.FacultyStaffId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcademicsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Saves, or saves and submits, the grades of a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Save Grades and Submit Grades.
        /// Request Flow: AcademicsService.SaveGradesAsync() -> AcademicsRepository.SaveGradesAsync() -> SQL Server.
        /// Validation Details: GradesDTOValidator ran before the action.
        /// Business Logic: The seminary and the grading account come from the token; the grades are sent as JSON with the DTO property names.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Eleven through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The course, the grades and whether to submit.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> SaveGradesAsync(GradesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eleven, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.CourseId, DbType.Int32);
            parameters.Add(Params.Academics.GradesJson, CommonMethods.SerializeObject(input.Grades), DbType.String);
            parameters.Add(Params.Academics.Submit, input.Submit, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcademicsManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Locks a semester and totals the credits.
        /// </summary>
        /// <remarks>
        /// Purpose: Lock Semester (Administration group).
        /// Request Flow: AcademicsService.LockSemesterAsync() -> AcademicsRepository.LockSemesterAsync() -> SQL Server.
        /// Validation Details: LockSemesterDTOValidator ran before the action.
        /// Business Logic: The seminary and the account come from the token.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Twelve through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The semester and whether to mark missing grades Incomplete.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> LockSemesterAsync(LockSemesterDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Twelve, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Academics.SemesterId, input.SemesterId, DbType.Int32);
            parameters.Add(Params.Academics.MarkIncomplete, input.MarkIncomplete, DbType.Boolean);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcademicsManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Removes a seminarian from a course.
        /// </summary>
        /// <remarks>
        /// Purpose: Remove Enrollment (Administration group).
        /// Request Flow: AcademicsService.RemoveEnrollmentAsync() -> AcademicsRepository.RemoveEnrollmentAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The seminary and the account come from the token.
        /// Repository Interaction: Runs StoredProcedure.AcademicsManage with ActionId DefaultNumber.Ten through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="courseId">The course.</param>
        /// <param name="seminarianId">The seminarian.</param>
        /// <returns>1, or a negative result code.</returns>
        public async Task<int> RemoveEnrollmentAsync(int courseId, int seminarianId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Ten, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Id, courseId, DbType.Int32);
            parameters.Add(Params.Common.SeminarianId, seminarianId, DbType.Int32);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.AcademicsManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
