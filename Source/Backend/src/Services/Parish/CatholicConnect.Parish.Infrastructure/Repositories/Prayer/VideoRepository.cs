namespace CatholicConnect.Parish.Infrastructure.Repositories.Prayer
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IVideoRepository for the Parish microservice.
    /// Infrastructure Responsibility:
    /// - Calls Parish.usp_Video_Manage through IDapperHandler with the parish and the user of UserContextData; only Result DTOs leave this layer.
    /// </summary>
    public class VideoRepository(IDapperHandler dapperHandler, UserContextData userContext): IVideoRepository
    {
        #region POST Methods

        /// <summary>
        /// Saves the caller's progress on a video.
        /// </summary>
        /// <remarks>
        /// Purpose: Marks a formation video as watched or as continue watching.
        /// Request Flow: IVideoService.SaveProgressAsync() -> IVideoRepository.SaveProgressAsync() -> SQL Server.
        /// Validation Details: None; the form was validated before the action ran.
        /// Business Logic: The procedure refuses an unknown video and a status other than 1 and 2, and keeps a watched video watched.
        /// Repository Interaction: Runs StoredProcedure.VideoManage with ActionId DefaultNumber.One through IDapperHandler.QuerySingleAsync.
        /// Response Details: 1 in Result when saved, 0 otherwise.
        /// </remarks>
        /// <param name="input">The video and the status.</param>
        /// <returns>The outcome in Result.</returns>
        public async Task<VideoSaveResult> SaveProgressAsync(VideoProgressDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.ParishId, userContext.ParishId, DbType.Int32);
            parameters.Add(Params.Authentication.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Status, input.Status, DbType.Int32);
            var outcome = await dapperHandler.QuerySingleAsync<VideoSaveResult>(StoredProcedure.VideoManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion POST Methods
    }
}
