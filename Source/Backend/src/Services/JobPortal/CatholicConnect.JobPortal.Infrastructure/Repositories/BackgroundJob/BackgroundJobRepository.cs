namespace CatholicConnect.JobPortal.Infrastructure.Repositories.BackgroundJob
{
    /// <summary>
    /// Dapper implementation of IBackgroundJobRepository: JobPortal.usp_AlertRun_Manage (scripts 729, 732, 736 and 737) on optionccom_parish. Called only by the background
    /// worker, outside any transaction; the limits of the run come from JobAlertLimits.
    /// </summary>
    public class BackgroundJobRepository(IDapperHandler dapperHandler): IBackgroundJobRepository
    {
        #region PUT Methods

        /// <summary>
        /// Takes or renews the lease for the holder.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_AlertRun_Manage with ActionId 1 (DefaultNumber.One): one UPDATE of the JobPortal.JobLease row where the lease has
        /// expired or the holder holds it; Result 1 or -12.
        /// </remarks>
        /// <param name="lease">The lease name, the holder and the minutes.</param>
        /// <returns>1 taken, or AlertStatus.LeaseHeld.</returns>
        public async Task<AlertResult> TakeLeaseAsync(JobLeaseDTO lease)
        {
            ArgumentNullException.ThrowIfNull(lease);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.Name, lease.Name, DbType.AnsiString, size: JobAlertLimits.LeaseNameMaxLength);
            parameters.Add(Params.AlertRun.Holder, lease.Holder, DbType.AnsiString, size: JobAlertLimits.HolderMaxLength);
            parameters.Add(Params.AlertRun.LeaseMinutes, lease.LeaseMinutes, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<AlertResult>(StoredProcedure.AlertRunManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Releases the lease when the holder still holds it.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_AlertRun_Manage with ActionId 2 (DefaultNumber.Two): LeaseUntil = now where the holder holds it; Result 1 or -12.
        /// </remarks>
        /// <param name="lease">The lease name and the holder.</param>
        /// <returns>1 released, or AlertStatus.LeaseHeld.</returns>
        public async Task<AlertResult> ReleaseLeaseAsync(JobLeaseDTO lease)
        {
            ArgumentNullException.ThrowIfNull(lease);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.Name, lease.Name, DbType.AnsiString, size: JobAlertLimits.LeaseNameMaxLength);
            parameters.Add(Params.AlertRun.Holder, lease.Holder, DbType.AnsiString, size: JobAlertLimits.HolderMaxLength);
            return await dapperHandler.QuerySingleAsync<AlertResult>(StoredProcedure.AlertRunManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Runs one alert batch under the lease.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_AlertRun_Manage with ActionId 3 (DefaultNumber.Three): renews the lease (-12 when lost, nothing done), claims up to
        /// BatchSize due alerts, matches them set-based and writes the whole batch in one transaction; when that transaction fails it is rolled back and the
        /// batch is written again one account per transaction, so only the failing account gets the poison rule. At most JobAlertLimits.JobsPerRunMax jobs per
        /// alert (only jobs still Open, of a current account, not sent before), JobAlertLimits.FailMax failures before the system pause,
        /// JobAlertLimits.RetryMinutes before a failed alert is tried again. One row of counts.
        /// </remarks>
        /// <param name="batch">The lease and the batch size.</param>
        /// <returns>The counts of the batch.</returns>
        public async Task<AlertBatchResult> RunAlertBatchAsync(JobBatchDTO batch)
        {
            ArgumentNullException.ThrowIfNull(batch);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.Name, batch.Name, DbType.AnsiString, size: JobAlertLimits.LeaseNameMaxLength);
            parameters.Add(Params.AlertRun.Holder, batch.Holder, DbType.AnsiString, size: JobAlertLimits.HolderMaxLength);
            parameters.Add(Params.AlertRun.LeaseMinutes, batch.LeaseMinutes, DbType.Int32);
            parameters.Add(Params.AlertRun.BatchSize, batch.BatchSize, DbType.Int32);
            parameters.Add(Params.AlertRun.JobsPerRunMax, JobAlertLimits.JobsPerRunMax, DbType.Int32);
            parameters.Add(Params.AlertRun.FailMax, JobAlertLimits.FailMax, DbType.Int32);
            parameters.Add(Params.AlertRun.RetryMinutes, JobAlertLimits.RetryMinutes, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<AlertBatchResult>(StoredProcedure.AlertRunManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Claims one mail batch under the lease.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_AlertRun_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the Result (1 or -12), the
        /// current adult recipients (minors are stamped and not returned), their claimed notices.
        /// </remarks>
        /// <param name="batch">The lease, the most accounts and the age limit.</param>
        /// <returns>The recipients and their notices.</returns>
        public async Task<MailBatchResult> ClaimMailBatchAsync(MailBatchDTO batch)
        {
            ArgumentNullException.ThrowIfNull(batch);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.Name, batch.Name, DbType.AnsiString, size: JobAlertLimits.LeaseNameMaxLength);
            parameters.Add(Params.AlertRun.Holder, batch.Holder, DbType.AnsiString, size: JobAlertLimits.HolderMaxLength);
            parameters.Add(Params.AlertRun.LeaseMinutes, batch.LeaseMinutes, DbType.Int32);
            parameters.Add(Params.AlertRun.BatchSize, batch.BatchSize, DbType.Int32);
            parameters.Add(Params.AlertRun.MaxAgeHours, batch.MaxAgeHours, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.AlertRunManage, parameters, async grid =>
            {
                var result = new MailBatchResult { Result = await grid.ReadSingleAsync<int>() };
                if (result.Result == (int)AlertStatus.Done)
                {
                    result.Recipients = [.. await grid.ReadAsync<MailRecipientResult>()];
                    result.Notices = [.. await grid.ReadAsync<MailNoticeResult>()];
                }

                return result;
            }, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Runs one clean-up batch under the lease.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_AlertRun_Manage with ActionId 5 (DefaultNumber.Five): renews the lease (-12 when lost), deletes up to BatchSize
        /// notices read more than RetentionDays ago and up to BatchSize old sent rows of jobs no longer open. One row of counts.
        /// </remarks>
        /// <param name="batch">The lease, the most rows and the retention.</param>
        /// <returns>The counts deleted.</returns>
        public async Task<CleanupBatchResult> CleanupAsync(CleanupBatchDTO batch)
        {
            ArgumentNullException.ThrowIfNull(batch);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.Name, batch.Name, DbType.AnsiString, size: JobAlertLimits.LeaseNameMaxLength);
            parameters.Add(Params.AlertRun.Holder, batch.Holder, DbType.AnsiString, size: JobAlertLimits.HolderMaxLength);
            parameters.Add(Params.AlertRun.LeaseMinutes, batch.LeaseMinutes, DbType.Int32);
            parameters.Add(Params.AlertRun.BatchSize, batch.BatchSize, DbType.Int32);
            parameters.Add(Params.AlertRun.RetentionDays, batch.RetentionDays, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<CleanupBatchResult>(StoredProcedure.AlertRunManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
