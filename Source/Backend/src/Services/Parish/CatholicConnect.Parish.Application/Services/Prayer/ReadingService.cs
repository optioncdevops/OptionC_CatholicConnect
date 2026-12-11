namespace CatholicConnect.Parish.Application.Services.Prayer
{
    /// <summary>
    /// Business service of the Mass readings of the Parish microservice (Prayer page, feature 131).
    /// Service Responsibility:
    /// - Answers UnAuthorized without a signed-in user, returns the readings of a date and logs and hides any exception.
    /// - Copies the readings of the coming days from the USCCB page (the sync run by the background worker).
    /// </summary>
    public class ReadingService(IReadingRepository repository, IUsccbReadingFeed feed, IOptions<ReadingFeedSetting> options, UserContextData userContext, ILogger<ReadingService> logger): IReadingService
    {
        #region GET Methods

        /// <summary>
        /// Returns the Mass readings of today.
        /// </summary>
        /// <remarks>
        /// Purpose: The Bible readings tab of the Prayer page.
        /// Request Flow: ReadingController.GetTodayReadings() -> IReadingService.GetTodayAsync() -> IReadingRepository.GetTodayAsync().
        /// Validation Details: None.
        /// Business Logic: A caller without a user is refused; the procedure scopes the readings to the parish and the church-wide ones.
        /// Repository Interaction: Calls IReadingRepository.GetTodayAsync().
        /// Response Details: Status 200 with the TodayReadingsResult, 401 or 500.
        /// </remarks>
        /// <returns>A ResultArgs holding a TodayReadingsResult.</returns>
        public async Task<ResultArgs> GetTodayAsync()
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
                    result.ResultData = await repository.GetTodayAsync();
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetReadingsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        /// <summary>
        /// Returns the Mass readings of a date with the full text.
        /// </summary>
        /// <remarks>
        /// Purpose: The readings card and the full readings page of the Prayer page.
        /// Request Flow: ReadingController.GetReadings() -> IReadingService.GetByDateAsync() -> IReadingRepository.GetByDateAsync().
        /// Validation Details: The validator checked the date; no date means today.
        /// Business Logic: A caller without a user is refused; the procedure scopes the readings to the parish and the church-wide ones.
        /// Repository Interaction: Calls IReadingRepository.GetByDateAsync().
        /// Response Details: Status 200 with the TodayReadingsResult (empty readings when the day is not loaded), 401 or 500.
        /// </remarks>
        /// <param name="query">The date (yyyy-MM-dd; null or empty means today).</param>
        /// <returns>A ResultArgs holding a TodayReadingsResult.</returns>
        public async Task<ResultArgs> GetByDateAsync(ReadingQueryDTO query)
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
                    result.ResultData = await repository.GetByDateAsync(query);
                    result.StatusCode = ErrorCodes.Success;
                    result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.GetReadingsFailed, userContext.ParishId, userContext.UserId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Copies the readings of today and the coming days from the USCCB page for every day not yet copied.
        /// </summary>
        /// <remarks>
        /// Purpose: Keeps the full reading text in the database without a person typing it.
        /// Request Flow: ReadingFeedWorker -> IReadingService.SyncAsync() -> IUsccbReadingFeed.FetchAsync() -> IReadingRepository.SaveFeedAsync().
        /// Validation Details: None; the feed reader checks the page.
        /// Business Logic: Does nothing when ReadingFeed:Enabled is false. For today and each of the next DaysAhead days (the server's UTC date, as the procedure reads it) a day that was already copied is skipped; the others are fetched and saved. A day whose page cannot be read is left for the next round, and one failing day never stops the others.
        /// Repository Interaction: Calls IReadingRepository.HasFeedDayAsync() and IReadingRepository.SaveFeedAsync().
        /// Response Details: Status 200 with the number of days copied (0 when everything was there or the sync is off), or 500 when a round failed on the database.
        /// </remarks>
        /// <param name="cancellationToken">Stops the sync when the host stops.</param>
        /// <returns>A ResultArgs holding the number of days copied.</returns>
        public async Task<ResultArgs> SyncAsync(CancellationToken cancellationToken)
        {
            var result = new ResultArgs { StatusCode = ErrorCodes.Success, StatusMessage = ErrorMessages.DataRetrievedSuccessfully, ResultData = 0 };
            var setting = options.Value;
            if (!setting.Enabled)
            {
                return result;
            }

            int copied = 0;
            int daysAhead = Math.Clamp(setting.DaysAhead, 0, ReadingFeedSetting.MaxDaysAhead);
            for (int offset = 0; offset <= daysAhead && !cancellationToken.IsCancellationRequested; offset++)
            {
                string date = DateTime.UtcNow.AddDays(offset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                try
                {
                    if (await repository.HasFeedDayAsync(date))
                    {
                        continue;
                    }

                    var day = await feed.FetchAsync(date, cancellationToken);
                    if (day is null)
                    {
                        continue;
                    }

                    int written = await repository.SaveFeedAsync(day);
                    copied++;
                    AppLogger.LogInformation(logger, null, ParishLogMessages.ReadingFeedDaySaved, date, written);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    AppLogger.LogError(logger, ex, ParishLogMessages.ReadingFeedSyncFailed, date);
                    result.StatusCode = ErrorCodes.InternalServerError;
                    result.StatusMessage = ErrorMessages.InternalServerError;
                }
            }

            result.ResultData = copied;
            return result;
        }

        #endregion POST Methods
    }
}
