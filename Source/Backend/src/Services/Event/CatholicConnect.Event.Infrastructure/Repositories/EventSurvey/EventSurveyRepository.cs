namespace CatholicConnect.Event.Infrastructure.Repositories.EventSurvey
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IEventSurveyRepository for the Event microservice.
    /// Infrastructure Responsibility:
    /// - Calls Event.usp_EventSurvey_Manage through IDapperHandler; the parish and the staff user, or the participant of the participant token, come from UserContextData
    ///   and are never a value of the request; only Result DTOs leave this layer.
    /// </summary>
    public class EventSurveyRepository(IDapperHandler dapperHandler, UserContextData userContext): IEventSurveyRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the surveys a participant may answer for a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The Surveys list of a booking in the participant portal.
        /// Request Flow: IParticipantSurveyService.GetMySurveyListAsync() -> EventSurveyRepository.GetMySurveyListAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The participant is the one of the participant token (UserContextData.UserId); a booking of another participant, or one that is not Confirmed, gives no
        /// header row and answers null.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Two (participant surveys) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A MySurveyListResult, or null.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <returns>The surveys, or null.</returns>
        public async Task<MySurveyListResult?> GetMySurveyListAsync(int bookingId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.BookingId, bookingId, DbType.Int32);
            var list = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventSurveyManage, parameters, async grid =>
            {
                var header = await grid.ReadFirstOrDefaultAsync<MySurveyListResult>();
                var items = grid.IsConsumed ? [] : await grid.ReadAsync<MySurveyItemResult>();
                header?.Items = [.. items];
                return header;
            }, CommandType.StoredProcedure);
            return list;
        }

        /// <summary>
        /// Reads one survey form of a Confirmed booking with the participant's own answers.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey (read only once answered).
        /// Request Flow: IParticipantSurveyService.GetMySurveyAsync() -> EventSurveyRepository.GetMySurveyAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The booking is checked by the procedure, then the engine returns the four result sets (survey, questions, options, answers), read in one round trip;
        /// the options are placed under their questions and the answer rows are grouped per question.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Three (participant form) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A SurveyFormResult, or null.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The form, or null.</returns>
        public async Task<SurveyFormResult?> GetMySurveyAsync(int bookingId, int surveyId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.BookingId, bookingId, DbType.Int32);
            parameters.Add(Params.Common.Id, surveyId, DbType.Int32);
            var form = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventSurveyManage, parameters, async grid =>
            {
                var survey = await grid.ReadFirstOrDefaultAsync<SurveyDetailResult>();
                var questions = (await grid.ReadAsync<SurveyQuestionResult>()).ToList();
                var options = (await grid.ReadAsync<SurveyOptionResult>()).ToLookup(option => option.QuestionId);
                var rows = (await grid.ReadAsync<SurveyAnswerRowResult>()).ToList();
                foreach (var question in questions)
                {
                    question.Options = [.. options[question.Id]];
                }

                survey?.Questions = questions;
                return survey is null ? null : new SurveyFormResult
                {
                    Survey = survey,
                    Answers = [.. rows.GroupBy(row => row.QuestionId).Select(group => new SurveyAnswerResult { QuestionId = group.Key, OptionIds = [.. group.Select(row => row.OptionId).OfType<int>()], AnswerText = group.Select(row => row.AnswerText).FirstOrDefault(text => text is not null) })]
                };
            }, CommandType.StoredProcedure);
            return form;
        }

        /// <summary>
        /// Reads the file name of the cover image of a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The download of the survey image in the participant portal.
        /// Request Flow: IParticipantSurveyService.GetMySurveyImageAsync() -> EventSurveyRepository.GetMySurveyImageFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A booking of another participant or one that is not Confirmed, a survey not of the event or without an image gives no file name.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Five (participant image) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 with the file name, or 0.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> GetMySurveyImageFileNameAsync(int bookingId, int surveyId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.BookingId, bookingId, DbType.Int32);
            parameters.Add(Params.Common.Id, surveyId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.EventSurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Reads one page of the attendees who were sent a survey and have not answered it.
        /// </summary>
        /// <remarks>
        /// Purpose: The "Not Answered" list of the Survey Results page.
        /// Request Flow: ISurveyService.GetSurveyPendingAsync() -> EventSurveyRepository.GetSurveyPendingAsync() -> SQL Server.
        /// Validation Details: None; the query was validated.
        /// Business Logic: The parish is the signed-in user's; the procedure lists the invited attendees whose participant has no response, filtered and sorted in SQL.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Six (pending) through IDapperHandler.QueryMultipleAsync (the page, then the total count).
        /// Response Details: A PagedResult of SurveyPendingResult.
        /// </remarks>
        /// <param name="query">The survey, the optional event and the paging.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<SurveyPendingResult>> GetSurveyPendingAsync(SurveyPendingQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.Id, query.Id, DbType.Int32);
            parameters.Add(Params.Common.EventId, query.EventId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.EventSurveyManage, parameters, async grid => new PagedResult<SurveyPendingResult>
            {
                Items = [.. await grid.ReadAsync<SurveyPendingResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records the share of a survey with attendees of an event.
        /// </summary>
        /// <remarks>
        /// Purpose: The Share dialog of the Surveys page.
        /// Request Flow: ISurveyService.ShareSurveyAsync() -> EventSurveyRepository.ShareSurveyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The attendee ids go as one JSON array (CommonMethods.SerializeObject); the procedure keeps only attendees of the event, resolves their e-mail
        /// addresses (attendees without one are skipped) and records one invitation per attendee with the status Not Sent; the creator is the signed-in user.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.One (share) through IDapperHandler.QuerySingleAsync (the first result set).
        /// Response Details: The outcome row: the number recorded, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="eventId">The event identifier.</param>
        /// <param name="input">The attendees, subject and message.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> ShareSurveyAsync(int id, int eventId, SurveyShareDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.EventId, eventId, DbType.Int32);
            parameters.Add(Params.Common.Ids, CommonMethods.SerializeObject(input.AttendeeIds), DbType.String, size: -1);
            parameters.Add(Params.Common.Subject, input.Subject, DbType.String, size: SurveyLimits.SubjectMaxLength);
            parameters.Add(Params.Common.Message, input.Message, DbType.String, size: SurveyLimits.MessageMaxLength);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.EventSurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        /// <summary>
        /// Saves a participant's answers to a survey of a Confirmed booking.
        /// </summary>
        /// <remarks>
        /// Purpose: The answer form of a participant survey.
        /// Request Flow: IParticipantSurveyService.SaveMySurveyAsync() -> EventSurveyRepository.SaveMySurveyAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: The answers are serialised to one JSON array (PascalCase names); the booking is checked by the procedure, then the engine stores the response once
        /// per survey and event with the participant's name and e-mail.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Four (participant answers) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the response id, or a SurveySaveStatus.
        /// </remarks>
        /// <param name="bookingId">The booking identifier.</param>
        /// <param name="surveyId">The survey identifier.</param>
        /// <param name="input">The answers.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveyResponseSaveResult> SaveMySurveyAsync(int bookingId, int surveyId, SurveyAnswersDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.BookingId, bookingId, DbType.Int32);
            parameters.Add(Params.Common.Id, surveyId, DbType.Int32);
            parameters.Add(Params.Common.Answers, CommonMethods.SerializeObject(input.Answers), DbType.String, size: -1);
            var outcome = await dapperHandler.QuerySingleAsync<SurveyResponseSaveResult>(StoredProcedure.EventSurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes one question, with its options, of a survey of the signed-in user's parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete button of one question in the survey builder.
        /// Request Flow: ISurveyService.DeleteSurveyQuestionAsync() -> EventSurveyRepository.DeleteSurveyQuestionAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The procedure refuses a survey that has responses and a survey that would be left without a question; the remaining questions are renumbered.
        /// Repository Interaction: Runs StoredProcedure.EventSurveyManage with ActionId DefaultNumber.Seven (delete question) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: 1 done, 0 not found, -28 the survey has responses, -2 the last question.
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <param name="questionId">The question identifier.</param>
        /// <returns>The outcome row.</returns>
        public async Task<SurveySaveResult> DeleteSurveyQuestionAsync(int id, int questionId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Seven, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Survey.QuestionId, questionId, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<SurveySaveResult>(StoredProcedure.EventSurveyManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion DELETE Methods
    }
}
