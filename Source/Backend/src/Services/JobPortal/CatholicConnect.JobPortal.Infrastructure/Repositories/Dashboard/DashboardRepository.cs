namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Dashboard
{
    /// <summary>
    /// Dapper implementation of IDashboardRepository: JobPortal.usp_Dashboard_Manage (script 791) on optionccom_parish. The account is always
    /// UserContextData.UserId; a refusal answers the Result only, so the other result sets are read only when the Result is done.
    /// </summary>
    public class DashboardRepository(IDapperHandler dapperHandler, UserContextData userContext): IDashboardRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the poster dashboard of the signed-in account's unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Dashboard_Manage with ActionId 1 (DefaultNumber.One) through QueryMultipleAsync: the Result, the unit name with
        /// the job counts, the applicant counts, closing soon, the interview counts, the interview rows, the invitation counts. The count rows are moved into the
        /// shape of the API contract (interviews { count, needNewTimeCount, rows }, invitations { pending, appliedLast30Days }).
        /// </remarks>
        /// <returns>The Result and the dashboard (null when refused).</returns>
        public async Task<DashboardReadResult<PosterDashboardResult>> GetPosterDashboardAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardManage, parameters, async grid =>
            {
                var read = new DashboardReadResult<PosterDashboardResult> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)DashboardStatus.Done)
                {
                    var jobs = await grid.ReadSingleAsync<PosterJobCountRowResult>();
                    var applicants = await grid.ReadSingleAsync<PosterApplicantCountResult>();
                    List<ClosingSoonJobResult> closingSoon = [.. await grid.ReadAsync<ClosingSoonJobResult>()];
                    var interviewCounts = await grid.ReadSingleAsync<PosterInterviewCountRowResult>();
                    List<PosterDashboardInterviewResult> interviews = [.. await grid.ReadAsync<PosterDashboardInterviewResult>()];
                    var invitations = await grid.ReadSingleAsync<PosterInvitationCountRowResult>();
                    read.Data = new PosterDashboardResult
                    {
                        UnitName = jobs.UnitName,
                        Jobs = new PosterJobCountResult { Draft = jobs.Draft, Scheduled = jobs.Scheduled, Open = jobs.Open, ClosedLast30Days = jobs.ClosedLast30Days },
                        Applicants = applicants,
                        ClosingSoon = closingSoon,
                        Interviews = new PosterInterviewsResult { Count = interviewCounts.InterviewCount, NeedNewTimeCount = interviewCounts.NeedNewTimeCount, Rows = interviews },
                        Invitations = new PosterInvitationCountResult { Pending = invitations.InvitationsPending, AppliedLast30Days = invitations.InvitationsAppliedLast30Days }
                    };
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the seeker dashboard of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Dashboard_Manage with ActionId 2 (DefaultNumber.Two) through QueryMultipleAsync: the Result, the account row
        /// (first name, Open to Work, adult, new alert jobs, pending invitations), the application counts, the waiting count, the interview rows, the
        /// completeness items (fn_ProfileCompleteness; the service works out the percent and the missing codes).
        /// </remarks>
        /// <returns>The Result and the dashboard (null when refused).</returns>
        public async Task<DashboardReadResult<SeekerDashboardResult>> GetSeekerDashboardAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.DashboardManage, parameters, async grid =>
            {
                var read = new DashboardReadResult<SeekerDashboardResult> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)DashboardStatus.Done)
                {
                    var dashboard = await grid.ReadSingleAsync<SeekerDashboardResult>();
                    dashboard.Applications = await grid.ReadSingleAsync<SeekerApplicationCountResult>();
                    dashboard.Interviews = new SeekerInterviewsResult { AwaitingAnswerCount = await grid.ReadSingleAsync<int>() };
                    dashboard.Interviews.Rows = [.. await grid.ReadAsync<SeekerDashboardInterviewResult>()];
                    dashboard.CompletenessItems = [.. await grid.ReadAsync<CompletenessItemResult>()];
                    read.Data = dashboard;
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods
    }
}
