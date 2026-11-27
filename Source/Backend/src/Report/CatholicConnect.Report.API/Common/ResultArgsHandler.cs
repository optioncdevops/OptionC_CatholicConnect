namespace CatholicConnect.Report.API.Common
{
    /// <summary>
    /// Fills in the status code and status message of a service result according to the HTTP verb of the calling action.
    /// </summary>
    public static class ResultArgsHandler
    {
        /// <summary>
        /// Sets the status code and message of a result that the service left without an explicit status.
        /// </summary>
        /// <remarks>
        /// When the service already set a non-zero status code only a missing message is filled in. When the status code
        /// is 0 the verb decides: POST and DELETE need ResultData that parses to an integer greater than zero,
        /// GET, PUT and QUERY need non-null ResultData; an unknown verb sets Failed with UnknownError.
        /// </remarks>
        /// <param name="resultArgs">Result envelope to update.</param>
        /// <param name="type">HTTP verb of the calling action.</param>
        public static void SetResultArgs(ResultArgs resultArgs, APIHttpType type)
        {
            ArgumentNullException.ThrowIfNull(resultArgs);

            if (resultArgs.StatusCode != 0)
            {
                resultArgs.StatusMessage ??= ErrorMessages.SaveFailed;
                return;
            }

            (resultArgs.StatusCode, resultArgs.StatusMessage) = Resolve(type, resultArgs.ResultData, resultArgs.StatusMessage);
        }

        /// <summary>
        /// Sets the status code and message of a typed result that the service left without an explicit status.
        /// </summary>
        /// <typeparam name="T">Type of the payload carried by the result.</typeparam>
        /// <param name="resultArgs">Typed result envelope to update.</param>
        /// <param name="type">HTTP verb of the calling action.</param>
        public static void SetResultArgs<T>(ResultArgs<T> resultArgs, APIHttpType type)
        {
            ArgumentNullException.ThrowIfNull(resultArgs);

            if (resultArgs.StatusCode != 0)
            {
                resultArgs.StatusMessage ??= ErrorMessages.Undefined;
                return;
            }

            (resultArgs.StatusCode, resultArgs.StatusMessage) = Resolve(type, resultArgs.ResultData, resultArgs.StatusMessage);
        }

        private static (long StatusCode, string? StatusMessage) Resolve(APIHttpType type, object? data, string? message)
        {
            bool hasData = data is not null;
            bool hasPositiveCount = data is not null && int.TryParse(data.ToString(), out int count) && count > 0;

            return type switch
            {
                APIHttpType.HttpPost => hasPositiveCount
                    ? (ErrorCodes.Created, message ?? ErrorMessages.SavedSuccessfully)
                    : (ErrorCodes.Failed, message ?? ErrorMessages.SaveFailed),
                APIHttpType.HttpGet => hasData
                    ? (ErrorCodes.Success, message ?? ErrorMessages.Success)
                    : (ErrorCodes.NoRecordFound, message ?? ErrorMessages.NoRecordFound),
                APIHttpType.HttpDelete => hasPositiveCount
                    ? (ErrorCodes.Success, message ?? ErrorMessages.DeleteSuccess)
                    : (ErrorCodes.Failed, message ?? ErrorMessages.DeleteFailed),
                APIHttpType.HttpPut => hasData
                    ? (ErrorCodes.Success, message ?? ErrorMessages.UpdatedSuccessfully)
                    : (ErrorCodes.Failed, message ?? ErrorMessages.SaveFailed),
                APIHttpType.HttpQuery => hasData
                    ? (ErrorCodes.Success, message ?? ErrorMessages.DataRetrievedSuccessfully)
                    : (ErrorCodes.NoRecordFound, message ?? ErrorMessages.NoRecordFound),
                _ => (ErrorCodes.Failed, ErrorMessages.UnknownError)
            };
        }
    }
}
