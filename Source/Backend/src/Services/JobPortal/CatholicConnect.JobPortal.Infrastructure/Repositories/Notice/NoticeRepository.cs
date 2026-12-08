namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Notice
{
    /// <summary>
    /// Dapper implementation of INoticeRepository: JobPortal.usp_Notice_Manage on optionccom_parish. A notice is reached only by its recipient, the account of
    /// UserContextData.UserId.
    /// </summary>
    public class NoticeRepository(IDapperHandler dapperHandler, UserContextData userContext): INoticeRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the notices of the account, newest first.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Notice_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the Result, the page (with what
        /// the sentence needs), the total.
        /// </remarks>
        /// <param name="query">The unread filter and the paging.</param>
        /// <returns>The Result and the page.</returns>
        public async Task<HiringPageResult<NoticeResult>> GetNoticesAsync(NoticeQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Notice.UnreadOnly, query.UnreadOnly, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.NoticeManage, parameters, async grid => new HiringPageResult<NoticeResult>
            {
                Result = await grid.ReadSingleAsync<int>(),
                Page = new PagedResult<NoticeResult>
                {
                    Items = [.. await grid.ReadAsync<NoticeResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                }
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads the unread count of the account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Notice_Manage with ActionId 3 (DefaultNumber.Three): one row, Result and Count (a seek on the filtered index).
        /// </remarks>
        /// <returns>The Result and the count.</returns>
        public async Task<NoticeCountResult> GetUnreadNoticeCountAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<NoticeCountResult>(StoredProcedure.NoticeManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Marks one notice of the account read.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Notice_Manage with ActionId 1 (DefaultNumber.One); another account's notice answers -1.
        /// </remarks>
        /// <param name="id">The notice id.</param>
        /// <returns>1, or a HiringStatus code.</returns>
        public async Task<HiringResult> MarkNoticeReadAsync(long id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int64);
            return await dapperHandler.QuerySingleAsync<HiringResult>(StoredProcedure.NoticeManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Marks every unread notice of the account read.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Notice_Manage with ActionId 2 (DefaultNumber.Two).
        /// </remarks>
        /// <returns>1, or a HiringStatus code.</returns>
        public async Task<HiringResult> MarkAllNoticesReadAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<HiringResult>(StoredProcedure.NoticeManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
