namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Hiring
{
    /// <summary>
    /// Dapper implementation of IHiringRepository: JobPortal.usp_ApplicationMessage_Manage and JobPortal.usp_Interview_Manage on optionccom_parish. The account is
    /// always UserContextData.UserId; the procedures decide the side (poster of the unit or the seeker who applied) from it, never from the request. The limits
    /// of HiringLimits are passed as parameters.
    /// </summary>
    public class HiringRepository(IDapperHandler dapperHandler, UserContextData userContext): IHiringRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the thread, newest first; the procedure marks the other side's messages and the reader's message notice read.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_ApplicationMessage_Manage with ActionId 2 (DefaultNumber.Two) through QueryMultipleAsync: the Result, the page
        /// (IsNew marks the other side's messages that were unread before this read, script 726), the total.
        /// </remarks>
        /// <param name="query">The application and the paging.</param>
        /// <returns>The Result and the page.</returns>
        public async Task<HiringPageResult<MessageResult>> GetMessagesAsync(MessageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, query.ApplicationId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.ApplicationMessageManage, parameters, async grid => new HiringPageResult<MessageResult>
            {
                Result = await grid.ReadSingleAsync<int>(),
                Page = new PagedResult<MessageResult>
                {
                    Items = [.. await grid.ReadAsync<MessageResult>()],
                    TotalCount = await grid.ReadSingleAsync<int>(),
                    PageNumber = query.PageNumber,
                    PageSize = query.PageSize
                }
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Sends a message on an application.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_ApplicationMessage_Manage with ActionId 1 (DefaultNumber.One) with the body length, the two rates, their window
        /// and the "wait for a reply" count of HiringLimits; the counts are taken under the sender's Account row lock, then the Application row lock (script 726).
        /// </remarks>
        /// <param name="input">The application and the body.</param>
        /// <returns>The new message id, or a HiringStatus code.</returns>
        public async Task<HiringResult> SendMessageAsync(MessageDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.ApplicationId, DbType.Int32);
            parameters.Add(Params.Common.Body, input.Body, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.BodyMaxLength, HiringLimits.MessageMaxLength, DbType.Int32);
            parameters.Add(Params.Common.PerApplicationMax, HiringLimits.MessagesPerApplicationMax, DbType.Int32);
            parameters.Add(Params.Common.PerAccountMax, HiringLimits.MessagesPerAccountMax, DbType.Int32);
            parameters.Add(Params.Common.WindowMinutes, HiringLimits.MessageWindowMinutes, DbType.Int32);
            parameters.Add(Params.Common.UnansweredMax, HiringLimits.UnansweredMax, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<HiringResult>(StoredProcedure.ApplicationMessageManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Proposes an interview on a Shortlisted application of the unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Interview_Manage with ActionId 1 (DefaultNumber.One) with the interview fields (the start as its UTC moment,
        /// DateTimeOffset.UtcDateTime) and the limits of HiringLimits.
        /// </remarks>
        /// <param name="input">The application and the interview.</param>
        /// <returns>The new interview id, or a HiringStatus code.</returns>
        public async Task<HiringResult> ProposeInterviewAsync(InterviewDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.ApplicationId, DbType.Int32);
            parameters.Add(Params.Common.StartsAt, input.StartsAt.UtcDateTime, DbType.DateTime2);
            parameters.Add(Params.Common.TimeZoneId, input.TimeZoneId, DbType.AnsiString, size: HiringLimits.TimeZoneMaxLength);
            parameters.Add(Params.Common.DurationMinutes, input.DurationMinutes, DbType.Int32);
            parameters.Add(Params.Common.Mode, input.Mode, DbType.Byte);
            parameters.Add(Params.Common.Location, input.Location, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.MeetingLink, input.MeetingLink, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.Note, input.Note, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.MinLeadMinutes, HiringLimits.InterviewMinLeadMinutes, DbType.Int32);
            parameters.Add(Params.Common.MaxAheadDays, HiringLimits.InterviewMaxAheadDays, DbType.Int32);
            parameters.Add(Params.Common.DurationMin, HiringLimits.DurationMin, DbType.Int32);
            parameters.Add(Params.Common.DurationMax, HiringLimits.DurationMax, DbType.Int32);
            parameters.Add(Params.Common.LocationMaxLength, HiringLimits.LocationMaxLength, DbType.Int32);
            parameters.Add(Params.Common.LinkMaxLength, HiringLimits.LinkMaxLength, DbType.Int32);
            parameters.Add(Params.Common.NoteMaxLength, HiringLimits.InterviewNoteMaxLength, DbType.Int32);
            parameters.Add(Params.Common.InterviewsMax, HiringLimits.InterviewsMax, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<HiringResult>(StoredProcedure.InterviewManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Answers an interview proposal of the seeker's application.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Interview_Manage with ActionId 2 (DefaultNumber.Two): @Answer 2 accept or 3 ask for another time (with the note),
        /// under the Interview row lock.
        /// </remarks>
        /// <param name="input">The interview and the note.</param>
        /// <param name="answer">InterviewStatus.Accepted or InterviewStatus.AnotherTimeAsked.</param>
        /// <returns>1, or a HiringStatus code.</returns>
        public async Task<HiringResult> AnswerInterviewAsync(InterviewRefDTO input, InterviewStatus answer)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.InterviewId, DbType.Int32);
            parameters.Add(Params.Common.Answer, (int)answer, DbType.Byte);
            parameters.Add(Params.Common.Note, input.Note, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.AnswerNoteMaxLength, HiringLimits.AnswerNoteMaxLength, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<HiringResult>(StoredProcedure.InterviewManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Cancels an interview of the unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Interview_Manage with ActionId 3 (DefaultNumber.Three): a soft cancel (status 4) under the Interview row lock.
        /// </remarks>
        /// <param name="input">The interview and the optional note.</param>
        /// <returns>1, or a HiringStatus code.</returns>
        public async Task<HiringResult> CancelInterviewAsync(InterviewCancelDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.InterviewId, DbType.Int32);
            parameters.Add(Params.Common.Note, input.Note, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.NoteMaxLength, HiringLimits.InterviewNoteMaxLength, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<HiringResult>(StoredProcedure.InterviewManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
