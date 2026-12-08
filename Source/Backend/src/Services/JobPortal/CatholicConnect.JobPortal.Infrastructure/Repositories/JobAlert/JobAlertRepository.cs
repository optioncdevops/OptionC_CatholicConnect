namespace CatholicConnect.JobPortal.Infrastructure.Repositories.JobAlert
{
    /// <summary>
    /// Dapper implementation of IJobAlertRepository: JobPortal.usp_JobAlert_Manage (script 728) on optionccom_parish. The account is UserContextData.UserId; the
    /// limits come from JobAlertLimits.
    /// </summary>
    public class JobAlertRepository(IDapperHandler dapperHandler, UserContextData userContext): IJobAlertRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads every alert of the account with the summary of its filters.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAlert_Manage with ActionId 5 (DefaultNumber.Five) through QueryMultipleAsync: the alerts, the employment type
        /// names, the workplace type names; the names and the flat filter columns are put into each alert's Summary.
        /// </remarks>
        /// <returns>The alerts, newest first.</returns>
        public async Task<List<JobAlertRowResult>> GetJobAlertsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobAlertManage, parameters, async grid =>
            {
                List<JobAlertRowResult> alerts = [.. await grid.ReadAsync<JobAlertRowResult>()];
                List<JobAlertTypeNameResult> employmentTypes = [.. await grid.ReadAsync<JobAlertTypeNameResult>()];
                List<JobAlertTypeNameResult> workplaceTypes = [.. await grid.ReadAsync<JobAlertTypeNameResult>()];
                alerts.ForEach(alert => alert.Summary = new JobAlertSummaryResult
                {
                    Search = alert.Search,
                    CategoryName = alert.CategoryName,
                    EmploymentTypeNames = [.. employmentTypes.Where(type => type.JobAlertId == alert.Id).Select(type => type.Name)],
                    WorkplaceTypeNames = [.. workplaceTypes.Where(type => type.JobAlertId == alert.Id).Select(type => type.Name)],
                    HiringKind = alert.HiringKind,
                    DioceseName = alert.DioceseName
                });
                return alerts;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one alert of the account with its type ids.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAlert_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the alert (no row = not the
        /// account's), the employment type ids, the workplace type ids.
        /// </remarks>
        /// <param name="id">The alert id.</param>
        /// <returns>The alert, or null.</returns>
        public async Task<JobAlertDetailResult?> GetJobAlertAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobAlertManage, parameters, async grid =>
            {
                var alert = await grid.ReadFirstOrDefaultAsync<JobAlertDetailResult>();
                List<int> employmentTypeIds = [.. await grid.ReadAsync<int>()];
                List<int> workplaceTypeIds = [.. await grid.ReadAsync<int>()];
                if (alert is not null)
                {
                    alert.EmploymentTypeIds = employmentTypeIds;
                    alert.WorkplaceTypeIds = workplaceTypeIds;
                }

                return alert;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the jobs an alert of the account sent that are visible now; the procedure marks the alert's unread notices read.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAlert_Manage with ActionId 7 (DefaultNumber.Seven) through QueryMultipleAsync: the alert (no row = not the
        /// account's), the page of cards with SentAt, the total.
        /// </remarks>
        /// <param name="query">The alert and the paging.</param>
        /// <returns>The alert and the page.</returns>
        public async Task<JobAlertJobsResult> GetJobAlertJobsAsync(JobAlertJobsQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, query.Id, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.JobAlertManage, parameters, async grid => new JobAlertJobsResult
            {
                Alert = await grid.ReadFirstOrDefaultAsync<JobAlertRefResult>(),
                Page = new PagedResult<AlertJobCardResult>
                {
                    Items = [.. await grid.ReadAsync<AlertJobCardResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                }
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Inserts an alert of the account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAlert_Manage with ActionId 1 (DefaultNumber.One): the filters checked live (-3), at most
        /// JobAlertLimits.AlertsMax per account (-8) and the name unique (-7) under the account row lock; Result = the new id. The name is bound trimmed
        /// (ConversionHelper.TrimSqlWhitespace, the trim the validator measures), so white space around a 100-character name is not cut into it by the parameter size.
        /// </remarks>
        /// <param name="input">The name, the frequency and the filters.</param>
        /// <returns>The new id, or a negative AlertStatus code.</returns>
        public async Task<AlertResult> AddJobAlertAsync(JobAlertDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Name, ConversionHelper.TrimSqlWhitespace(input.Name), DbType.String, size: JobAlertLimits.NameMaxLength);
            parameters.Add(Params.Common.Search, input.Search, DbType.String, size: JobAlertLimits.SearchMaxLength);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.EmploymentTypeIds, input.EmploymentTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.WorkplaceTypeIds, input.WorkplaceTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.HiringKind, input.HiringKind, DbType.Byte);
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.JobAlert.Frequency, input.Frequency, DbType.Byte);
            parameters.Add(Params.JobAlert.AlertsMax, JobAlertLimits.AlertsMax, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<AlertResult>(StoredProcedure.JobAlertManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates an alert of the account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAlert_Manage with ActionId 2 (DefaultNumber.Two): -1 when the alert is not the account's, -3, -7; a changed
        /// frequency re-computes the next run. The name is bound trimmed (ConversionHelper.TrimSqlWhitespace), as on insert.
        /// </remarks>
        /// <param name="input">The alert id, the name, the frequency and the filters.</param>
        /// <returns>1, or a negative AlertStatus code.</returns>
        public async Task<AlertResult> UpdateJobAlertAsync(JobAlertUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, ConversionHelper.TrimSqlWhitespace(input.Name), DbType.String, size: JobAlertLimits.NameMaxLength);
            parameters.Add(Params.Common.Search, input.Search, DbType.String, size: JobAlertLimits.SearchMaxLength);
            parameters.Add(Params.Common.CategoryId, input.CategoryId, DbType.Int32);
            parameters.Add(Params.Common.EmploymentTypeIds, input.EmploymentTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.WorkplaceTypeIds, input.WorkplaceTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.HiringKind, input.HiringKind, DbType.Byte);
            parameters.Add(Params.Common.DioceseId, input.DioceseId, DbType.Int32);
            parameters.Add(Params.JobAlert.Frequency, input.Frequency, DbType.Byte);
            return await dapperHandler.QuerySingleAsync<AlertResult>(StoredProcedure.JobAlertManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Pauses or resumes an alert of the account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAlert_Manage with ActionId 6 (DefaultNumber.Six): -1 when the alert is not the account's; a resume starts the
        /// alert again from now (watermark, next run, the system pause cleared).
        /// </remarks>
        /// <param name="input">The alert id and the pause flag.</param>
        /// <returns>1, or a negative AlertStatus code.</returns>
        public async Task<AlertResult> SetJobAlertPausedAsync(JobAlertPauseDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.JobAlert.IsPaused, input.IsPaused, DbType.Boolean);
            return await dapperHandler.QuerySingleAsync<AlertResult>(StoredProcedure.JobAlertManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes an alert of the account with its notices and sent rows.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_JobAlert_Manage with ActionId 3 (DefaultNumber.Three): -1 when the alert is not the account's; its notices, sent
        /// rows and types go with it in one transaction.
        /// </remarks>
        /// <param name="id">The alert id.</param>
        /// <returns>1, or a negative AlertStatus code.</returns>
        public async Task<AlertResult> DeleteJobAlertAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<AlertResult>(StoredProcedure.JobAlertManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
