namespace CatholicConnect.Parish.Application.Services.Survey
{
    /// <summary>
    /// Business-logic implementation of ISurveyService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs responses of the surveys and their questions, maps the typed procedure outcomes to catalog messages and explicit status codes, and
    ///   logs failures; the parish and the user are the token's.
    /// </summary>
    public class SurveyService(ISurveyRepository repository, UserContextData userContext, ILogger<SurveyService> logger): ISurveyService
    {
        #region GET Methods

        /// <summary>
        /// Returns one page of the surveys of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey grid.
        /// Request Flow: SurveyController.GetSurveys() -> SurveyService.GetSurveysAsync() -> ISurveyRepository.GetListAsync().
        /// Validation Details: SurveyQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Passes the query on as given.
        /// Repository Interaction: Calls ISurveyRepository.GetListAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The paging, search and sort values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetSurveysAsync(SurveyQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetListAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSurveysFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one survey of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit form.
        /// Request Flow: SurveyController.GetSurvey() -> SurveyService.GetSurveyAsync() -> ISurveyRepository.GetByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A survey of another parish is not found.
        /// Repository Interaction: Calls ISurveyRepository.GetByIdAsync().
        /// Response Details: Success with the survey; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs containing the survey.</returns>
        public async Task<ResultArgs> GetSurveyAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var survey = id > 0 ? await repository.GetByIdAsync(id) : null;
                    result.ResultData = survey;
                    (result.StatusCode, result.StatusMessage) = survey is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSurveysFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the questions of one survey of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Questions card of the survey form.
        /// Request Flow: SurveyController.GetSurveyQuestions() -> SurveyService.GetQuestionsAsync() -> ISurveyRepository.GetQuestionsAsync().
        /// Validation Details: A non-positive survey id answers an empty list without a database call; the request must carry a user.
        /// Business Logic: The questions of a survey of another parish are not read (an empty list).
        /// Repository Interaction: Calls ISurveyRepository.GetQuestionsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the questions; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the questions.</returns>
        public async Task<ResultArgs> GetQuestionsAsync(int surveyId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = surveyId > 0 ? await repository.GetQuestionsAsync(surveyId) : new List<SurveyQuestionListResult>();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSurveysFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one question of a survey of the parish with its options.
        /// </summary>
        /// <remarks>
        /// Purpose: The edit dialog of a question.
        /// Request Flow: SurveyController.GetSurveyQuestion() -> SurveyService.GetQuestionAsync() -> ISurveyRepository.GetQuestionByIdAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A question of another parish or of a deleted survey is not found.
        /// Repository Interaction: Calls ISurveyRepository.GetQuestionByIdAsync().
        /// Response Details: Success with the question; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The question identifier.</param>
        /// <returns>ResultArgs containing the question.</returns>
        public async Task<ResultArgs> GetQuestionAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var question = id > 0 ? await repository.GetQuestionByIdAsync(id) : null;
                    result.ResultData = question;
                    (result.StatusCode, result.StatusMessage) = question is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSurveysFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the results of one survey of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Results page.
        /// Request Flow: SurveyController.GetSurveyResults() -> SurveyService.GetResultsAsync() -> ISurveyRepository.GetResultsAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: A survey of another parish or a deleted one is not found; the counts only, no name of a person.
        /// Repository Interaction: Calls ISurveyRepository.GetResultsAsync().
        /// Response Details: Success with the results; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="surveyId">The survey identifier.</param>
        /// <returns>ResultArgs containing the results.</returns>
        public async Task<ResultArgs> GetResultsAsync(int surveyId)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var results = surveyId > 0 ? await repository.GetResultsAsync(surveyId) : null;
                    result.ResultData = results;
                    (result.StatusCode, result.StatusMessage) = results is null ? (ErrorCodes.NotFound, ErrorMessages.NoRecordFound) : (ErrorCodes.Success, ErrorMessages.DataRetrievedSuccessfully);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSurveyResultsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns one page of the text answers of one question of a survey of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The text answers grid of a question on the Survey Results page.
        /// Request Flow: SurveyController.GetSurveyTextAnswers() -> SurveyService.GetTextAnswersAsync() -> ISurveyRepository.GetTextAnswersAsync().
        /// Validation Details: SurveyTextAnswerQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: A question of another parish answers an empty page; no name of a person is read.
        /// Repository Interaction: Calls ISurveyRepository.GetTextAnswersAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the page; UnAuthorized; InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The question and the paging values.</param>
        /// <returns>ResultArgs containing the page.</returns>
        public async Task<ResultArgs> GetTextAnswersAsync(SurveyTextAnswerQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    result.ResultData = await repository.GetTextAnswersAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetSurveyResultsFailed, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a survey to the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: SurveyController.SaveSurvey() -> SurveyService.AddSurveyAsync() -> ISurveyRepository.AddAsync().
        /// Validation Details: SurveyDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapSurveyRefusal).
        /// Repository Interaction: Calls ISurveyRepository.AddAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddSurveyAsync(SurveyDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.AddAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapSurveyRefusal((SurveySaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSurveyFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Adds a question to a survey of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add dialog of a question.
        /// Request Flow: SurveyController.SaveSurveyQuestion() -> SurveyService.AddQuestionAsync() -> ISurveyRepository.AddQuestionAsync().
        /// Validation Details: SurveyQuestionDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapQuestionRefusal): the survey must be a live survey of the parish, the options must fit the field type
        /// and the text must be free in the survey.
        /// Repository Interaction: Calls ISurveyRepository.AddQuestionAsync().
        /// Response Details: Created with "Saved Successfully." and the new id; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        public async Task<ResultArgs> AddQuestionAsync(SurveyQuestionDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var saved = await repository.AddQuestionAsync(input);
                    (result.StatusCode, result.StatusMessage) = saved.Result > 0 ? (ErrorCodes.Created, ErrorMessages.SavedSuccessfully) : MapQuestionRefusal((SurveySaveStatus)saved.Result);
                    result.ResultData = saved.Result > 0 ? saved.Result : null;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSurveyQuestionFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a survey of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: SurveyController.UpdateSurvey() -> SurveyService.UpdateSurveyAsync() -> ISurveyRepository.UpdateAsync().
        /// Validation Details: SurveyUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapSurveyRefusal).
        /// Repository Interaction: Calls ISurveyRepository.UpdateAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateSurveyAsync(SurveyUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = (SurveySaveStatus)(await repository.UpdateAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == SurveySaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapSurveyRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSurveyFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Updates a question of a survey of the parish and its options.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit dialog of a question.
        /// Request Flow: SurveyController.UpdateSurveyQuestion() -> SurveyService.UpdateQuestionAsync() -> ISurveyRepository.UpdateQuestionAsync().
        /// Validation Details: SurveyQuestionUpdateDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapQuestionRefusal); a kept option keeps its row (and the answers to it).
        /// Repository Interaction: Calls ISurveyRepository.UpdateQuestionAsync().
        /// Response Details: Success with "Updated Successfully."; UnAuthorized; NotFound; Conflict; UnprocessableEntity; InternalServerError (logged).
        /// </remarks>
        /// <param name="input">The form with the identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> UpdateQuestionAsync(SurveyQuestionUpdateDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = (SurveySaveStatus)(await repository.UpdateQuestionAsync(input)).Result;
                    (result.StatusCode, result.StatusMessage) = status == SurveySaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully) : MapQuestionRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.SaveSurveyQuestionFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a survey of the parish with its questions.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the grid.
        /// Request Flow: SurveyController.DeleteSurvey() -> SurveyService.DeleteSurveyAsync() -> ISurveyRepository.DeleteAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapSurveyRefusal); only a survey of the parish is deleted, its questions with it.
        /// Repository Interaction: Calls ISurveyRepository.DeleteAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The survey identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteSurveyAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = id > 0 ? (SurveySaveStatus)(await repository.DeleteAsync(id)).Result : SurveySaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == SurveySaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapSurveyRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteSurveyFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Deletes a question of a survey of the parish.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Questions card.
        /// Request Flow: SurveyController.DeleteSurveyQuestion() -> SurveyService.DeleteQuestionAsync() -> ISurveyRepository.DeleteQuestionAsync().
        /// Validation Details: A non-positive id is not found without a database call; the request must carry a user.
        /// Business Logic: Maps the procedure outcome (MapQuestionRefusal); only a question of a survey of the parish is deleted.
        /// Repository Interaction: Calls ISurveyRepository.DeleteQuestionAsync().
        /// Response Details: Success with "Deleted Successfully."; UnAuthorized; NotFound; InternalServerError (logged).
        /// </remarks>
        /// <param name="id">The question identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        public async Task<ResultArgs> DeleteQuestionAsync(int id)
        {
            var result = new ResultArgs();
            try
            {
                if (userContext.UserId <= 0)
                {
                    result.StatusCode = ErrorCodes.UnAuthorized;
                    result.StatusMessage = ErrorMessages.UnAuthorized;
                }
                else
                {
                    var status = id > 0 ? (SurveySaveStatus)(await repository.DeleteQuestionAsync(id)).Result : SurveySaveStatus.NotFound;
                    (result.StatusCode, result.StatusMessage) = status == SurveySaveStatus.Done ? (ErrorCodes.Success, ErrorMessages.DeleteSuccess) : MapQuestionRefusal(status);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.DeleteSurveyQuestionFailed, id, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion DELETE Methods

        #region Helpers

        /// <summary>
        /// Maps a refused outcome of Parish.usp_Survey_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapSurveyRefusal(SurveySaveStatus status)
        {
            return status switch
            {
                SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SurveySaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.SurveyNameExists),
                SurveySaveStatus.OptionsMisfit => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                SurveySaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        /// <summary>
        /// Maps a refused outcome of Parish.usp_SurveyQuestion_Manage to its status code and catalog message.
        /// </summary>
        /// <param name="status">The procedure outcome.</param>
        /// <returns>The status code and message.</returns>
        public static (int StatusCode, string StatusMessage) MapQuestionRefusal(SurveySaveStatus status)
        {
            return status switch
            {
                SurveySaveStatus.NotFound => (ErrorCodes.NotFound, ErrorMessages.NoRecordFound),
                SurveySaveStatus.Exists => (ErrorCodes.Conflict, ParishMessages.SurveyQuestionExists),
                SurveySaveStatus.OptionsMisfit => (ErrorCodes.UnprocessableEntity, ParishMessages.SurveyOptionsMisfit),
                SurveySaveStatus.Done => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed),
                _ => (ErrorCodes.InternalServerError, ErrorMessages.SaveFailed)
            };
        }

        #endregion Helpers
    }
}
