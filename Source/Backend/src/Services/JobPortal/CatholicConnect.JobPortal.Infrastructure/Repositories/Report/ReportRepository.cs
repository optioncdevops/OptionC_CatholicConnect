namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Report
{
    /// <summary>
    /// Dapper implementation of IReportRepository: JobPortal.usp_Report_Manage (scripts 792 to 795) on optionccom_parish. The account is always
    /// UserContextData.UserId; the filters are typed parameters (dates as DbType.Date, with ReportLimits.DateMin / DateMax so the procedure refuses the same dates as the validator, the sort as a short varchar the procedure maps to fixed expressions). The
    /// procedure answers the Result, then for 1 the rows and the total, for -4 the total only, for any other refusal nothing more.
    /// </summary>
    public class ReportRepository(IDapperHandler dapperHandler, UserContextData userContext): IReportRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the Job Report.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Report_Manage with ActionId 1 (DefaultNumber.One) through QueryMultipleAsync, with ReportLimits.ExportMaxRows.
        /// </remarks>
        /// <param name="query">The search, the filters, the sort and the paging.</param>
        /// <param name="isExport">True for every matching row (the page ignored), false for one page.</param>
        /// <returns>The Result, the rows and the total.</returns>
        public async Task<ReportReadResult<List<JobReportRowResult>>> GetJobReportAsync(JobReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: ReportLimits.SearchMaxLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Report.IsExport, isExport, DbType.Boolean);
            parameters.Add(Params.Report.ExportMaxRows, ReportLimits.ExportMaxRows, DbType.Int32);
            parameters.Add(Params.Report.State, query.State, DbType.Byte);
            parameters.Add(Params.Report.PostedFrom, query.PostedFrom, DbType.Date);
            parameters.Add(Params.Report.PostedTo, query.PostedTo, DbType.Date);
            parameters.Add(Params.Report.DateMin, ReportLimits.DateMin, DbType.Date);
            parameters.Add(Params.Report.DateMax, ReportLimits.DateMax, DbType.Date);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid =>
            {
                var read = new ReportReadResult<List<JobReportRowResult>> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)ReportStatus.Done)
                {
                    read.Data = [.. await grid.ReadAsync<JobReportRowResult>()];
                }

                if (read.Result is (int)ReportStatus.Done or (int)ReportStatus.TooManyRows)
                {
                    read.TotalCount = await grid.ReadSingleAsync<int>();
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the Applicant Report.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Report_Manage with ActionId 2 (DefaultNumber.Two) through QueryMultipleAsync, with ReportLimits.ExportMaxRows. The
        /// procedure fills Email only in an export, only for an adult whose application is not withdrawn, and leaves a minor's name out of an export.
        /// </remarks>
        /// <param name="query">The job, the filters, the search, the sort and the paging.</param>
        /// <param name="isExport">True for every matching row (the page ignored), false for one page.</param>
        /// <returns>The Result, the rows and the total.</returns>
        public async Task<ReportReadResult<List<ApplicantReportExportRowResult>>> GetApplicantReportAsync(ApplicantReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: ReportLimits.SearchMaxLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Report.IsExport, isExport, DbType.Boolean);
            parameters.Add(Params.Report.ExportMaxRows, ReportLimits.ExportMaxRows, DbType.Int32);
            parameters.Add(Params.Common.JobId, query.JobId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Report.AppliedFrom, query.AppliedFrom, DbType.Date);
            parameters.Add(Params.Report.AppliedTo, query.AppliedTo, DbType.Date);
            parameters.Add(Params.Common.NotQualified, query.NotQualified, DbType.Boolean);
            parameters.Add(Params.Report.DateMin, ReportLimits.DateMin, DbType.Date);
            parameters.Add(Params.Report.DateMax, ReportLimits.DateMax, DbType.Date);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid =>
            {
                var read = new ReportReadResult<List<ApplicantReportExportRowResult>> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)ReportStatus.Done)
                {
                    read.Data = [.. await grid.ReadAsync<ApplicantReportExportRowResult>()];
                }

                if (read.Result is (int)ReportStatus.Done or (int)ReportStatus.TooManyRows)
                {
                    read.TotalCount = await grid.ReadSingleAsync<int>();
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the Interview Report.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Report_Manage with ActionId 3 (DefaultNumber.Three) through QueryMultipleAsync, with ReportLimits.ExportMaxRows
        /// and ReportLimits.InterviewRangeMaxDays. The search is not passed (the report has none).
        /// </remarks>
        /// <param name="query">The start dates, the filters, the sort and the paging.</param>
        /// <param name="isExport">True for every matching row (the page ignored), false for one page.</param>
        /// <returns>The Result, the rows and the total.</returns>
        public async Task<ReportReadResult<List<InterviewReportRowResult>>> GetInterviewReportAsync(InterviewReportQueryDTO query, bool isExport)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.AnsiString, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Report.IsExport, isExport, DbType.Boolean);
            parameters.Add(Params.Report.ExportMaxRows, ReportLimits.ExportMaxRows, DbType.Int32);
            parameters.Add(Params.Common.JobId, query.JobId, DbType.Int32);
            parameters.Add(Params.Common.Status, query.Status, DbType.Byte);
            parameters.Add(Params.Common.Mode, query.Mode, DbType.Byte);
            parameters.Add(Params.Report.StartsFrom, query.StartsFrom, DbType.Date);
            parameters.Add(Params.Report.StartsTo, query.StartsTo, DbType.Date);
            parameters.Add(Params.Report.RangeMaxDays, ReportLimits.InterviewRangeMaxDays, DbType.Int32);
            parameters.Add(Params.Report.DateMin, ReportLimits.DateMin, DbType.Date);
            parameters.Add(Params.Report.DateMax, ReportLimits.DateMax, DbType.Date);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ReportManage, parameters, async grid =>
            {
                var read = new ReportReadResult<List<InterviewReportRowResult>> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)ReportStatus.Done)
                {
                    read.Data = [.. await grid.ReadAsync<InterviewReportRowResult>()];
                }

                if (read.Result is (int)ReportStatus.Done or (int)ReportStatus.TooManyRows)
                {
                    read.TotalCount = await grid.ReadSingleAsync<int>();
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the name of the signed-in poster's unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: QueryText.ReportUnitName (JobPortal.fn_PosterUnit) with the token's account.
        /// </remarks>
        /// <returns>The unit name, or null when the account is no longer a current Poster.</returns>
        public async Task<string?> GetUnitNameAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<string>(QueryText.ReportUnitName, parameters);
        }

        #endregion GET Methods
    }
}
