namespace CatholicConnect.Parish.Application.Services.Report
{
    /// <summary>
    /// Business-logic implementation of IMailingLabelService for the Parish microservice.
    /// Service Responsibility:
    /// - Owns the ResultArgs response of the mailing labels and logs failures; the parish is the token's. The labels are printed by the browser on Avery 5160
    ///   sheets (decision P75): nothing is rendered or stored on the server (the legacy wrote a PDF to a public folder).
    /// </summary>
    public class MailingLabelService(IMailingLabelRepository repository, UserContextData userContext, ILogger<MailingLabelService> logger): IMailingLabelService
    {
        #region GET Methods

        /// <summary>
        /// Returns the mailing labels of a target in a format.
        /// </summary>
        /// <remarks>
        /// Purpose: The Generate Labels button of the Mailing Labels page.
        /// Request Flow: MailingLabelController.GetMailingLabels() -> MailingLabelService.GetMailingLabelsAsync() -> IMailingLabelRepository.GetMailingLabelsAsync().
        /// Validation Details: MailingLabelQueryDTOValidator ran before the action; the request must carry a user.
        /// Business Logic: Reads at most ReportLimits.LabelRowsMax + 1 labels; more than ReportLimits.LabelRowsMax are refused (one print would be too long).
        /// Repository Interaction: Calls IMailingLabelRepository.GetMailingLabelsAsync().
        /// Response Details: Success with "Data Retrieved Successfully." and the labels (none is a success); UnAuthorized; UnprocessableEntity (too many labels);
        /// InternalServerError (logged).
        /// </remarks>
        /// <param name="query">The target and the format.</param>
        /// <returns>ResultArgs containing the labels.</returns>
        public async Task<ResultArgs> GetMailingLabelsAsync(MailingLabelQueryDTO query)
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
                    var labels = await repository.GetMailingLabelsAsync(query, ReportLimits.LabelRowsMax);
                    if (labels.Count > ReportLimits.LabelRowsMax)
                    {
                        result.StatusCode = ErrorCodes.UnprocessableEntity;
                        result.StatusMessage = ParishMessages.MailingLabelTooMany;
                    }
                    else
                    {
                        result.ResultData = labels;
                        result.StatusCode = ErrorCodes.Success;
                        result.StatusMessage = ErrorMessages.DataRetrievedSuccessfully;
                    }
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(logger, ex, ParishLogMessages.MailingLabelFailed, (int)query.Target, (int)query.Format, userContext.ParishId);
                result.StatusCode = ErrorCodes.InternalServerError;
                result.StatusMessage = ErrorMessages.InternalServerError;
            }

            return result;
        }

        #endregion GET Methods
    }
}
