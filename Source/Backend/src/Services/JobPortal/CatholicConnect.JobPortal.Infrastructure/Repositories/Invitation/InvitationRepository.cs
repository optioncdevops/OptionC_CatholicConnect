namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Invitation
{
    /// <summary>
    /// Dapper implementation of IInvitationRepository: the seeker actions of JobPortal.usp_Invitation_Manage (script 752) on optionccom_parish. The account is
    /// always UserContextData.UserId; a refusal answers the Result only, so the other result sets are read only when the Result is done.
    /// </summary>
    public class InvitationRepository(IDapperHandler dapperHandler, UserContextData userContext): IInvitationRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the invitations the person received; the procedure marks the person's kind-10 notices read first.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Invitation_Manage with ActionId 6 (DefaultNumber.Six) through QueryMultipleAsync: the Result, the page, the total.
        /// </remarks>
        /// <param name="query">Pending only or all, and the paging.</param>
        /// <returns>The Result and the page (null when refused).</returns>
        public async Task<TalentReadResult<PagedResult<MyInvitationResult>>> GetMyInvitationsAsync(MyInvitationQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Invitation.PendingOnly, query.PendingOnly, DbType.Boolean);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InvitationManage, parameters, async grid =>
            {
                var read = new TalentReadResult<PagedResult<MyInvitationResult>> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)TalentStatus.Done)
                {
                    read.Data = new PagedResult<MyInvitationResult> { Items = [.. await grid.ReadAsync<MyInvitationResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize };
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the employers the person blocked.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Invitation_Manage with ActionId 7 (DefaultNumber.Seven) through QueryMultipleAsync: the Result, the page (newest
        /// first), the total.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The Result and the page (null when refused).</returns>
        public async Task<TalentReadResult<PagedResult<BlockedEmployerResult>>> GetBlockedEmployersAsync(BlockedEmployerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.InvitationManage, parameters, async grid =>
            {
                var read = new TalentReadResult<PagedResult<BlockedEmployerResult>> { Result = await grid.ReadSingleAsync<int>() };
                if (read.Result == (int)TalentStatus.Done)
                {
                    read.Data = new PagedResult<BlockedEmployerResult> { Items = [.. await grid.ReadAsync<BlockedEmployerResult>()], TotalCount = await grid.ReadSingleAsync<int>(), PageNumber = query.PageNumber, PageSize = query.PageSize };
                }

                return read;
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Answers an invitation Not Interested, optionally blocking the employer.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Invitation_Manage with ActionId 2 (DefaultNumber.Two): under the person's account row lock and the invitation row
        /// lock; the notice read and the block in the same transaction.
        /// </remarks>
        /// <param name="input">The invitation and the block choice.</param>
        /// <returns>1, or a TalentStatus code.</returns>
        public async Task<TalentResult> DeclineInvitationAsync(InvitationDeclineDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Invitation.BlockEmployer, input.BlockEmployer, DbType.Boolean);
            return await dapperHandler.QuerySingleAsync<TalentResult>(StoredProcedure.InvitationManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Removes the person's block of an employer.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Invitation_Manage with ActionId 8 (DefaultNumber.Eight): -1 when there is no such block.
        /// </remarks>
        /// <param name="input">The employer.</param>
        /// <returns>1, or a TalentStatus code.</returns>
        public async Task<TalentResult> UnblockEmployerAsync(EmployerBlockDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Eight, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Invitation.EmployerKind, input.EmployerKind, DbType.Byte);
            parameters.Add(Params.Invitation.EmployerId, input.EmployerId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<TalentResult>(StoredProcedure.InvitationManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
